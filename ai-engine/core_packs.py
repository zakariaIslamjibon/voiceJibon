"""Import only reviewed local packs into the separate Core Voice profile."""

import shutil
import time
from pathlib import Path
from tempfile import TemporaryDirectory

from catalog import MODELS, valid

STARTER = ("swara", "en", "tone", "asr_bn", "asr")


def copy_packs(source: Path, destination: Path):
    if destination.exists() or destination.is_symlink():
        raise FileExistsError(destination)
    destination.parent.mkdir(parents=True, exist_ok=True)
    with TemporaryDirectory(dir=destination.parent, prefix="pack-import-") as scratch:
        staged = Path(scratch) / "models"
        staged.mkdir()
        for key in STARTER:
            for name, digest in MODELS[key].files.items():
                item = source / name
                if not item.is_file() or item.is_symlink():
                    raise OSError("Missing local model file.")
                target = staged / name
                shutil.copyfile(item, target)
                if not valid(target, digest):
                    raise OSError("The local model does not match the catalog.")
        # Same-volume rename on Windows never overwrites an existing directory.
        for delay in (0.15, 0.4, 1.0, None):
            try:
                staged.rename(destination)
                break
            except PermissionError:
                # A Windows file scanner can still have a new file open.
                if delay is None or destination.exists():
                    raise
                time.sleep(delay)


def first_start(root: Path, source: Path):
    # An existing directory, even empty, belongs to the user. Never bring
    # deleted packs back on a subsequent launch or merge with an old profile.
    target = root / "models"
    if target.exists() or (root / ".core-initialized").exists():
        return
    try:
        copy_packs(source, target)
        (root / ".core-initialized").touch()
    except OSError:
        # Allow the normal model manager to report and repair missing packs.
        return
