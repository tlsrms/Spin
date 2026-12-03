"""Render the 150-second Neon Orbit finale, chart and beat-synced stage show.

Requires numpy. Uses no samples or third-party music. Does not launch Unity.
Only NeonOrbit.wav, NeonOrbit.asset and NeonOrbitShow.asset are rewritten.
"""

from asset_paths import content_path, content_relative, ensure_content_directories
from collections import Counter
import math
import wave

import numpy as np

from generate_demo_content import RATE, write_audio_meta, write_track
from generate_stage_shows import FINALE_SECTIONS as SECTIONS, write_stage_show
from generate_stage_shows import (
    FINALE_EXTENSION_BAR, FINALE_SURGE_BAR, FINALE_PEAK_BAR,
    FINALE_RELEASE_BAR, FINALE_RESOLVE_BAR, FINALE_END_BAR,
)

BPM = 128
BEAT = 60 / BPM
BARS = FINALE_END_BAR
DURATION = BARS * 4 * BEAT

def section_at(bar):
    return next(section for section in reversed(SECTIONS) if bar >= section[0])


def make_chart():
    events = set()
    patterns = ((0, 1, 0, 1, 0, 1, 0, 1), (0, 0, 1, 1, 0, 1, 1, 0),
                (1, 0, 1, 0, 1, 1, 0, 0), (0, 1, 1, 0, 0, 1, 0, 1))
    for bar in range(FINALE_RESOLVE_BAR + 1):
        if bar >= FINALE_RELEASE_BAR:
            if bar == FINALE_RESOLVE_BAR:
                events.update((bar * 4, lane) for lane in (0, 1))
            else:
                # A full breath after the peak, then half notes and finally one note per bar.
                beats = (2,) if bar == FINALE_RELEASE_BAR else (0, 2) if bar < 76 else (0,)
                for ordinal, beat in enumerate(beats):
                    events.add((bar * 4 + beat, (bar + ordinal) % 2))
            continue
        if bar < 4:
            steps = (0, 2, 4, 6)
        elif bar < 8:
            steps = (0, 2, 3, 4, 6)
        elif bar < 16:
            steps = (0, 2, 4, 5, 6, 7) if bar < 12 else (0, 1, 2, 3, 4, 6, 7)
        elif bar < 32:
            steps = tuple(range(8)) if bar % 4 in (0, 2) else (0, 1, 2, 4, 5, 6) if bar % 4 == 1 else (0, 2, 3, 4, 6)
        elif bar < 36:
            steps = (0, 4)
        elif bar < 40:
            steps = (0, 2, 4, 6)
        elif bar < 48:
            steps = (0, 1, 2, 4, 6, 7) if bar < 44 else tuple(range(8))
        elif bar < FINALE_PEAK_BAR:
            steps = (0, 1, 2, 4, 5, 6) if bar % 4 == 3 else tuple(range(8))
        else:
            steps = tuple(range(7)) if bar == FINALE_RELEASE_BAR - 1 else tuple(range(8))

        # Phrase-end rests make the drops legible and give the player's hands a small release.
        if bar in (15, 47):
            steps = tuple(step for step in steps if step < 6)
        pattern = patterns[(bar // 2) % len(patterns)]
        for ordinal, step in enumerate(steps):
            lane = ordinal % 2 if bar < 8 or 32 <= bar < 40 else pattern[step]
            events.add((bar * 4 + step / 2, lane))
        if ((16 <= bar < 32 and bar % 4 == 3) or bar in (43, 51, 55, 59)
                or (FINALE_EXTENSION_BAR <= bar < FINALE_RELEASE_BAR and bar % 4 == 3)):
            # A chord accents the end of a phrase, never a dense stream of repeated chords.
            for lane in (0, 1):
                events.add((bar * 4 + 3, lane))
        if bar in (48, 56, FINALE_EXTENSION_BAR, FINALE_SURGE_BAR, FINALE_PEAK_BAR):
            for lane in (0, 1):
                events.add((bar * 4, lane))
    return sorted(events)


def frequency(midi):
    return 440 * 2 ** ((midi - 69) / 12)


def envelope(t, duration, attack=.006, power=1.5):
    return np.minimum(t / attack, 1) * np.maximum(0, 1 - t / duration) ** power


def tone(midi, duration, style, energy=1):
    t = np.arange(round(duration * RATE), dtype=np.float32) / RATE
    phase = 2 * np.pi * frequency(midi) * t
    if style == "bass":
        sound = np.tanh((np.sin(phase) + .28 * np.sin(phase * 2)) * 1.5) * .75
        return sound * envelope(t, duration, .004, 1.4)
    if style == "pad":
        sound = np.sin(phase) + .18 * np.sin(phase * 2) + .1 * np.sin(phase * 3)
        return sound * envelope(t, duration, .12, .55)
    if style == "bell":
        sound = np.sin(phase) + .12 * np.sin(phase * 2) + .035 * np.sin(phase * 3)
        return sound * envelope(t, duration, .008, 1.8)
    # A band-limited bright pluck / chord, with small detuning for width.
    sound = np.zeros(len(t), dtype=np.float32)
    partials = 7 if style == "chord" else 5
    for harmonic in range(1, partials + 1):
        weight = math.exp(-harmonic / (2.5 + energy * 3)) / harmonic
        sound += (np.sin(phase * harmonic) + .28 * np.sin(phase * harmonic * 1.0025)) * weight
    return sound * envelope(t, duration, .008, 1.2 if style == "chord" else 2.1)


def mix_at(buffer, seconds, sound, gain=1, pan=0):
    offset = round(seconds * RATE)
    count = min(len(sound), len(buffer) - offset)
    if offset < 0 or count <= 0:
        return
    buffer[offset:offset + count, 0] += sound[:count] * (gain * math.sqrt((1 - pan) / 2))
    buffer[offset:offset + count, 1] += sound[:count] * (gain * math.sqrt((1 + pan) / 2))


def drum_bank(rng):
    def noise(duration):
        return rng.uniform(-1, 1, round(duration * RATE)).astype(np.float32)
    t = np.arange(round(.34 * RATE), dtype=np.float32) / RATE
    phase = 2 * np.pi * (47 * t + 95 * .021 * (1 - np.exp(-t / .021)))
    kick = np.sin(phase) * np.exp(-t * 15) * np.minimum(t / .001, 1)
    t = np.arange(round(.22 * RATE), dtype=np.float32) / RATE
    clap_env = sum(np.where(t >= delay, np.exp(-np.maximum(0, t - delay) * 45), 0) for delay in (0, .009, .021))
    clap = (noise(.22) * .42 + np.sin(2 * np.pi * 185 * t) * .1) * clap_env
    t = np.arange(round(.07 * RATE), dtype=np.float32) / RATE
    n = noise(.07)
    hat = np.diff(n, prepend=n[0]) * np.exp(-t * 65)
    t = np.arange(round(.22 * RATE), dtype=np.float32) / RATE
    n = noise(.22)
    open_hat = np.diff(n, prepend=n[0]) * np.exp(-t * 20)
    t = np.arange(round(1.5 * RATE), dtype=np.float32) / RATE
    n = noise(1.5)
    crash = np.diff(n, prepend=n[0]) * np.exp(-t * 3.7) * np.minimum(t / .004, 1)
    return kick, clap, hat, open_hat, crash


def render_calm_outro(music, air, events, roots, chords):
    """A separate quiet phrase, not just the decay of the climax's last hit."""
    harmony = (0, 0, 1, 2, 3, 3)
    melody = ((76, 72), (76, 69), (69, 72), (76, 79), (74, 71), (71, 67))
    for bar in range(FINALE_RELEASE_BAR, FINALE_RESOLVE_BAR):
        index = bar - FINALE_RELEASE_BAR
        chord = harmony[index]
        start = bar * 4 * BEAT
        # Wide sustained chords replace every percussive backing layer.
        for voice, midi in enumerate(chords[chord][:3]):
            mix_at(music, start, tone(midi, BEAT * 6, "pad"), .021, (voice - 1) * .65)
        mix_at(music, start, tone(roots[chord], BEAT * 5, "pad"), .027)

    ending = FINALE_RESOLVE_BAR * 4 * BEAT
    for beat, lane in events:
        bar = int(beat // 4)
        if bar < FINALE_RELEASE_BAR:
            continue
        if bar == FINALE_RESOLVE_BAR:
            midi = (69, 76)[lane]
        else:
            midi = melody[bar - FINALE_RELEASE_BAR][int(beat % 4) // 2]
        lead = tone(midi, BEAT * 2.5, "bell")
        pan = -.25 if lane == 0 else .25
        mix_at(music, beat * BEAT, lead, .13, pan)
        mix_at(air, beat * BEAT + BEAT * .75, lead, .029, -pan * 2)
        mix_at(air, beat * BEAT + BEAT * 1.5, lead, .012, pan * 2)

    for voice, midi in enumerate((45, 57, 60, 64, 69)):
        mix_at(air, ending, tone(midi, DURATION - ending, "pad"), .038, (voice - 2) * .3)


def render_audio(events):
    count = round(RATE * DURATION)
    drums = np.zeros((count, 2), dtype=np.float32)
    music = np.zeros_like(drums)
    air = np.zeros_like(drums)
    rng = np.random.default_rng(12806)
    kick, clap, hat, open_hat, crash = drum_bank(rng)
    roots = (45, 41, 48, 43)  # A / F / C / G
    chords = ((57, 60, 64, 67), (53, 57, 60, 64), (60, 64, 67, 71), (55, 59, 62, 67))
    for bar in range(FINALE_RELEASE_BAR):
        start = bar * 4 * BEAT
        section = section_at(bar)
        energy = section[2]
        chord = (bar // 2) % 4
        escalation = max(0, min(1, (bar - FINALE_EXTENSION_BAR + 1)
                                / (FINALE_RELEASE_BAR - FINALE_EXTENSION_BAR)))
        backing_gain = 1 + .2 * escalation
        pad_length = 4 * BEAT * .98
        for voice, midi in enumerate(chords[chord]):
            mix_at(music, start, tone(midi, pad_length, "pad"), .028 + .01 * energy, (voice - 1.5) * .4)
            if bar >= FINALE_SURGE_BAR:
                mix_at(music, start, tone(midi + 24, pad_length, "pad"),
                       .008 * escalation, (1.5 - voice) * .5)
        for step in range(4):
            time = start + step * BEAT
            breakdown = 32 <= bar < 36
            if not breakdown and not (bar in (15, 47) and step == 3):
                mix_at(drums, time, kick, (.78 if energy > .6 else .55) * backing_gain)
            if step % 2 and bar >= 4 and not breakdown:
                mix_at(drums, time, clap, (.22 + .08 * energy) * backing_gain)
            if not breakdown:
                mix_at(drums, time + BEAT / 2, open_hat if energy > .7 else hat,
                       (.042 + .017 * energy) * backing_gain, .25)
            if energy > .5:
                mix_at(drums, time, hat, .027 * backing_gain, -.3)
                mix_at(music, time + BEAT / 2, tone(roots[chord], BEAT * .44, "bass"), .18 * backing_gain)
                mix_at(music, time, tone(roots[chord], BEAT * .62, "bass"), .16 * backing_gain)
            elif not breakdown:
                mix_at(music, time, tone(roots[chord], BEAT * .65, "bass"), .12)
        if energy >= .75:
            for step in (0, 1.5, 2.5, 3.5):
                for voice, midi in enumerate(chords[chord][:3]):
                    mix_at(music, start + step * BEAT, tone(midi + 12, BEAT * .72, "chord", energy),
                           .04 * backing_gain, (voice - 1) * .65)
        if bar in (7, 15, 31, 39, 47, 55, 59, 63, 67, 71):
            fill = (2, 2.25, 2.5, 2.75, 3, 3.25, 3.5, 3.75) if bar >= FINALE_SURGE_BAR else (2.5, 3, 3.5, 3.75)
            for step in fill:
                mix_at(drums, start + step * BEAT, clap,
                       (.09 + (step - 2.5) * .035) * (1 + .55 * escalation), -.15 if step % 1 else .15)
        if bar in (0, 8, 16, 32, 40, 48, FINALE_EXTENSION_BAR, FINALE_SURGE_BAR, FINALE_PEAK_BAR):
            mix_at(air, start, crash, .075 if energy > .6 else .035, -.1)

    scale = (69, 72, 74, 76, 79, 81, 84, 86)
    motif = (0, 2, 3, 4, 3, 1, 2, 3, 0, 1, 3, 5, 4, 3, 2, 1)
    for beat, lane in events:
        bar = int(beat // 4)
        if bar >= FINALE_RELEASE_BAR:
            continue
        energy = section_at(bar)[2]
        index = motif[int(beat * 2) % len(motif)]
        midi = scale[min(index + lane, len(scale) - 1)]
        duration = BEAT * (.7 if energy < .5 else .52)
        lead = tone(midi, duration, "lead", energy)
        pan = -.18 if lane == 0 else .18
        mix_at(music, beat * BEAT, lead, .22 if energy > .5 else .17, pan)
        mix_at(air, beat * BEAT + BEAT * .75, lead, .036, -pan * 3)
        mix_at(air, beat * BEAT + BEAT * 1.5, lead, .014, pan * 3)
        if bar >= FINALE_SURGE_BAR:
            # Double the chart melody in a bright upper octave; every new attack still follows a note.
            upper = tone(midi + 12, BEAT * .6, "lead", 1.2)
            mix_at(music, beat * BEAT, upper, .085 if bar >= FINALE_PEAK_BAR else .05, -pan * 3)
            mix_at(air, beat * BEAT + BEAT * .75, upper, .018, pan * 3)

    for end_bar in (16, 48, FINALE_PEAK_BAR, FINALE_RELEASE_BAR):
        duration = 4 * BEAT * (4 if end_bar == FINALE_PEAK_BAR else 2)
        t = np.arange(round(duration * RATE), dtype=np.float32) / RATE
        progress = t / duration
        sweep = np.sin(2 * np.pi * (260 * t + 180 * t * t)) * .35
        noise = rng.uniform(-1, 1, len(t)).astype(np.float32)
        sound = (sweep + noise * .45) * progress ** 1.8 * np.minimum((duration - t) / .03, 1)
        gain = .14 if end_bar == FINALE_RELEASE_BAR else .11 if end_bar == FINALE_PEAK_BAR else .09
        mix_at(air, end_bar * 4 * BEAT - duration, sound, gain)

    # Cut all busy layers together on the release downbeat. A 12 ms ramp prevents a click;
    # the following 15 seconds contain a new quiet phrase rather than a washed-out loud tail.
    release_time = FINALE_RELEASE_BAR * 4 * BEAT
    cut = round(release_time * RATE)
    ramp = round(.012 * RATE)
    for buffer in (drums, music, air):
        buffer[cut - ramp:cut] *= np.linspace(1, 0, ramp, dtype=np.float32)[:, None]
        buffer[cut:] = 0
    render_calm_outro(music, air, events, roots, chords)

    # Musical sidechain breathing, followed by soft limiting and a click-free final fade.
    times = np.arange(count, dtype=np.float32) / RATE
    phase = np.remainder(times, BEAT) / BEAT
    duck = .5 + .5 * (1 - np.exp(-phase * 7))
    duck[cut:] = 1  # The quiet outro should sustain without four-on-the-floor pumping.
    music *= duck[:, None]
    drums += music
    drums += air
    del music, air
    drums = np.tanh(drums * 1.22)
    # Preserve the earlier mix's gain, and round off only the new climax's extra peaks.
    reference_end = round(FINALE_EXTENSION_BAR * 4 * BEAT * RATE)
    drums *= .86 / max(float(np.max(np.abs(drums[:reference_end]))), .001)
    extended = drums[reference_end:]
    magnitude = np.abs(extended)
    extended[:] = np.sign(extended) * np.where(magnitude > .86,
        .86 + .1 * np.tanh((magnitude - .86) / .1), magnitude)
    # Ease the whole final chord/delay tail to silence, with no sudden short fade at the file boundary.
    ending = FINALE_RESOLVE_BAR * 4 * BEAT
    tail = np.clip((times - ending) / (DURATION - ending), 0, 1)
    fade = np.minimum(times / .012, 1) * (1 - tail * tail * (3 - 2 * tail))
    drums *= fade[:, None]
    output = np.round(np.clip(drums, -1, 1) * 32767).astype("<i2")
    with wave.open(str(content_path("NeonOrbit.wav")), "wb") as stream:
        stream.setnchannels(2)
        stream.setsampwidth(2)
        stream.setframerate(RATE)
        stream.writeframes(output.tobytes())
    write_audio_meta(content_relative("NeonOrbit.wav"))
    print(f"Stereo audio: {DURATION}s, {BPM} BPM, peak {np.max(np.abs(drums)):.3f}", flush=True)


def write_show():
    return write_stage_show("NeonOrbit")


def main():
    ensure_content_directories()
    events = make_chart()
    assert len(events) == len(set(events))
    beats = sorted({beat for beat, _ in events})
    assert min(b - a for a, b in zip(beats, beats[1:])) >= .5
    assert max(beats) * BEAT + .05 < DURATION
    assert all(lane in (0, 1) for _, lane in events)
    render_audio(events)
    write_track(events, bpm=BPM, stage_show=write_show())
    chords = sum(count == 2 for count in Counter(beat for beat, _ in events).values())
    print(f"Finale: {len(events)} notes, {chords} chords, {len(SECTIONS)} visual sections. Last note {max(beats)*BEAT:.3f}s.")


if __name__ == "__main__":
    main()
