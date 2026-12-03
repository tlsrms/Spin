"""Original, gently driving lunar house: glass plucks, warm chords and a clear pulse."""

from functools import lru_cache
import math
import wave

import numpy as np

from chapter_one_score import HARMONY, score
from generate_demo_content import RATE
from generate_neon_finale import drum_bank, envelope, frequency, mix_at, tone


@lru_cache(maxsize=96)
def instrument(midi, duration, kind):
    t = np.arange(round(duration * RATE), dtype=np.float32) / RATE
    phase = 2 * np.pi * frequency(midi) * t
    if kind == "glass":
        sound = np.sin(phase + 1.1 * np.exp(-t * 18) * np.sin(phase * 2))
        sound += .16 * np.sin(phase * 3) * np.exp(-t * 13)
        return sound * envelope(t, duration, .003, 1.8)
    # A mellow electric-piano voice keeps accompaniment behind the playable melody.
    sound = np.sin(phase) + .24 * np.sin(phase * 2) * np.exp(-t * 4)
    sound += .07 * np.sin(phase * 4) * np.exp(-t * 9)
    return sound * envelope(t, duration, .012, 1.4)


def chord(buffer, start, harmony, duration, gain):
    for index, midi in enumerate(harmony.voices):
        pan = (index / (len(harmony.voices) - 1) * 2 - 1) * .65
        mix_at(buffer, start, instrument(midi, duration, "keys"), gain, pan)


def arrange_bar(buffer, bank, stage, bar_index):
    beat = 60 / stage.bpm
    start = bar_index * 4 * beat
    passage = stage.passages[bar_index // 4]
    harmony = HARMONY[bar_index % 4]
    if passage.groove == "outro":
        if bar_index % 4 == 0:
            chord(buffer, start, HARMONY[0], beat * 12, .055)
            mix_at(buffer, start, tone(HARMONY[0].bass, beat * 6, "bass"), .14)
        return
    calm = passage.groove in ("intro", "break")
    chord(buffer, start, harmony, beat * 3.6, .028 if calm else .04)
    for step in (0, 2):
        mix_at(buffer, start + step * beat, tone(harmony.bass, beat * 1.4, "bass"), .17)
    for step in range(4):
        mix_at(buffer, start + step * beat, bank[0], .3 if calm else .4)
        if step % 2:
            mix_at(buffer, start + step * beat, bank[1], .06 if calm else .15, .08)
        mix_at(buffer, start + step * beat, bank[2], .025, -.35)
    if not calm:
        for step in (.5, 1.5, 2.5, 3.5):
            mix_at(buffer, start + step * beat, bank[2], .022, .35)
        # Warm offbeat chords add motion without competing with the lead's attacks.
        for step in (1.5, 3.5):
            chord(buffer, start + step * beat, harmony, beat * .7, .018)
    if passage.groove == "lift":
        mix_at(buffer, start + 3.5 * beat, bank[3], .025, .4)
        for index, midi in enumerate(harmony.voices[:3]):
            mix_at(buffer, start, tone(midi + 12, beat * 4, "pad"), .012, (index - 1) * .6)
    if bar_index % 4 == 0 and passage.energy >= .6:
        mix_at(buffer, start, bank[4], .035, -.2)


def render_audio(stage, path):
    beat = 60 / stage.bpm
    count = round(stage.duration * RATE)
    buffer = np.zeros((count, 2), dtype=np.float32)
    bank = drum_bank(np.random.default_rng(1202026))
    for bar_index in range(len(stage.passages) * 4):
        arrange_bar(buffer, bank, stage, bar_index)
    for note in score(stage):
        time = note.tick / 4 * beat
        sound = instrument(note.midi, beat * .85, "glass")
        pan = -.2 if note.lane == 0 else .2
        mix_at(buffer, time, sound, .34, pan)
        mix_at(buffer, time + beat * 1.5, sound, .025, -pan * 2)
    # Resolve phrases already contain their musical tail; short lessons have separate tail bars.
    if stage.tail_bars:
        ending = len(stage.passages) * 16 * beat
        chord(buffer, ending, HARMONY[0], stage.duration - ending, .035)
    else:
        ending = (len(stage.passages) - 1) * 16 * beat
    np.tanh(buffer * 1.08, out=buffer)
    buffer *= .87 / max(.001, float(np.max(np.abs(buffer))))
    times = np.arange(count, dtype=np.float32) / RATE
    tail = np.clip((times - ending) / (stage.duration - ending), 0, 1)
    fade = np.minimum(times / .003, 1) * (1 - tail * tail * (3 - 2 * tail))
    buffer *= fade[:, None]
    if not np.isfinite(buffer).all():
        raise ValueError(f"Non-finite audio: {stage.stem}")
    pcm = np.round(buffer * 32767).astype("<i2")
    with wave.open(str(path), "wb") as stream:
        stream.setnchannels(2)
        stream.setsampwidth(2)
        stream.setframerate(RATE)
        stream.writeframes(pcm.tobytes())
    rms = math.sqrt(float(np.mean(buffer ** 2)))
    print(f"  {stage.duration:.3f}s stereo, peak .87, RMS {20 * math.log10(max(rms, 1e-9)):.1f} dBFS", flush=True)
    instrument.cache_clear()
