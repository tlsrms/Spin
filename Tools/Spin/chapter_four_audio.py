"""Original driving synth arrangement; no samples or third-party music.

Lead attacks are taken exclusively from the same score that writes the chart.
Drums and accompaniment change between driving, halftime and weightless sections.
"""

from functools import lru_cache
import math
import wave

import numpy as np

from chapter_four_score import HARMONY, score
from generate_demo_content import RATE
from generate_neon_finale import drum_bank, envelope, frequency, mix_at


@lru_cache(maxsize=256)
def instrument(midi, duration, kind):
    t = np.arange(round(duration * RATE), dtype=np.float32) / RATE
    phase = 2 * np.pi * frequency(midi) * t
    if kind == "lead":
        # Short, rounded pulse harmonics with a glassy transient, distinct from Chapter 3's mallets.
        sound = np.sin(phase + .8 * np.exp(-t * 28) * np.sin(phase * 2))
        for harmonic in (2, 3, 5, 7):
            sound += .42 / harmonic * np.sin(phase * harmonic) * np.exp(-t * harmonic * 3)
        return sound * envelope(t, duration, .003, 1.4)
    if kind == "bass":
        sound = np.sin(phase) + .26 * np.sin(phase * 2) + .16 * np.sin(phase * 3)
        return np.tanh(sound * 1.3) * envelope(t, duration, .004, 1.2)
    if kind == "pad":
        sound = np.sin(phase) + .35 * np.sin(phase * 1.0015) + .12 * np.sin(phase * 3)
        return sound * envelope(t, duration, .11, .65)
    if kind == "chord":
        sound = np.zeros(len(t), dtype=np.float32)
        for harmonic in range(1, 9):
            weight = np.exp(-harmonic * (.21 + t * 1.1)) / harmonic
            sound += (np.sin(phase * harmonic) + .3 * np.sin(phase * harmonic * 1.003)) * weight
        return sound * envelope(t, duration, .008, 1.4)
    if kind == "bell":
        sound = np.sin(phase) + .22 * np.sin(phase * 2) * np.exp(-t * 8)
        return sound * envelope(t, duration, .006, 1.6)
    raise ValueError(f"Unknown instrument: {kind}")


def percussion(rng):
    kick, clap, hat, open_hat, crash = drum_bank(rng)
    t = np.arange(round(.2 * RATE), dtype=np.float32) / RATE
    noise = rng.uniform(-1, 1, len(t)).astype(np.float32)
    snare = (.55 * noise + .3 * np.sin(2 * np.pi * 185 * t))
    snare *= np.exp(-t * 23) * np.minimum(t / .002, 1)
    t = np.arange(round(.28 * RATE), dtype=np.float32) / RATE
    tom = np.sin(2 * np.pi * (85 * t + 65 * .025 * (1 - np.exp(-t / .025))))
    tom *= np.exp(-t * 16) * np.minimum(t / .003, 1)
    return dict(kick=kick, clap=clap, hat=hat, open_hat=open_hat, crash=crash, snare=snare, tom=tom)


def chord(buffer, start, voices, duration, kind, gain):
    for index, midi in enumerate(voices):
        pan = (index * 2 / max(1, len(voices) - 1) - 1) * .68
        mix_at(buffer, start, instrument(midi, duration, kind), gain, pan)


