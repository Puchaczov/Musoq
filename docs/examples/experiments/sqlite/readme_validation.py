"""Shared helpers for running the SQLite experiment from the root README."""

import json
import os
from pathlib import Path
import subprocess


EXPERIMENT = Path(__file__).resolve().parent
ROOT = EXPERIMENT.parents[3]
ARTIFACTS = ROOT / ".artifacts"
CLI = os.environ.get("MUSOQ_EXE", "musoq")


def readme_sql():
    readme = (ROOT / "README.md").read_text(encoding="utf-8")
    experiment = readme.split("<summary>Query a SQLite table directly from its database file</summary>", 1)[1]
    return experiment.split("```sql\n", 1)[1].split("\n```", 1)[0] + "\n"


def run_query(sql, parameters, *, timeout=60):
    return subprocess.run(
        [CLI, "run", str(sql), "--from-file", "--format", "json", "--params-json", json.dumps(parameters)],
        capture_output=True, encoding="utf-8", timeout=timeout, check=False,
    )


def unique_object(pairs):
    result = {}
    for key, value in pairs:
        if key in result:
            raise ValueError(f"Duplicate JSON key: {key!r}")
        result[key] = value
    return result
