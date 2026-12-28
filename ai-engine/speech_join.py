"""Smooth Swara/Piper language changes inside a sentence at 22,050 Hz."""

from dataclasses import dataclass

import numpy as np

# Use short analysis windows and retain a quiet margin for breath and consonants.
_FRAME = 220
_MARGIN = 5
_NORMAL_CUT = 20
_MAX_CUT = 40
_RAMP = np.sin(np.linspace(0, np.pi / 2, 66, dtype=np.float32)) ** 2
_ONSET = np.sin(np.linspace(0, np.pi / 2, 12, dtype=np.float32)) ** 2
_WINDOW = np.hanning(4 * _FRAME)


def _speech_band(samples, count):
    """Measure the Swara onset above 100 Hz without filtering the recording."""
    # One 40 ms window per 10 ms decision. A slowly drifting baseline can
    # otherwise trigger the detector several hundred ms before the first word.
    half = 3 * _FRAME // 2
    section = np.pad(samples[:(count + 2) * _FRAME], half, mode="reflect")
    windows = np.lib.stride_tricks.sliding_window_view(section, len(_WINDOW))[::_FRAME][:count]
    power = np.abs(np.fft.rfft(windows * _WINDOW, axis=1)[:, 4:]) ** 2
    return np.sqrt(power.sum(axis=1) * 2 / (len(_WINDOW) * np.sum(_WINDOW**2)))


def _padding(samples, swara_onset=False, *, english=False):
    """Return removable leading frames of low-level padding, in samples."""
    count = min(_MARGIN + _MAX_CUT, len(samples) // _FRAME)
    if count <= _MARGIN:
        return 0
    frames = samples[:count * _FRAME].reshape(count, _FRAME)
    # Swara can carry a low, slowly varying offset even when no one is speaking.
    # A peak or a brief burst of high-frequency energy protects a soft consonant.
    level = np.std(frames, axis=1)
    peak = np.max(np.abs(frames), axis=1)
    # Keep soft speech, transient peaks and high-frequency fricatives. Only
    # discount a low-frequency offset at the start of an original Swara turn.
    if swara_onset:
        band = _speech_band(samples, count)
        level = np.where(band < 0.0018, 0, level)
    delta = np.std(np.diff(frames, axis=1), axis=1)
    active = (
        (level >= 0.008)
        | (peak >= 0.036)
        | (delta >= 0.004)
    )
    # Some code and unit readings start with more than 250 ms of padding.
    # Extend the search only up to a detected onset, and keep the original
    # budget if the extra interval contains even a low-level voiced sound.
    first = int(np.argmax(active)) if active.any() else min(count, _MARGIN + _NORMAL_CUT)
    if first > _MARGIN + _NORMAL_CUT:
        extra = slice(_NORMAL_CUT, first - _MARGIN)
        if np.any(level[extra] >= 0.003) or np.any(peak[extra] >= 0.018):
            first = _MARGIN + _NORMAL_CUT
    cut = min(max(0, first - _MARGIN) * _FRAME, len(samples) // 4)
    if cut:
        # A brief fricative can be quieter than the two-frame vowel guard.
        # Test the partial frame too when the quarter-window cap cuts through
        # it. Retain one full frame before a weak burst and leave the other
        # side of the word alone.
        bursts = np.flatnonzero(delta[:(cut + _FRAME - 1) // _FRAME] >= 0.0015)
        if bursts.size:
            cut = max(0, int(bursts[0]) - 1) * _FRAME
    if english and cut:
        # Keep a weak sustained consonant that precedes the main vowel.
        # Restrict the guard to what would actually be cut, with one frame
        # of headroom. Do not extend an already protected weak tail.
        weak = level[:first] >= 0.003
        runs = np.flatnonzero(weak[:-1] & weak[1:])
        if runs.size and runs[0] * _FRAME < cut:
            cut = max(0, int(runs[0]) - 1) * _FRAME
    return cut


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
    converted: bool = False

    def connect(self, following):
        if self.sentence == following.sentence and self.language != following.language:
            self.right = following.left = True

    def output(self):
        y = self.samples
        if not (self.left or self.right) or len(y) < 12 * _FRAME or not np.isfinite(y).all():
            return y
        # Do not shorten the deliberate pause following a clause.
        english = self.language == "en"
        start = _padding(y, swara_onset=self.language == "bn" and not self.converted,
                         english=english) if self.left else 0
        clause = self.phrase.rstrip("”’\"')]}").endswith((",", ";", ":", "…", "—"))
        tail = _padding(y[::-1], english=english) if self.right and not clause else 0
        if self.converted:
            # The converter can soften consonants. Keep about 80 ms at an
            # onset and 120 ms at a word ending when that much is available.
            start = max(0, start - 3 * _FRAME)
            tail = max(0, tail - 7 * _FRAME)
        result = y[start:len(y) - tail].copy()
        result *= _gain(y)
        # A converted turn can start on a nonzero sample. Ease just
        # the first half millisecond without shortening or moving the word.
        if self.left and np.max(np.abs(result[:len(_RAMP)])) < 0.04:
            result[:len(_RAMP)] *= _RAMP
        elif self.left and self.converted and abs(result[0]) > 0.015:
            result[:len(_ONSET)] *= _ONSET
        if self.right and np.max(np.abs(result[-len(_RAMP):])) < 0.04:
            result[-len(_RAMP):] *= _RAMP[::-1]
        return result
