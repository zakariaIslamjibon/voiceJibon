import os
import wave

import pytest
from voicejibon_client import local_session


def test_isolated_session(tmp_path):
    with local_session((), tmp_path) as api:
        assert not any(m["installed"] for m in api.health()["models"])
        with pytest.raises(ValueError, match="noncommercial"):
            api.submit("Hello", voice="auto")
        with pytest.raises(ValueError, match="Invalid job ID"):
            api.status("../health")
        with pytest.raises(ValueError, match="characters"):
            api.submit("  ")
        key = api.submit("This requires a model.")
        with pytest.raises(RuntimeError):
            api.wait(key, 30)
        assert api.status(key)["state"] == "failed"


@pytest.mark.skipif("VJ_MODELS" not in os.environ, reason="Requires the English voice")
def test_sdk_render(tmp_path):
    with local_session(models=os.environ["VJ_MODELS"]) as api:
        key = api.submit("The ferry leaves at dawn.")
        assert api.wait(key, 90)["progress"] == 100
        path = api.export(key, tmp_path / "render.wav")
        with wave.open(str(path)) as audio:
            assert audio.getframerate() == 22050
            assert audio.getnframes() > 11025
        with pytest.raises(FileExistsError):
            api.export(key, path)
        assert list(tmp_path.iterdir()) == [path]
