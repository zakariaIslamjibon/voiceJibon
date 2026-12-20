import hashlib
import json
from pathlib import Path

root = Path("artifacts/v0.2.0")
files = []
for ext in ["zip", "msi"]:
    p = root / ("voiceJibon-0.2.0-unsigned-x64." + ext)
    with p.open("rb") as f:
        files.append(
            {
                "name": p.name,
                "sha256": hashlib.file_digest(f, "sha256").hexdigest(),
                "bytes": p.stat().st_size,
            }
        )
(root / "SHA256SUMS.txt").write_text(
    "".join(f"{r['sha256']}  {r['name']}\n" for r in files), encoding="ascii"
)
(root / "release.json").write_text(
    json.dumps(
        {
            "version": "0.2.0-preview.1",
            "target": "win-x64",
            "authenticode": False,
            "files": files,
        },
        indent=2,
    ),
    encoding="utf8",
)
