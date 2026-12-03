"""Original electro-funk arrangement for Chapter 3 (NumPy, no external samples).

Only render_audio writes a file. Existing synthesis primitives are reused without
running the lesson generators. Lead onsets always come from the shared score.
"""

from functools import lru_cache
import math
import wave

import numpy as np

from chapter_three_score import HARMONY, TICKS_PER_BEAT, score
from generate_demo_content import RATE
from generate_neon_finale import drum_bank, envelope, frequency, mix_at, tone


@lru_cache(maxsize=256)
def instrument(midi, duration, kind):
    t = np.arange(round(duration * RATE), dtype=np.float32) / RATE
    phase = 2 * np.pi * frequency(midi) * t
    if kind == "keys":
        # A warm tine piano, with a bright attack that softens into a sine tone.
        sound = np.sin(phase + 1.7 * np.exp(-t * 16) * np.sin(phase * 2))
        sound += .18 * np.sin(phase * 3) * np.exp(-t * 9)
        return sound * envelope(t, duration, .004, 1.7)
    if kind == "mallet":
        sound = np.sin(phase + .85 * np.exp(-t * 22) * np.sin(phase * 2))
        sound += .26 * np.sin(phase * 2) * np.exp(-t * 12)
        return sound * envelope(t, duration, .003, 1.6)
    if kind == "bass":
        sound = np.sin(phase) + .36 * np.sin(phase * 2) + .12 * np.sin(phase * 3)
        sound += .13 * np.sin(phase * 4) * np.exp(-t * 28)
        return np.tanh(sound * 1.25) * envelope(t, duration, .003, 1.5)
    if kind == "clav":
        sound = sum(np.sin(phase * h) * math.exp(-h / 3) / h for h in range(1, 9))
        return sound * envelope(t, duration, .002, 2.8)
    if kind == "brass":
        sound = np.zeros(len(t), dtype=np.float32)
        for harmonic in range(1, 9):
            # Time-varying brightness and a second detuned voice without saw aliasing.
            weight = np.exp(-harmonic * (.14 + t * 1.6)) / harmonic
            sound += (np.sin(phase * harmonic) + .32 * np.sin(phase * harmonic * 1.003)) * weight
        return sound * envelope(t, duration, .012, .8)
    if kind == "pad":
        return tone(midi, duration, "pad")
    raise ValueError(f"Unknown instrument: {kind}")


def percussion(rng):
    kick, clap, hat, open_hat, crash = drum_bank(rng)
    t = np.arange(round(.13 * RATE), dtype=np.float32) / RATE
    noise = rng.uniform(-1, 1, len(t)).astype(np.float32)
    snare = (noise * .6 + np.sin(2 * np.pi * 190 * t) * .28)
    snare *= np.exp(-t * 26) * np.minimum(t / .002, 1)
    t = np.arange(round(.17 * RATE), dtype=np.float32) / RATE
    conga = np.sin(2 * np.pi * (185 * t + .8 * (1 - np.exp(-t * 45))))
    conga += .3 * np.sin(2 * np.pi * 315 * t)
    conga *= np.exp(-t * 25) * np.minimum(t / .002, 1)
    return dict(kick=kick, clap=clap, hat=hat, open_hat=open_hat,
                crash=crash, snare=snare, conga=conga)


def play_chord(buffer, time, voices, duration, kind, gain, spread=.6):
    for index, midi in enumerate(voices):
        pan = (index * 2 / max(1, len(voices) - 1) - 1) * spread
        mix_at(buffer, time, instrument(midi, duration, kind), gain, pan)


