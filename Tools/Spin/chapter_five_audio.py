"""Original glass/plasma synth arrangement with broken beats; no external samples.

The dry lead is rendered directly from the playable score, including both chord
voices. Accompaniment drops back during rests and the finale's breathing section.
"""

from functools import lru_cache
import math
import wave

import numpy as np

from chapter_five_score import HARMONY, score
from generate_demo_content import RATE
from generate_neon_finale import drum_bank, envelope, frequency, mix_at


@lru_cache(maxsize=256)
def instrument(midi, duration, kind):
    t = np.arange(round(duration * RATE), dtype=np.float32) / RATE
    phase = 2 * np.pi * frequency(midi) * t
    if kind == "lead":
        sound = np.sin(phase + 1.2 * np.exp(-t * 25) * np.sin(phase * 2.002))
        sound += .19 * np.sin(phase * 3) * np.exp(-t * 15)
        sound += .07 * np.sin(phase * 5) * np.exp(-t * 32)
        return sound * envelope(t, duration, .002, 1.25)
    if kind == "bass":
        sound = np.sin(phase) + .38 * np.sin(phase * 2) + .2 * np.sin(phase * 4)
        return np.tanh(sound * 1.6) * envelope(t, duration, .003, .95)
    if kind == "pad":
        sound = np.sin(phase) + .25 * np.sin(phase * 1.002) + .1 * np.sin(phase * 2)
        return sound * envelope(t, duration, .09, .7)
    if kind == "chord":
        sound = np.sin(phase) + .27 * np.sin(phase * 2) + .1 * np.sin(phase * 4)
        return sound * envelope(t, duration, .006, 1.7)
    if kind == "bell":
        sound = np.sin(phase) + .18 * np.sin(phase * 3.001) * np.exp(-t * 12)
        return sound * envelope(t, duration, .003, 1.4)
    raise ValueError(f"Unknown instrument: {kind}")


def percussion(rng):
    kick, clap, hat, open_hat, crash = drum_bank(rng)
    t = np.arange(round(.18 * RATE), dtype=np.float32) / RATE
    noise = rng.uniform(-1, 1, len(t)).astype(np.float32)
    snap = (.62 * noise + .28 * np.sin(2 * np.pi * 205 * t))
    snap *= np.minimum(t / .0015, 1) * np.exp(-t * 30)
    return dict(kick=kick, snare=snap, clap=clap, hat=hat, open_hat=open_hat, crash=crash)


def chord(buffer, start, voices, duration, kind, gain):
    for index, midi in enumerate(voices):
        pan = (index * 2 / max(1, len(voices) - 1) - 1) * .72
        mix_at(buffer, start, instrument(midi, duration, kind), gain, pan)


