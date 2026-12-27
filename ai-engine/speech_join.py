"""Smooth original Swara/Piper language changes inside a sentence at 22,050 Hz."""

from dataclasses import dataclass

import numpy as np

# Use short analysis windows and retain a quiet margin for breath and consonants.
_FRAME = 220
_MARGIN = 5
_MAX_CUT = 20
_RAMP = np.sin(np.linspace(0, np.pi / 2, 66, dtype=np.float32)) ** 2


def _padding(samples):
    """Return removable leading frames of low-level padding, in samples."""
    count = min(_MARGIN + _MAX_CUT, len(samples) // _FRAME)
    if count <= _MARGIN:
        return 0
    frames = samples[:count * _FRAME].reshape(count, _FRAME)
    # Swara can carry a low, slowly varying offset even when no one is speaking.
    # A peak or a brief burst of high-frequency energy protects a soft consonant.
    active = (
        (np.std(frames, axis=1) >= 0.008)
        | (np.max(np.abs(frames), axis=1) >= 0.036)
        | (np.std(np.diff(frames, axis=1), axis=1) >= 0.004)
    )
    first = int(np.argmax(active)) if active.any() else count
    return min(max(0, first - _MARGIN) * _FRAME, len(samples) // 4)


def _gain(samples):
    # Measure active speech only. Do not boost a quiet fragment or gate its tail.
    count = len(samples) // _FRAME
    frames = samples[:count * _FRAME].reshape(count, _FRAME)
    levels = np.std(frames, axis=1)
    active = levels[levels > 0.025]
    if len(active) < 8:
        return 1.0
    rms = np.sqrt(np.mean(active**2))
    return float(np.clip((0.15 / rms) ** 0.75, 0.63, 1.0))


@dataclass
class SpeechFragment:
    samples: np.ndarray
    language: str
    sentence: int
    phrase: str
    left: bool = False
    right: bool = False

    def connect(self, following):
        if self.sentence == following.sentence and self.language != following.language:
            self.right = following.left = True

    def output(self):
        y = self.samples
        if not (self.left or self.right) or len(y) < 12 * _FRAME or not np.isfinite(y).all():
            return y
        # Do not shorten the deliberate pause following a clause.
        start = _padding(y) if self.left else 0
        tail = _padding(y[::-1]) if self.right and not self.phrase.endswith((",", ";", ":", "…", "—")) else 0
        result = y[start:len(y) - tail].copy()
        result *= _gain(y)
        # Taper only quiet inner edges. No overlap of spoken words or added gap.
        if self.left and np.max(np.abs(result[:len(_RAMP)])) < 0.04:
            result[:len(_RAMP)] *= _RAMP
        if self.right and np.max(np.abs(result[-len(_RAMP):])) < 0.04:
            result[-len(_RAMP):] *= _RAMP[::-1]
        return result
