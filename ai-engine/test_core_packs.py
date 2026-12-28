"""Core Voice seed data must be local, verified and never overwrite user choices."""

import hashlib

import pytest
from catalog import Model
from core_packs import MODELS, STARTER, copy_packs, first_start


@pytest.fixture
def starter(tmp_path, monkeypatch):
    source = tmp_path / "packs"
    source.mkdir()
    for name in STARTER:
        data = name.encode()
        (source / name).write_bytes(data)
        monkeypatch.setitem(MODELS, name, Model(name, "", 0, "", {name: hashlib.sha256(data).hexdigest()}))
    (source / "other.wav").write_bytes(b"ignore")
    return source


def test_pack_whitelist_first_launch_and_removal(starter, tmp_path):
    root = tmp_path / "profile"
    target = root / "models"
    assert "bn" not in STARTER
    first_start(root, starter)
    assert sorted(f.name for f in target.iterdir()) == sorted(STARTER)
    for p in target.iterdir():
        p.unlink()
    target.rmdir()
    first_start(root, starter)
    assert not target.exists()


def test_existing_model_directory_wins(starter, tmp_path):
    root = tmp_path / "profile"
    target = root / "models"
    target.mkdir(parents=True)
    (target / "en").write_bytes(b"existing")
    first_start(root, starter)
    assert (target / "en").read_bytes() == b"existing"
    assert len(list(target.iterdir())) == 1
    with pytest.raises(FileExistsError):
        copy_packs(starter, target)


def test_damaged_starter_leaves_no_partial_packs(starter, tmp_path):
    root = tmp_path / "profile"
    (starter / "asr").write_bytes(b"damaged")
    first_start(root, starter)
    assert not list(root.iterdir())
    (starter / "asr").unlink()
    with pytest.raises(OSError):
        copy_packs(starter, root / "models")
    assert not list(root.iterdir())