def arrange_bar(drums, backing, bank, bar_index, stage):
    beat = 60 / stage.bpm
    start = bar_index * 4 * beat
    passage = stage.passages[bar_index // 4]
    energy, groove = passage.energy, passage.groove
    harmony = HARMONY[bar_index % 4]
    if passage.phrase == "resolve":
        if bar_index % 4 == 0:
            play_chord(backing, start, HARMONY[0].voices, beat * 12, "pad", .04)
            mix_at(backing, start, instrument(38, beat * 10, "pad"), .065)
        return

    play_chord(backing, start, harmony.voices, beat * 3.95, "pad", .019 + .009 * energy)
    if groove in ("break", "outro"):
        # Contrast comes from changing the groove and voicing, not only the volume.
        play_chord(backing, start, harmony.voices[:4], beat * 2.6, "keys", .035)
        mix_at(backing, start, instrument(harmony.bass + 12, beat * 3.8, "pad"), .075)
        if groove == "break" and energy > .3:
            mix_at(drums, start + 2 * beat, bank["snare"], .14)
            for step in (0, 1.5, 2.5, 3.5):
                mix_at(drums, start + step * beat, bank["hat"], .024, -.4)
        return

    breakbeat = groove == "breakbeat"
    kicks = (0, 1.5, 2.5) if breakbeat else (0, 1, 2, 3)
    for step in kicks:
        mix_at(drums, start + step * beat, bank["kick"], .55 + .15 * energy)
    if groove != "intro":
        for step in (1, 3):
            mix_at(drums, start + step * beat,
                   bank["snare"] if breakbeat else bank["clap"], .23 + .08 * energy)
    for step in range(8):
        open_step = step % 2 and energy >= .65 and not breakbeat
        mix_at(drums, start + step * beat / 2, bank["open_hat"] if open_step else bank["hat"],
               .027 + .014 * energy, .36 if step % 2 else -.3)
    if energy >= .6:
        for index, step in enumerate((.75, 1.5, 2.75, 3.5)):
            mix_at(drums, start + step * beat, bank["conga"], .04 + .028 * energy,
                   -.55 if index % 2 else .55)

    # Root/octave/fifth bass syncopation gives each harmony a small, repeating hook.
    bass_steps = (0, .75, 1.5, 2, 2.75, 3.5) if energy >= .6 else (0, 1.5, 2.5)
    intervals = (0, 12, 0, 7, 12, 7)
    for index, step in enumerate(bass_steps):
        mix_at(backing, start + step * beat,
               instrument(harmony.bass + intervals[index], beat * .58, "bass"), .2)
    for step in ((.5, 2.5) if energy < .65 else (.5, 1.5, 2.5, 3.5)):
        play_chord(backing, start + step * beat, harmony.voices[:4], beat * .65, "keys", .042)
    if energy >= .65:
        for step in (.75, 2.75):
            play_chord(backing, start + step * beat, harmony.voices[1:4], beat * .27,
                       "clav", .055, .8)
    if energy >= .85:
        for step in (0, 1.5, 3):
            play_chord(backing, start + step * beat, harmony.voices[:3], beat * .74,
                       "brass", .046, .72)
    if bar_index % 4 == 0:
        mix_at(drums, start, bank["crash"], .035 + .024 * energy, -.2)
    if bar_index % 4 == 3 and energy >= .7:
        steps = (2.5, 3, 3.5, 3.75) if groove == "build" else (3.25, 3.75)
        for index, step in enumerate(steps):
            mix_at(drums, start + step * beat, bank["snare"], .085 + .025 * index,
                   -.22 if index % 2 else .22)


def render_audio(stage, path):
    beat = 60 / stage.bpm
    count = round(stage.duration * RATE)
    drums = np.zeros((count, 2), dtype=np.float32)
    backing = np.zeros_like(drums)
    lead = np.zeros_like(drums)
    rng = np.random.default_rng(13601)  # Rebuilding produces identical audio.
    bank = percussion(rng)

    for bar_index in range(len(stage.passages) * 4):
        arrange_bar(drums, backing, bank, bar_index, stage)

    notes = list(score(stage))
    for note in notes:
        time = note.tick / TICKS_PER_BEAT * beat
        passage = stage.passages[note.tick // 64]
        calm = passage.groove in ("break", "outro")
        kind = "keys" if calm or passage.groove == "intro" else "mallet"
        length = beat * (2.3 if calm else .62)
        # Shorten fast-note releases so the melody remains readable in sixteenth bursts.
        if passage.phrase == "spark" and note.tick % 16 in (8, 9, 10, 11):
            length = beat * .36
        sound = instrument(note.midi, length, kind)
        pan = -.22 if note.lane == 0 else .22
        gain = .23 if calm else .3
        mix_at(lead, time, sound, gain, pan)
        mix_at(lead, time + beat * .75, sound, gain * .12, -pan * 2.5)
        mix_at(lead, time + beat * 1.5, sound, gain * .05, pan * 2.5)
        if passage.energy >= .85:
            mix_at(lead, time, instrument(note.midi, length, "brass"), .065, -pan * 2)
        if stage.stem == "PrismParade" and 72 * 16 <= note.tick < 80 * 16:
            mix_at(lead, time, instrument(note.midi + 12, length, "mallet"), .045, -pan)

    for index, passage in enumerate(stage.passages):
        if passage.groove != "build":
            continue
        duration = 8 * beat
        t = np.arange(round(duration * RATE), dtype=np.float32) / RATE
        progress = t / duration
        n = rng.uniform(-1, 1, len(t)).astype(np.float32)
        sweep = np.sin(2 * np.pi * (220 * t + 110 * t * t)) * .2
        riser = (n * .12 + sweep) * progress ** 2 * np.minimum((duration - t) / .025, 1)
        mix_at(backing, (index * 16 + 8) * beat, riser, .16)

    # Short ramps remove tails at the two large energy drops without sample clicks.
    for index, passage in enumerate(stage.passages):
        if index == 0 or passage.groove not in ("break", "outro"):
            continue
        if stage.passages[index - 1].groove in ("break", "outro"):
            continue
        cut = round(index * 16 * beat * RATE)
        ramp = round(.008 * RATE)
        for buffer in (drums, backing, lead):
            buffer[cut - ramp:cut] *= np.linspace(1, .15, ramp, dtype=np.float32)[:, None]
            buffer[cut:cut + ramp] *= np.linspace(.15, 1, ramp, dtype=np.float32)[:, None]

    if stage.tail_bars:
        ending = len(stage.passages) * 16 * beat
        play_chord(backing, ending, HARMONY[0].voices, stage.tail_bars * 4 * beat, "pad", .03)
    else:
        ending = (len(stage.passages) - 1) * 16 * beat

    # Only the accompaniment ducks under the kick; the playable lead keeps its attack.
    times = np.arange(count, dtype=np.float32) / RATE
    duck = .76 + .24 * (1 - np.exp(-np.remainder(times, beat) / beat * 9))
    for index, passage in enumerate(stage.passages):
        if passage.groove in ("break", "outro", "breakbeat"):
            left = round(index * 16 * beat * RATE)
            right = min(count, round((index + 1) * 16 * beat * RATE))
            duck[left:right] = 1
    backing *= duck[:, None]
    drums += backing
    drums += lead
    del backing, lead
    np.tanh(drums * 1.15, out=drums)
    drums *= .9 / max(.001, float(np.max(np.abs(drums))))
    tail = np.clip((times - ending) / (stage.duration - ending), 0, 1)
    fade = np.minimum(times / .004, 1) * (1 - tail * tail * (3 - 2 * tail))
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
