"""Add design references without changing workflow IDs or acceptance dates."""

import csv
from pathlib import Path

root = Path("docs/reverse-engineering")
base = "https://elevenlabs.io/docs/"


def design_index(workflows):
    screens = {}
    with (root / "screens.tsv").open(encoding="utf8") as file:
        for row in csv.DictReader(file, delimiter="\t"):
            code = row.pop("id")
            assert code not in screens and all(row.values())
            slug = row.pop("source")
            row["reference"] = (
                None
                if slug == "-"
                else base
                + (slug[1:] if slug.startswith("@") else "eleven-creative/" + slug)
            )
            row["designStatus"] = "Specified, interaction acceptance pending"
            screens[code] = row
    families = [
        "C",
        "B",
        "D",
        "F",
        "G",
        "N",
        "J",
        "I",
        "K",
        "L",
        "M",
        "P",
        "O",
        "E",
        "Q",
        "R",
        "Z",
        "T",
        "AF",
        "V",
    ]
    discoveries = ["R", "AA", "AB", "J", "AC", "Y", "AE", "N", "V", "Z", "Z", "Z", "Z", "Z", "Z", "Z", "U", "V", "V", "C", "AF", "V"]
    overrides = {
        "09.01": "X",
        "09.02": "D",
        "09.03": "D",
        "09.04": "D",
        "09.05": "Y",
        "11.01": "E",
        "11.02": "E",
        "11.04": "E",
        "12.12": "AE",
        "12.13": "AE",
        "12.14": "H",
        "12.15": "H",
        "12.16": "AE",
        "12.18": "H",
        "12.19": "H",
        "19.34": "S",
        "25.15": "S",
        "25.24": "A",
    }
    for item in workflows:
        key = item["id"].removeprefix("VJ-")
        family, number = map(int, key.split("."))
        default = discoveries[number - 1] if family == 28 else families[family - 8]
        code = overrides.get(key, default)
        screen = screens[code]
        item["designRef"] = code
        item["acceptance"] = (
            f"{item['name']} • {screen['verify']}. Test the named case with "
            f"{item['input']}, inspect {item['output']} independently and check "
            "invalid input, cancellation and recovery where applicable."
        )
    return screens


def render(screens):
    lines = [
        "# Screen analysis",
        "",
        "The linked guides document interactions. Proposed inputs, controls and destinations are independent requirements. A shared screen reference does not verify every linked option. No authenticated interface or owner reference images were available.",
        "",
        "| ID | Guide | Documented behavior | Proposed input → result | Local destination and controls | Constraint | Acceptance check |",
        "|---|---|---|---|---|---|---|",
    ]
    for code, s in screens.items():
        guide = f"[{s['screen']}]({s['reference']})" if s["reference"] else s["screen"]
        lines.append(
            f"| {code} | {guide} | {s['documented']} | {s['input']} → {s['result']} "
            f"| **{s['destination']}** · {s['controls']} | {s['constraint']} | {s['verify']} |"
        )
    (root / "SCREEN_ANALYSIS.md").write_text("\n".join(lines) + "\n", encoding="utf8")