def arrange_bar(drums, backing, bank, bar_index, stage):
    beat = 60 / stage.bpm
    start = bar_index * 4 * beat
    passage = stage.passages[bar_index // 4]
    harmony = HARMONY[bar_index % 4]
    energy, groove = passage.energy, passage.groove
    if passage.phrase == "dock":
        if bar_index % 4 == 0:
            chord(backing, start, HARMONY[0].voices, 12 * beat, "pad", .046)
            mix_at(backing, start, instrument(40, 10 * beat, "pad"), .07)
        return

    chord(backing, start, harmony.voices, 3.98 * beat, "pad", .021 + .008 * energy)
    if groove in ("intro", "break", "outro"):
        chord(backing, start, harmony.voices[:4], 2.8 * beat, "bell", .028)
        mix_at(backing, start, instrument(harmony.bass, 3.7 * beat, "pad"), .085)
        if groove == "intro":
            for step in (0, 2):
                mix_at(drums, start + step * beat, bank["kick"], .24)
        if groove == "break" and energy > .25:
            mix_at(drums, start + 2 * beat, bank["snare"], .13)
            for step in (.5, 1.5, 2.5, 3.5):
                mix_at(drums, start + step * beat, bank["hat"], .025, -.35)
        return

    kicks = (0, 1.5, 3) if groove == "half" else (0, 1, 2, 3)
    for step in kicks:
        mix_at(drums, start + step * beat, bank["kick"], .57 + energy * .12)
    for step in ((2,) if groove == "half" else (1, 3)):
        mix_at(drums, start + step * beat, bank["snare"], .32 + energy * .08)
        mix_at(drums, start + step * beat, bank["clap"], .1, .16)
    for step in range(8):
        open_step = step % 2 and energy > .8
        mix_at(drums, start + step * beat / 2, bank["open_hat"] if open_step else bank["hat"],
               .03 + energy * .015, -.45 if step % 2 else .45)
    if energy > .85:
        for step in (2.75, 3.75):
            mix_at(drums, start + step * beat, bank["hat"], .023, .55)

    # A 3+3+2 eighth-note accent repeats against the steady kick.
    bass_steps = (0, .5, 1.5, 2, 3, 3.5)
    intervals = (0, 12, 0, 7, 0, 12)
    for step, interval in zip(bass_steps, intervals):
        gain = .27 if step in (0, 1.5, 3) else .17
        mix_at(backing, start + step * beat,
               instrument(harmony.bass + interval, .44 * beat, "bass"), gain)
    for step in ((0, 1.5, 3) if energy < .8 else (0, 1.5, 2.5, 3)):
        chord(backing, start + step * beat, harmony.voices[:4], .64 * beat, "chord", .04 + energy * .012)
    if energy >= .7:
        for step in range(8):
            midi = harmony.voices[(step + bar_index) % len(harmony.voices)]
            mix_at(backing, start + (step * .5 + .25) * beat,
                   instrument(midi, .23 * beat, "bell"), .023, -.65 if step % 2 else .65)
    if bar_index % 4 == 0:
        mix_at(drums, start, bank["crash"], .035 + energy * .025, -.15)
    if bar_index % 4 == 3 and energy >= .7:
        for index, step in enumerate((2.5, 3, 3.5, 3.75) if groove == "build" else (3.25, 3.75)):
            mix_at(drums, start + step * beat, bank["tom"], .11 + index * .025,
                   -.35 if index % 2 else .35)


def render_audio(stage, path):
    beat = 60 / stage.bpm
    count = round(stage.duration * RATE)
    drums = np.zeros((count, 2), dtype=np.float32)
    backing = np.zeros_like(drums)
    lead = np.zeros_like(drums)
    rng = np.random.default_rng(314803)
    bank = percussion(rng)
    for bar_index in range(len(stage.passages) * 4):
        arrange_bar(drums, backing, bank, bar_index, stage)

    notes = list(score(stage))
    onsets = sorted({note.tick for note in notes})
    gaps = {left: (right - left) / 4 * beat for left, right in zip(onsets, onsets[1:])}
    for note in notes:
        time = note.tick / 4 * beat
        passage = stage.passages[note.tick // 64]
        calm = passage.groove in ("intro", "break", "outro")
        length = min(beat * (2.4 if calm else .62), gaps.get(note.tick, 4 * beat) * .85)
        sound = instrument(note.midi, length, "bell" if calm else "lead")
        pan = -.2 if note.lane == 0 else .2
        mix_at(lead, time, sound, .34, pan)
        mix_at(lead, time + .75 * beat, sound, .034, -pan * 3)
        mix_at(lead, time + 1.5 * beat, sound, .014, pan * 3)
        if passage.energy >= .95:
            mix_at(lead, time, instrument(note.midi + 12, length, "bell"), .035, -pan)

    for index, passage in enumerate(stage.passages):
        if passage.groove != "build":
            continue
        duration = 8 * beat
        t = np.arange(round(duration * RATE), dtype=np.float32) / RATE
        sweep = np.sin(2 * np.pi * (110 * t + 95 * t * t))
        noise = rng.uniform(-1, 1, len(t)).astype(np.float32)
        riser = (.18 * noise + .15 * sweep) * (t / duration) ** 2
        riser *= np.clip((duration - t) / .02, 0, 1)
        mix_at(backing, (index * 16 + 8) * beat, riser, .17)

    times = np.arange(count, dtype=np.float32) / RATE
    duck = .7 + .3 * (1 - np.exp(-np.remainder(times, beat) / beat * 10))
    for index, passage in enumerate(stage.passages):
        if passage.groove in ("intro", "break", "outro", "half"):
            start, end = round(index * 16 * beat * RATE), round((index + 1) * 16 * beat * RATE)
            duck[start:end] = 1
    backing *= duck[:, None]
    if stage.tail_bars:
        ending = len(stage.passages) * 16 * beat
        chord(backing, ending, HARMONY[0].voices, stage.tail_bars * 4 * beat, "pad", .035)
    else:
        ending = (len(stage.passages) - 1) * 16 * beat
    drums += backing
    drums += lead
    del backing, lead
    np.tanh(drums * 1.12, out=drums)
    drums *= .9 / max(.001, float(np.max(np.abs(drums))))
    tail = np.clip((times - ending) / (stage.duration - ending), 0, 1)
    fade = np.minimum(times / .003, 1) * (1 - tail * tail * (3 - 2 * tail))
    drums *= fade[:, None]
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
