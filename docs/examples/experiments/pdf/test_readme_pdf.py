"""Run with python -B docs/examples/experiments/pdf/test_readme_pdf.py.

Requires the Musoq CLI with the os datasource. Set MUSOQ_EXE to select the CLI.
"""

from decimal import Decimal
import json
import os
from pathlib import Path
import subprocess
from tempfile import TemporaryDirectory
import unittest


EXAMPLE = Path(__file__).resolve().parent
ROOT = EXAMPLE.parents[3]
QUERY = EXAMPLE / "check.sql"


def run_sql(script):
    result = subprocess.run(
        [os.environ.get("MUSOQ_EXE", "musoq"), "run", str(script), "--from-file", "--format", "json"],
        cwd=ROOT, capture_output=True, encoding="utf-8", timeout=60, check=True,
    )
    return json.loads(result.stdout, parse_float=Decimal)


def line_values(row):
    return row["Invoice"], row["PageNo"], row["Product"], row["Qty"], row["UnitPrice"], row["LineTotal"]


def expected_lines(invoice, keyboard_total):
    return [
        (invoice, 1, "Wireless mouse", 4, Decimal("89.50"), Decimal("358.00")),
        (invoice, 1, "USB-C dock", 1, Decimal("419.00"), Decimal("419.00")),
        (invoice, 1, "Display cable", 3, Decimal("36.00"), Decimal("108.00")),
        (invoice, 2, "Mechanical keyboard", 2, Decimal("249.90"), Decimal(keyboard_total)),
        (invoice, 2, "Laptop stand (silver)", 2, Decimal("129.00"), Decimal("258.00")),
    ]


class ReadmePdfTests(unittest.TestCase):
    def test_readme_contains_the_runnable_query(self):
        readme = (ROOT / "README.md").read_text(encoding="utf-8")
        section = readme.split("musoq run docs/examples/experiments/pdf/check.sql", 1)[1].split("</details>", 1)[0]
        sql = section.split("```sql\n", 1)[1].split("\n```", 1)[0]
        self.assertEqual(sql + "\n", QUERY.read_text(encoding="utf-8"))

    def test_only_the_second_invoice_has_a_one_grosz_error(self):
        total = Decimal("1642.80")
        expected = [
            dict(Invoice="invoice-101.pdf", Lines=5, Calculated=total, LineSum=total,
                 Difference=Decimal("0.00"), IncorrectItems=""),
            dict(Invoice="invoice-102.pdf", Lines=5, Calculated=total, LineSum=Decimal("1642.81"),
                 Difference=Decimal("0.01"), IncorrectItems="Mechanical keyboard"),
        ]
        self.assertEqual(run_sql(QUERY), expected)

    def test_all_lines_survive_the_column_shift_on_page_two(self):
        # Inspect the rows before aggregation so a misplaced cell cannot hide behind a correct sum.
        prefix = QUERY.read_text(encoding="utf-8").rsplit("\nSELECT ", 1)[0]
        artifacts = ROOT / ".artifacts"
        artifacts.mkdir(exist_ok=True)
        with TemporaryDirectory(prefix="invoice-lines-", dir=artifacts) as directory:
            script = Path(directory) / "lines.sql"
            script.write_text(
                prefix + "\nSELECT Invoice, PageNo, Product, Qty, UnitPrice, LineTotal FROM Items "
                "ORDER BY Invoice, PageNo, PosY DESC\n",
                encoding="utf-8",
            )
            rows = run_sql(script)

        actual = list(map(line_values, rows))
        expected = expected_lines("invoice-101.pdf", "499.80") + expected_lines("invoice-102.pdf", "499.81")
        self.assertEqual(actual, expected)


if __name__ == "__main__":
    unittest.main()