def arrange_bar(drums, backing, bank, bar_index, stage):
    beat = 60 / stage.bpm
    start = bar_index * 4 * beat
    passage = stage.passages[bar_index // 4]
    harmony = HARMONY[bar_index % 4]
    energy, groove = passage.energy, passage.groove
    if passage.phrase == "dock":
        if bar_index % 4 == 0:
            chord(backing, start, HARMONY[0].voices, 12 * beat, "pad", .04)
        return
    chord(backing, start, harmony.voices, 3.98 * beat, "pad", .017 + energy * .008)
    if groove in ("intro", "break", "outro"):
        chord(backing, start, harmony.voices[:3], 2.9 * beat, "bell", .025)
        mix_at(backing, start, instrument(harmony.bass, 3.6 * beat, "pad"), .065)
        if groove == "intro":
            for step in (0, 2):
                mix_at(drums, start + step * beat, bank["kick"], .21)
        return

    kicks = (0, 1.75, 2.5) if bar_index % 2 == 0 else (0, .75, 2, 3.5)
    if groove == "half":
        kicks = (0, 2.75)
    for step in kicks:
        mix_at(drums, start + step * beat, bank["kick"], .5 + energy * .11)
    for step in ((2,) if groove == "half" else (1, 3)):
        mix_at(drums, start + step * beat, bank["snare"], .36 + energy * .08)
        mix_at(drums, start + step * beat, bank["clap"], .07, .2)
    for step in range(8):
        mix_at(drums, start + step * beat / 2, bank["hat"], .025 + .012 * (step % 2),
               -.45 if step % 2 else .45)
    if energy > .7:
        for step in (.75, 2.75):
            mix_at(drums, start + step * beat, bank["snare"], .055, -.25)
    if energy > .85:
        mix_at(drums, start + 3.5 * beat, bank["open_hat"], .035, .45)

    for step, interval in zip((0, .75, 1.5, 2, 2.75, 3.5), (0, 12, 0, 7, 12, 0)):
        mix_at(backing, start + step * beat, instrument(harmony.bass + interval, .42 * beat, "bass"),
               .24 if step in (0, 2) else .17)
    for step in (0, 1.5, 2.75):
        chord(backing, start + step * beat, harmony.voices[:4], .52 * beat, "chord", .033 + energy * .01)
    if bar_index % 4 == 0:
        mix_at(drums, start, bank["crash"], .028 + energy * .02, -.2)
    if groove == "build" and bar_index % 4 == 3:
        for index, step in enumerate((2.5, 3, 3.5, 3.75)):
            mix_at(drums, start + step * beat, bank["snare"], .075 + index * .025,
                   -.35 if index % 2 else .35)


def render_audio(stage, path):
    beat = 60 / stage.bpm
    count = round(stage.duration * RATE)
    drums = np.zeros((count, 2), dtype=np.float32)
    backing = np.zeros_like(drums)
    lead = np.zeros_like(drums)
    rng = np.random.default_rng(517168)
    bank = percussion(rng)
    for index in range(len(stage.passages) * 4):
        arrange_bar(drums, backing, bank, index, stage)

    notes = list(score(stage))
    onsets = sorted({note.tick for note in notes})
    gaps = {left: (right - left) / 4 * beat for left, right in zip(onsets, onsets[1:])}
    for note in notes:
        time = note.tick / 4 * beat
        passage = stage.passages[note.tick // 64]
        calm = passage.groove in ("intro", "break", "outro")
        length = min(beat * (2.3 if calm else .72), gaps.get(note.tick, 4 * beat) * .88)
        sound = instrument(note.midi, length, "bell" if calm else "lead")
        pan = -.22 if note.lane == 0 else .22
        mix_at(lead, time, sound, .36, pan)
        mix_at(lead, time + .75 * beat, sound, .026, -pan * 3)
        mix_at(lead, time + 1.5 * beat, sound, .009, pan * 3)

    times = np.arange(count, dtype=np.float32) / RATE
    duck = .68 + .32 * (1 - np.exp(-np.remainder(times, beat) / beat * 12))
    for index, passage in enumerate(stage.passages):
        if passage.groove in ("intro", "break", "outro", "half"):
            start, end = round(index * 16 * beat * RATE), round((index + 1) * 16 * beat * RATE)
            duck[start:end] = 1
        if passage.groove == "build":
            duration = 8 * beat
            t = np.arange(round(duration * RATE), dtype=np.float32) / RATE
            sweep = np.sin(2 * np.pi * (130 * t + 110 * t * t))
            noise = rng.uniform(-1, 1, len(t)).astype(np.float32)
            riser = (.1 * noise + .16 * sweep) * (t / duration) ** 2
            riser *= np.clip((duration - t) / .025, 0, 1)
            mix_at(backing, (index * 16 + 8) * beat, riser, .12)
    backing *= duck[:, None]
    if stage.tail_bars:
        ending = len(stage.passages) * 16 * beat
        chord(backing, ending, HARMONY[0].voices, stage.tail_bars * 4 * beat, "pad", .028)
    else:
        ending = (len(stage.passages) - 1) * 16 * beat
    drums += backing
    drums += lead
    del backing, lead
    np.tanh(drums * 1.1, out=drums)
    drums *= .9 / max(.001, float(np.max(np.abs(drums))))
    tail = np.clip((times - ending) / (stage.duration - ending), 0, 1)
    drums *= (np.minimum(times / .003, 1) * (1 - tail * tail * (3 - 2 * tail)))[:, None]
    if not np.isfinite(drums).all():
        raise ValueError(f"Non-finite audio in {stage.stem}")
    pcm = np.round(np.clip(drums, -1, 1) * 32767).astype("<i2")
    with wave.open(str(path), "wb") as stream:
        stream.setnchannels(2)
        stream.setsampwidth(2)
        stream.setframerate(RATE)
        stream.writeframes(pcm.tobytes())
    rms = math.sqrt(float(np.mean(drums ** 2)))
    print(f"  audio: {stage.duration:.3f}s stereo, peak {np.max(np.abs(drums)):.3f}, "
          f"RMS {20 * math.log10(max(rms, 1e-9)):.1f} dBFS", flush=True)
    instrument.cache_clear()
