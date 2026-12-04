"""Checks each leg's C29 log line against ci/expected.json, writes a job-summary table to stdout, exits 1 unless every leg is as expected.

A leg passes only when its app ran (a `leg=<name> ... RESULT=` line exists), the line is not INVALID and RESULT equals the expectation.
Each leg also fails unless the app's `versions controls=<v> api=<n>` line shows Microsoft.Maui.Controls matching 11.0.10 exactly (not 11.0.100) and the expected API level.
usage: assert-results.py <expected.json> <results-dir> <label> <expected-api-level>
"""
import json
import re
import sys
from pathlib import Path

expected = json.loads(Path(sys.argv[1]).read_text())
results = Path(sys.argv[2])
results.mkdir(parents=True, exist_ok=True)
label = sys.argv[3]
expected_api = sys.argv[4]
expected_controls = "11.0.10"

rows = []
failures = 0
for leg, spec in expected.items():
    log = results / f"{leg}.log"
    text = log.read_text(errors="replace") if log.exists() else ""
    line = next((l for l in text.splitlines() if re.search(rf"\bleg={re.escape(leg)}\b.*\bRESULT=", l)), None)
    windows = len(re.findall(r"versions controls=", text))
    if windows > 1:
        observed, ok, detail = f"activity relaunched ({windows} windows)", False, ""
    elif line is None:
        observed, ok, detail = "no result line (app did not run or crashed)", False, ""
    else:
        observed = re.search(r"RESULT=(\S+)", line).group(1)
        versions = re.search(r"versions controls=(\S+) api=(\d+)", text)
        versions_ok = versions is not None and re.match(r"11\.0\.10(\+|$)", versions.group(1)) and versions.group(2) == expected_api
        ok = observed == spec["result"] and versions_ok
        if not versions_ok:
            observed += " (versions: " + (f"controls={versions.group(1)} api={versions.group(2)}" if versions else "missing") + f", expected controls={expected_controls}* api={expected_api})"
        detail = line.split("C29", 1)[-1].strip()
    failures += 0 if ok else 1
    rows.append((leg, spec["role"], spec["result"], observed, "PASS" if ok else "FAIL", spec["trigger"], detail))

(results / "results.json").write_text(json.dumps([
    {"leg": r[0], "role": r[1], "expected": r[2], "observed": r[3], "verdict": r[4], "line": r[6]} for r in rows
], indent=2))

print(f"### {label}")
print()
for leg in expected:
    log = results / f"{leg}.log"
    found = re.search(r"versions controls=\S+ api=\d+", log.read_text(errors="replace")) if log.exists() else None
    if found:
        print(f"App versions: `{found.group(0)}`")
        print()
        break
print("| Leg | Role | Expected | Observed | Verdict | Trigger |")
print("|---|---|---|---|---|---|")
for leg, role, exp, obs, verdict, trigger, _ in rows:
    print(f"| {leg} | {role} | {exp} | {obs} | {verdict} | {trigger} |")
print()
print("STALE = ScrollY kept the pre-trigger 500 while the native offset differs. SYNCED = they match. OTHER = any other mismatch. INVALID = the trigger did not run as designed.")
print("The job is green only when every bug leg is STALE and every control and fix leg is SYNCED.")
print()
print("```")
for *_, detail in rows:
    print(detail.lstrip(": "))
print("```")
sys.exit(1 if failures else 0)
