"""Check local WinUI evidence and static colors. Run after assembling output/ui-final."""

import csv
import hashlib
import re
import xml.etree.ElementTree as ET
from itertools import product
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
PACKAGE = ROOT / "output/ui-final"
LOGS = PACKAGE / "Validation"
XAML_KEY = "{http://schemas.microsoft.com/winfx/2006/xaml}Key"


def require(condition, message):
    if not condition:
        raise ValueError(message)


def table(name):
    with (LOGS / name).open(encoding="utf-8-sig", newline="") as stream:
        return list(csv.DictReader(stream))


def luminance(color):
    def linear(channel):
        s = int(channel, 16) / 255
        return s / 12.92 if s <= 0.04045 else ((s + 0.055) / 1.055) ** 2.4

    require(re.fullmatch(r"#[0-9a-fA-F]{6}", color), "Expected opaque RGB")
    r, g, b = (linear(color[i : i + 2]) for i in (1, 3, 5))
    return 0.2126 * r + 0.7152 * g + 0.0722 * b


def colors():
    design = ET.parse(ROOT / "src/VoiceJibon.Desktop/Design.xaml")
    pairs = []
    for theme in design.getroot().find("{*}ResourceDictionary.ThemeDictionaries"):
        name = theme.get(XAML_KEY)
        if name not in ("Light", "Default"):
            continue
        values = {s.get(XAML_KEY): s.get("Color") for s in theme}
        for bg, fg in product(
            ("Surface", "Rail", "Paper", "SecondarySurface"),
            ("Ink", "Hint", "AccentInk", "BlockedInk", "AttentionInk"),
        ):
            a, b = sorted(luminance(values[k]) for k in (bg, fg))
            ratio = (b + 0.05) / (a + 0.05)
            require(ratio >= 4.5, f"{name} {fg} on {bg} below 4.5")
            pairs.append((name, bg, fg, round(ratio, 3)))
    require(len(pairs) == 40, "Missing theme pairs")
    with (LOGS / "contrast.csv").open("w", newline="", encoding="utf8") as out:
        writer = csv.writer(out)
        writer.writerow(("theme", "background", "foreground", "ratio"))
        writer.writerows(pairs)
    print("40 static text color pairs. Lowest ratio", min(row[-1] for row in pairs))


def captures():
    inventory = (ROOT / "docs/FEATURE_MATRIX.md").read_text(encoding="utf8")
    ids = re.findall(r"^\| (\d\d) \|", inventory, re.MULTILINE)
    require(list(map(int, ids)) == list(range(1, 91)), "Inventory ID order")
    actual = {p.relative_to(PACKAGE) for p in (PACKAGE / "Screenshots").rglob("*.png")}
    records = table("screenshots.csv")
    by_path = {Path(r["File"].replace("\\", "/")): r["SHA256"] for r in records}
    require(len(by_path) == len(records) and by_path.keys() == actual, "Manifest drift")
    for item in actual:
        data = (PACKAGE / item).read_bytes()
        require(data.startswith(b"\x89PNG\r\n\x1a\n"), item)
        require(hashlib.sha256(data).hexdigest() == by_path[item].lower(), item)
    for mode in ("Light", "Dark", "Compact"):
        files = [p.name for p in actual if p.parent.name == mode]
        for n in range(1, 60):
            prefix = ("" if n <= 45 else "Extra-") + f"{mode}-{n:02}-"
            require(sum(f.startswith(prefix) for f in files) == 1, prefix)
        require(f"{mode}-ToolGrid.png" in files, "Missing grid")
    cases = {"LongScript", "MatchingVoice", "Minimum", "Projects", "Search"}
    for case in cases:
        require(Path("Screenshots", "Polish", f"Polish-{case}.png") in actual, case)
    groups = ("Final", "Voice", "Editors", "Effects", "Timeline", "Video", "Flows", "Support", "Polish")
    for group in groups:
        log = (LOGS / f"{group}-checks.txt").read_text(encoding="utf-8-sig")
        require("Finished " in log.splitlines()[-1], group)
        require(not re.search("Exception|Capture failed|^Failed |^Overflow ", log, re.MULTILINE), group)
        if group == "Polish":
            require("Repeated navigation preserves draft and export target True" in log, group)
        if group == "Video":
            require("Audio pauses picture and keeps export target True" in log, group)
        if group == "Editors":
            for item in ("caption", "book", "podcast"):
                require(f"Last {item} edit survives immediate navigation True" in log, item)
    print(len(actual), "native PNGs checked against manifest.", len(groups), "runs finished.")


def sizes():
    probes = table("Final-sizes.csv")
    expected = set(product(
        ("Create speech", "Timeline", "Flows", "All tools", "Video Studio", "Subtitle editor"),
        ("1280x720", "1366x768", "1600x900", "1920x1080", "2560x1440", "3840x2160"),
        (1, 1.25, 1.5, 1.75, 2),
    ))
    seen = {(p["route"], p["requested"], float(p["divisor"])) for p in probes}
    require(len(probes) == len(expected) and seen == expected, "Resize coverage")
    require(all(float(p["overflow"]) <= 1 for p in probes), "Horizontal overflow")
    controls = table("Final-controls.csv")
    require(len({p["view"] for p in controls}) == 184, "View samples")
    for sample in controls:
        require(sample["outerOverflow"] == "False" and int(sample["unnamedButtons"]) == 0, sample["view"])
    print(len(probes), "resize probes and", len(controls), "scoped view checks.")
    print("Observed Windows rasterization scale values", sorted({p["realScale"] for p in probes}))


if __name__ == "__main__":
    captures()
    sizes()
    colors()
