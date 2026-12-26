"""Render the active desktop ledger from the fixed product selection and workflow evidence."""

import argparse
from collections import Counter

from development import ROOT, product_rows, read

DOCS = ROOT / "docs"
LABELS = {
    "Not started": "Not Started",
    "Partially supported": "Partially Implemented",
    "Researching": "Research Required",
}
STATES = (
    "Not Started", "In Progress", "Partially Implemented", "Implemented",
    "Verified", "Blocked", "Research Required",
)


def render():
    rows = product_rows(read(DOCS / "FEATURE_PARITY_MATRIX.json"))
    ids = {row["id"] for row in rows}
    if len(ids) != len(rows):
        raise ValueError("Duplicate product ID")
    states = [LABELS.get(row["status"], row["status"]) for row in rows]
    counts = Counter(states)
    if set(counts).difference(STATES):
        raise ValueError("Unrecognized status")
    inherited = sum(row["id"].startswith("VJ-") for row in rows)
    lines = [
        "# Voice and Music",
        "",
        "The Signature desktop scope is fixed. Use [priorities](../TASKS.json) for execution order.",
        f"These {len(rows)} entries include {inherited} retained workflows and {len(rows)-inherited} targeted acceptance checks.",
        "Checks can overlap. Counts describe evidence and do not measure product completion.",
        "Verification applies only to each recorded local case. Listener evaluation is separate.",
        "See the [historical workflow ledger](FEATURE_PARITY_MATRIX.json) for full evidence, model terms and limitations.",
        "Retired workflows and protocol operations are excluded from the active queue.",
        "",
        "| Status | Entries |",
        "|---|---:|",
        *(f"| {label} | {counts[label]} |" for label in STATES),
        "",
        "| ID | Area | Workflow or check | Status | Evidence or remaining check |",
        "|---|---|---|---|---|",
    ]
    for row, state in zip(rows, states, strict=True):
        note = row["blockers"]
        if state == "Verified" or row.get("evidence") and not row["id"].startswith("VJ-"):
            note = row["evidence"] + " — " + note
        fields = (row["id"], row["category"], row["name"], state, note)
        lines.append("| " + " | ".join(v.replace("|", " / ").replace("\n", " ") for v in fields) + " |")
    return "\n".join(lines) + "\n"


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--check", action="store_true")
    output = DOCS / "VOICE_MUSIC.md"
    current = render()
    if parser.parse_args().check:
        if not output.exists() or current != output.read_text(encoding="utf8"):
            raise SystemExit("Run scripts/voice_scope.py to refresh the desktop ledger.")
    else:
        output.write_text(current, encoding="utf8", newline="\n")
