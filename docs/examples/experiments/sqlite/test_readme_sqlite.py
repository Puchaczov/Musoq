"""Run `python -B docs/examples/experiments/sqlite/test_readme_sqlite.py` from the repository root.

Use Musoq CLI with Os installed. Set MUSOQ_EXE to select a CLI executable.
Python's sqlite3 creates the fixtures and supplies the expected values.
See validate_databases.py for the original eight-database corpus replay.
"""

from collections import Counter
from contextlib import closing
import json
from pathlib import Path
import re
import sqlite3
import subprocess
from tempfile import TemporaryDirectory
import unittest

from readme_validation import ARTIFACTS, CLI, EXPERIMENT, readme_sql, run_query, unique_object


class ReadmeSqliteTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        ARTIFACTS.mkdir(exist_ok=True)
        directory = TemporaryDirectory(prefix="test-readme-sqlite-", dir=ARTIFACTS)
        cls.addClassCleanup(directory.cleanup)
        cls.directory = Path(directory.name)
        cls.query = cls.directory / "read-sqlite.sql"
        cls.query.write_text(readme_sql(), encoding="utf-8")

    def fixture(self, sql):
        directory = TemporaryDirectory(dir=self.directory)
        self.addCleanup(directory.cleanup)
        path = Path(directory.name) / "fixture.db"
        with closing(sqlite3.connect(path)) as db:
            db.executescript(sql)
        return path

    def run_reader(self, path, table, columns, skip=0):
        return run_query(self.query, dict(filePath=str(path), tableName=table, columns=columns, skipRows=skip))

    def assert_matches_sqlite(self, path, columns, reference_sql, *, table="t", skip=0):
        with closing(sqlite3.connect(path.as_uri() + "?mode=ro", uri=True)) as db:
            expected = [(rowid, dict(zip(columns, values, strict=True))) for rowid, *values in db.execute(reference_sql)]

        result = self.run_reader(path, table, columns, skip)
        self.assertEqual(result.returncode, 0, result.stderr + result.stdout)
        rows = json.loads(result.stdout, object_pairs_hook=unique_object)
        actual = [(row["RowId"], json.loads(row["ValuesJson"], object_pairs_hook=unique_object)) for row in rows]
        self.assertEqual(
            Counter(json.dumps(row, sort_keys=True) for row in expected),
            Counter(json.dumps(row, sort_keys=True) for row in actual),
        )

    def assert_projection_rejected(self, path, columns, diagnostic):
        result = self.run_reader(path, "t", columns)
        self.assertNotEqual(result.returncode, 0, result.stdout)
        self.assertNotIn('"ValuesJson"', result.stdout)
        error = result.stderr + result.stdout
        failure_id = re.search(r"Failure ID ([0-9a-f-]+)", error)
        self.assertIsNotNone(failure_id, error)
        detail = subprocess.run(
            [CLI, "log", "--failure-id", failure_id[1], "--format", "json"],
            capture_output=True, encoding="utf-8", timeout=60, check=True,
        )
        failure = json.loads(detail.stdout, object_pairs_hook=unique_object)
        self.assertIn(diagnostic, failure["exception"]["message"])

    def test_inline_integer_primary_key_uses_only_top_level_constraint_tokens(self):
        cases = {
            "literal": ("INTEGER DEFAULT 'PRIMARY KEY'", "INSERT INTO t(rowid, v) VALUES (7, 42)"),
            "literal_before_key": ("INTEGER DEFAULT 'PRIMARY KEY DESC' PRIMARY KEY", "INSERT INTO t(v) VALUES (7)"),
            "quoted_name": ('INTEGER CONSTRAINT "PRIMARY KEY" CHECK(v > 0)', "INSERT INTO t(rowid, v) VALUES (7, 42)"),
            "comment": ("INTEGER /* PRIMARY KEY */", "INSERT INTO t(rowid, v) VALUES (7, 42)"),
            "nested_expression": ("INTEGER CHECK((v <> 'PRIMARY KEY') AND (v > 0))", "INSERT INTO t(rowid, v) VALUES (7, 42)"),
            "comments_in_key": ("INTEGER -- PRIMARY KEY DESC\n PRIMARY /* separator */ KEY", "INSERT INTO t(v) VALUES (7)"),
            "inline_desc": ("INTEGER PRIMARY KEY DESC", "INSERT INTO t(rowid, v) VALUES (7, 42)"),
            "integer_with_width": ("INTEGER(8) PRIMARY KEY", "INSERT INTO t(rowid, v) VALUES (7, 42)"),
            "quoted_integer_type": ('"INTEGER" PRIMARY KEY', "INSERT INTO t(v) VALUES (7)"),
        }
        for case, (declaration, insert) in cases.items():
            with self.subTest(case=case):
                path = self.fixture(f"CREATE TABLE t(v {declaration}); {insert};")
                self.assert_matches_sqlite(path, ["v"], "SELECT rowid, v FROM t")

    def test_without_rowid_deduplicates_repeated_key_terms(self):
        path = self.fixture("""
            CREATE TABLE t(a INTEGER, b TEXT, c INTEGER, PRIMARY KEY(a, c, a, c)) WITHOUT ROWID;
            INSERT INTO t VALUES (7, 'payload', 42), (8, 'other', 43);
        """)
        self.assert_matches_sqlite(path, ["a", "b", "c"], "SELECT NULL, a, b, c FROM t")

    def test_without_rowid_keeps_first_key_occurrence_per_effective_collation(self):
        cases = {
            "inherited_collation": 'a, c, A COLLATE "nocase" DESC, c COLLATE BINARY',
            "different_collations": "a, c, a COLLATE BINARY, a COLLATE binary DESC, c",
        }
        for case, key in cases.items():
            with self.subTest(case=case):
                path = self.fixture(f"""
                    CREATE TABLE t(a TEXT COLLATE NOCASE, b TEXT, c INTEGER,
                                   CONSTRAINT pk PRIMARY /* separator */ KEY ({key})) WITHOUT ROWID;
                    INSERT INTO t VALUES ('Seven', 'payload', 42), ('eight', 'other', 43);
                """)
                self.assert_matches_sqlite(path, ["a", "b", "c"], "SELECT NULL, a, b, c FROM t")

    def test_without_rowid_uses_quoted_names_and_parenthesized_key_terms(self):
        path = self.fixture("""
            CREATE TABLE t("a""''b" TEXT, [payload] TEXT, c INTEGER,
                           PRIMARY KEY(("a""''b" COLLATE NOCASE), (c), "a""''b" COLLATE BINARY)) WITHOUT ROWID;
            INSERT INTO t VALUES ('Seven', 'payload', 42);
        """)
        self.assert_matches_sqlite(path, ['a"\'\'b', "payload", "c"],
                                   """SELECT NULL, "a""''b", payload, c FROM t""")

    def test_rowid_table_keeps_declaration_order_with_repeated_key_terms(self):
        path = self.fixture("""
            CREATE TABLE t(a INTEGER, b TEXT, c INTEGER, PRIMARY KEY(c, a, c));
            INSERT INTO t(rowid, a, b, c) VALUES (11, 7, 'payload', 42);
        """)
        self.assert_matches_sqlite(path, ["a", "b", "c"], "SELECT rowid, a, b, c FROM t")

    def test_table_level_descending_integer_key_is_a_rowid_alias(self):
        path = self.fixture("""
            CREATE TABLE t(tail TEXT, id INTEGER, PRIMARY KEY(id DESC));
            INSERT INTO t VALUES ('right', 7);
        """)
        self.assert_matches_sqlite(path, ["id", "tail"], "SELECT rowid, id, tail FROM t")

    def test_added_column_rejects_missing_slots_and_preserves_stored_nulls(self):
        path = self.fixture("""
            CREATE TABLE t(id INTEGER PRIMARY KEY);
            INSERT INTO t VALUES (1);
            ALTER TABLE t ADD COLUMN status TEXT DEFAULT 'legacy';
            INSERT INTO t VALUES (2, NULL), (3, 'new');
        """)
        self.assert_matches_sqlite(path, ["id"], "SELECT rowid, id FROM t")
        self.assert_matches_sqlite(path, ["status"], "SELECT rowid, status FROM t WHERE rowid > 1", skip=1)
        for columns in (["status"], ["id", "status"]):
            with self.subTest(columns=columns):
                self.assert_projection_rejected(path, columns, "MissingColumnDefaultUnsupported")

    def test_virtual_generated_columns_have_no_slot(self):
        for storage in ("", "VIRTUAL"):
            with self.subTest(storage=storage):
                path = self.fixture(f"""
                    CREATE TABLE t(id INTEGER PRIMARY KEY, computed INTEGER AS ((id*10)) {storage}, tail TEXT);
                    INSERT INTO t(id, tail) VALUES (1, 'right');
                """)
                self.assert_matches_sqlite(path, ["tail"], "SELECT rowid, tail FROM t")
                self.assert_projection_rejected(path, ["computed", "tail"], "VirtualGeneratedColumnUnsupported")

    def test_stored_generated_columns_keep_their_slot(self):
        path = self.fixture("""
            CREATE TABLE t(id INTEGER PRIMARY KEY, computed INTEGER GENERATED ALWAYS AS (id*10) STORED, tail TEXT);
            INSERT INTO t(id, tail) VALUES (1, 'right');
        """)
        self.assert_matches_sqlite(path, ["computed", "tail"], "SELECT rowid, computed, tail FROM t")

    def test_virtual_projection_is_rejected_even_when_table_is_empty(self):
        path = self.fixture("CREATE TABLE t(id INTEGER PRIMARY KEY, computed INTEGER AS (id*10));")
        self.assert_projection_rejected(path, ["computed"], "VirtualGeneratedColumnUnsupported")

    def test_bundled_events_match_sqlite(self):
        path = EXPERIMENT / "inputs" / "telemetry.db"
        self.assert_matches_sqlite(path, ["device", "state"], "SELECT rowid, device, state FROM events", table="events")


if __name__ == "__main__":
    unittest.main()
