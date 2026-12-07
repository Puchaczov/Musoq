"""Replay the original corpus with `python -B docs/examples/experiments/sqlite/validate_databases.py`.

Use Python 3.11+ and Musoq CLI with Os installed. Set MUSOQ_EXE to select
the executable. Supply a directory argument if the eight databases are
outside .artifacts/databases. The replay reads the main files and checks
that their SHA-256 digests stay the same.
"""

import argparse
from concurrent.futures import ThreadPoolExecutor
from contextlib import closing
from dataclasses import dataclass
from hashlib import file_digest
import json
from pathlib import Path
import sqlite3
from tempfile import TemporaryDirectory

from readme_validation import ARTIFACTS, readme_sql, run_query, unique_object


DATABASES = (
    "astronomy", "banking", "education", "energy", "logistics", "manufacturing", "music_streaming", "retail",
)
SAMPLE_OFFSETS = {
    "ledger_entries": 9815,
    "tracking_events": 1011659,
    "meter_readings": 2100,
    "sessions": 320,
    "submissions": 11354,
    "inspections": 89,
    "photometry": 421309,
}
EXPECTED = {"tables": 47, "rows": 6273567, "compared_rows": 3004, "complete_tables": 16}


@dataclass(frozen=True)
class Table:
    name: str
    without_rowid: bool
    count: int


def identifier(name):
    return '"' + name.replace('"', '""') + '"'


def query_rows(sql, path, **parameters):
    result = run_query(sql, dict(filePath=str(path), **parameters), timeout=180)
    if result.returncode:
        raise RuntimeError(f"{path.name} {parameters}: {result.stderr}{result.stdout}")
    return json.loads(result.stdout, object_pairs_hook=unique_object)


def count_sql(reader):
    # Reuse the example's catalog and B-tree walk. Table interior pages are
    # separators, while index interior pages in WITHOUT ROWID tables hold rows.
    catalog = reader[reader.index("BINARY Varint {"):reader.index("table_match AS (")].rstrip()
    return "PARAM(filePath: string)\n" + catalog + """
roots AS (
    SELECT t.Name AS Name, (t.ToInt32(t.RootPage) ?? 0) AS PageNumber
    FROM catalog t
    WHERE t.Name NOT LIKE 'sqlite_%'
),
table_pages AS (
    SELECT r.Name, r.PageNumber FROM roots r
    UNION ALL
    SELECT t.Name, e.Child AS PageNumber
    FROM table_pages t INNER JOIN edges e ON t.PageNumber = e.Parent
)
SELECT t.Name AS TableName, Sum(p.ToInt64(p.CellCount) ?? 0l) AS RowCount
FROM table_pages t INNER JOIN pages p ON t.PageNumber = p.PageNumber
WHERE p.Kind IN (2, 10, 13)
GROUP BY t.Name
"""


def sqlite_tables(db):
    return [
        Table(name, bool(without_rowid), db.execute(f"SELECT COUNT(*) FROM {identifier(name)}").fetchone()[0])
        for schema, name, kind, _, without_rowid, _ in db.execute("PRAGMA table_list")
        if schema == "main" and kind == "table" and not name.startswith("sqlite_")
    ]


def sample_windows(table):
    if table.count <= 400:
        return [(0, table.count)]
    start = SAMPLE_OFFSETS.get(table.name, 0)
    return [(start, 48), (0, 12)] if start else [(0, 48)]


def compare_table(db, reader, path, table):
    info = db.execute(f"PRAGMA table_info({identifier(table.name)})").fetchall()
    columns = [field[1] for field in info]
    keys = [field[1] for field in sorted(info, key=lambda field: field[5]) if field[5]]
    predicate = " AND ".join(f"{identifier(key)} = ?" for key in keys) if table.without_rowid else "rowid = ?"
    lookup = f"SELECT {', '.join(map(identifier, columns))} FROM {identifier(table.name)} WHERE {predicate}"
    seen = set()
    for start, limit in sample_windows(table):
        rows = query_rows(reader, path, tableName=table.name, columns=columns, skipRows=start, takeRows=limit)
        expected_count = max(0, min(limit, table.count - start))
        if len(rows) != expected_count:
            raise AssertionError(f"{path.name}.{table.name} at offset {start}: expected {expected_count}, got {len(rows)}")
        for row in rows:
            values = json.loads(row["ValuesJson"], object_pairs_hook=unique_object)
            if table.without_rowid and row["RowId"] is not None:
                raise AssertionError(f"{path.name}.{table.name}: unexpected rowid {row['RowId']}")
            key = tuple(values[column] for column in keys) if table.without_rowid else (row["RowId"],)
            if key in seen:
                raise AssertionError(f"{path.name}.{table.name}: duplicate row {key!r}")
            seen.add(key)
            direct = db.execute(lookup, key).fetchone()
            if direct is None:
                raise AssertionError(f"{path.name}.{table.name}: row {key!r} missing in SQLite")
            expected = {
                column: {"$blob": value.hex().upper()} if isinstance(value, bytes) else value
                for column, value in zip(columns, direct, strict=True)
            }
            if values != expected:
                raise AssertionError(f"{path.name}.{table.name} row {key!r}: expected {expected!r}, got {values!r}")
    return len(seen)


def sha256(path):
    with path.open("rb") as fixture:
        return file_digest(fixture, "sha256").hexdigest()


def compare_database(path, reader, counter):
    before = sha256(path)
    counts = query_rows(counter, path)
    actual = {row["TableName"]: row["RowCount"] for row in counts}
    with closing(sqlite3.connect(path.as_uri() + "?mode=ro&immutable=1", uri=True)) as db:
        tables = sqlite_tables(db)
        expected = {table.name: table.count for table in tables}
        if actual != expected or len(counts) != len(expected):
            raise AssertionError(f"{path.name}: expected table counts {expected!r}, got {counts!r}")
        compared = [compare_table(db, reader, path, table) for table in tables]
    if sha256(path) != before:
        raise AssertionError(f"{path.name}: database bytes changed during validation")
    result = {
        "file": path.name,
        "sha256": before,
        "tables": len(tables),
        "rows": sum(expected.values()),
        "compared_rows": sum(compared),
        "complete_tables": sum(table.count == count for table, count in zip(tables, compared, strict=True)),
    }
    print(json.dumps(result), flush=True)
    return result


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("directory", nargs="?", type=Path, default=ARTIFACTS / "databases")
    args = parser.parse_args()
    paths = [args.directory.resolve() / f"{name}.sqlite" for name in DATABASES]
    missing = [str(path) for path in paths if not path.is_file()]
    if missing:
        parser.error("missing original corpus files: " + ", ".join(missing))

    ARTIFACTS.mkdir(exist_ok=True)
    with TemporaryDirectory(prefix="validate-readme-sqlite-", dir=ARTIFACTS) as directory:
        reader, counter = Path(directory) / "read-sqlite.sql", Path(directory) / "count-sqlite-rows.sql"
        sql = readme_sql()
        reader.write_text(sql, encoding="utf-8")
        counter.write_text(count_sql(sql), encoding="utf-8")
        with ThreadPoolExecutor(max_workers=2) as executor:
            jobs = [executor.submit(compare_database, path, reader, counter) for path in paths]
            results = [job.result() for job in jobs]
    totals = {key: sum(result[key] for result in results) for key in EXPECTED}
    if totals != EXPECTED:
        raise AssertionError(f"Expected coverage {EXPECTED!r}, got {totals!r}")
    print("TOTAL", json.dumps(totals), flush=True)


if __name__ == "__main__":
    main()
