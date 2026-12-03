"""Warm, readable downtempo music for DAWN ORBIT; no samples or external audio."""

from functools import lru_cache
import math
import wave
import numpy as np

from chapter_zero_score import HARMONY, score
from generate_demo_content import RATE
from generate_neon_finale import drum_bank, envelope, frequency, mix_at, tone


@lru_cache(maxsize=64)
def melody_tone(midi, duration):
    t = np.arange(round(duration * RATE), dtype=np.float32) / RATE
    phase = 2 * np.pi * frequency(midi) * t
    sound = np.sin(phase + .65 * np.exp(-t * 14) * np.sin(phase * 2))
    sound += .12 * np.sin(phase * 3) * np.exp(-t * 12)
    return sound * envelope(t, duration, .004, 1.7)


def arrange_bar(buffer, bank, stage, bar_index):
    beat = 60 / stage.bpm
    start = bar_index * 4 * beat
    passage = stage.passages[bar_index // 4]
    harmony = HARMONY[bar_index % 4]
    calm = passage.groove in ("intro", "break")
    for index, midi in enumerate(harmony.voices):
        mix_at(buffer, start, tone(midi, beat * 4.2, "pad"), .025, (index / 3 * 2 - 1) * .65)
    for step in (0, 2):
        mix_at(buffer, start + step * beat, tone(harmony.bass, beat * 1.6, "bass"), .16)
    # The quarter-note pulse stays audible even in the interlude. The melody owns the offbeats.
    for step in range(4):
        mix_at(buffer, start + step * beat, bank[0], .28 if calm else .36)
        if step % 2:
            mix_at(buffer, start + step * beat, bank[1], .07 if calm else .14, .12)
        mix_at(buffer, start + step * beat, bank[2], .018, -.25)
    if passage.groove == "lift":
        for step in (1, 3):
            for index, midi in enumerate(harmony.voices[:3]):
                mix_at(buffer, start + step * beat, tone(midi + 12, beat * .75, "bell"), .025, (index - 1) * .5)


def render_audio(stage, path):
    beat = 60 / stage.bpm
    count = round(stage.duration * RATE)
    backing = np.zeros((count, 2), dtype=np.float32)
    lead = np.zeros_like(backing)
    bank = drum_bank(np.random.default_rng(1102026))
    for bar_index in range(len(stage.passages) * 4):
        arrange_bar(backing, bank, stage, bar_index)
    for note in score(stage):
        time = note.tick / 4 * beat
        sound = melody_tone(note.midi, beat * .9)
        pan = -.2 if note.lane == 0 else .2
        mix_at(lead, time, sound, .33, pan)
        # A quiet, diffuse echo adds space without disguising the next playable attack.
        mix_at(lead, time + beat * 1.5, sound, .025, -pan * 2)
    ending = len(stage.passages) * 16 * beat
    for index, midi in enumerate(HARMONY[0].voices):
        mix_at(backing, ending, tone(midi, stage.duration - ending, "pad"), .028, (index - 1.5) * .35)
    backing += lead
    del lead
    np.tanh(backing * 1.1, out=backing)
    backing *= .86 / max(.001, float(np.max(np.abs(backing))))
    times = np.arange(count, dtype=np.float32) / RATE
    tail = np.clip((times - ending) / (stage.duration - ending), 0, 1)
    fade = np.minimum(times / .004, 1) * (1 - tail * tail * (3 - 2 * tail))
    backing *= fade[:, None]
    if not np.isfinite(backing).all():
        raise ValueError(f"Non-finite audio: {stage.stem}")
    pcm = np.round(backing * 32767).astype("<i2")
    with wave.open(str(path), "wb") as stream:
        stream.setnchannels(2)
        stream.setsampwidth(2)
        stream.setframerate(RATE)
        stream.writeframes(pcm.tobytes())
    rms = math.sqrt(float(np.mean(backing ** 2)))
    print(f"  {stage.duration:.3f}s stereo, peak .86, RMS {20 * math.log10(max(rms, 1e-9)):.1f} dBFS", flush=True)
    melody_tone.cache_clear()
