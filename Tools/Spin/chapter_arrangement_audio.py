"""Contrasting chamber, acoustic, jazz and chip arrangements; no borrowed samples."""

from functools import lru_cache
import wave
import numpy as np

from chapter_arrangements import CHORUSES, KEY_LANES, SCALES, pitch, score, section_energy
from chapter_four_audio import instrument as drive_instrument, percussion as drive_percussion
from generate_demo_content import RATE
from generate_neon_finale import mix_at


@lru_cache(maxsize=384)
def voice(midi, duration, kind, sustain=False):
    count = max(1, round(duration * RATE))
    t = np.arange(count, dtype=np.float32) / RATE
    frequency = 440 * 2 ** ((midi - 69) / 12)
    phase = 2 * np.pi * frequency * t
    rng = np.random.default_rng(midi * 7919 + sum(map(ord, kind)))
    if kind == "guitar":
        period = max(8, round(RATE / frequency))
        string = rng.uniform(-1, 1, period).astype(np.float32)
        string -= string.mean()
        string = (string + np.roll(string, 1)) * .5
        sound = np.zeros(count, dtype=np.float32)
        for start in range(0, count, period):
            size = min(period, count - start)
            sound[start:start + size] = string[:size]
            string = (string + np.roll(string, -1)) * (.4995 if sustain else .497)
        attack = .003
    elif kind == "piano":
        sound = np.zeros(count, dtype=np.float32)
        for harmonic in range(1, 10):
            partial = np.sin(phase * harmonic * (1 + .00008 * harmonic * harmonic))
            decay = .25 + harmonic * .1 if sustain else 1.1 + harmonic * .65
            sound += partial * np.exp(-t * decay) * np.exp(-harmonic * .16) / harmonic
        sound += rng.normal(0, .08, count) * np.exp(-t * 140)
        attack = .004
    elif kind == "rhodes":
        sound = (np.sin(phase) + .25 * np.sin(phase * 2.002) * np.exp(-t * 2)
                 + .13 * np.sin(phase * 4.01) * np.exp(-t * 8))
        sound *= np.exp(-t * (.35 if sustain else 2))
        attack = .007
    elif kind == "clav":
        sound = (np.sin(phase) + .6 * np.sin(phase * 2) * np.exp(-t * 11)
                 + .32 * np.sin(phase * 3) * np.exp(-t * 23)
                 + .16 * np.sin(phase * 5) * np.exp(-t * 40))
        sound *= np.exp(-t * (1.2 if sustain else 7))
        sound += rng.normal(0, .035, count) * np.exp(-t * 180)
        attack = .002
    elif kind == "marimba":
        sound = (np.sin(phase) * np.exp(-t * (1 if sustain else 3))
                 + .35 * np.sin(phase * 3.99) * np.exp(-t * 12)
                 + .12 * np.sin(phase * 9.97) * np.exp(-t * 24))
        attack = .003
    elif kind == "musicbox":
        sound = (np.sin(phase) + .22 * np.sin(phase * 2.01) * np.exp(-t * 5)
                 + .07 * np.sin(phase * 5.99) * np.exp(-t * 14))
        sound *= np.exp(-t * (.35 if sustain else 2.8))
        attack = .004
    elif kind == "flute":
        breath = np.convolve(rng.normal(0, .09, count), np.ones(5) / 5, mode="same")
        vibrato = .025 * np.sin(2 * np.pi * 5 * t) * np.minimum(t / .3, 1)
        sound = np.sin(phase + vibrato) + .10 * np.sin(phase * 2) + .025 * np.sin(phase * 3) + breath
        attack = .023
    elif kind == "strings":
        sound = sum((np.sin(phase * n) + .25 * np.sin(phase * n * 1.0018))
                    * np.exp(-n * .18) / n for n in range(1, 11))
        attack = .035
    elif kind == "chip":
        sound = np.where(np.remainder(frequency * t, 1) < .25, .75, -.25)
        sound = np.convolve(sound, np.array([1, 2, 3, 2, 1]) / 9, mode="same")
        attack = .003
    else:
        raise ValueError(kind)
    maximum = max(.001, float(np.abs(sound).max()))
    envelope = np.minimum(t / attack, 1) * np.minimum((duration - t) / .045, 1)
    if not sustain and kind in ("flute", "strings", "chip"):
        envelope *= np.exp(-t * 1.1)
    return (sound / maximum * np.maximum(envelope, 0) * .8).astype(np.float32)


@lru_cache(maxsize=32)
def percussion(kind):
    duration = .22 if kind in ("brush", "ride") else .12
    t = np.arange(round(duration * RATE), dtype=np.float32) / RATE
    rng = np.random.default_rng(sum(map(ord, kind)) * 211)
    noise = rng.normal(0, 1, len(t)).astype(np.float32)
    if kind == "brush":
        sound = np.convolve(noise, np.ones(15) / 15, mode="same") * np.exp(-t * 17)
    elif kind == "ride":
        sound = (np.sin(t * 2 * np.pi * 2300) + .35 * np.sin(t * 2 * np.pi * 3417)) * np.exp(-t * 20)
    elif kind == "wood":
        sound = (np.sin(t * 2 * np.pi * 760) + .3 * noise) * np.exp(-t * 80)
    elif kind == "shaker":
        sound = np.diff(noise, prepend=noise[0]) * np.exp(-t * 70)
    elif kind == "hand":
        sound = (np.sin(2 * np.pi * (120 * t + .6 * (1 - np.exp(-t * 40)))) + noise * .1) * np.exp(-t * 24)
    elif kind == "chipkick":
        sound = np.sin(2 * np.pi * (55 * t + 2.4 * (1 - np.exp(-t * 30)))) * np.exp(-t * 22)
    elif kind == "chipsnare":
        sound = np.sign(noise) * np.exp(-t * 35)
    else:
        sound = np.sin(2 * np.pi * 1800 * t) * np.exp(-t * 30)
    sound *= np.minimum(t / .002, 1)
    return sound.astype(np.float32)


def chord(buffer, start, notes, duration, kind, gain, roll=0):
    for index, midi in enumerate(notes):
        mix_at(buffer, start + index * roll, voice(midi, duration, kind, kind in ("strings", "flute")),
               gain, (index - (len(notes) - 1) / 2) * .45)


def arrange_bar(buffer, song, bar, beat):
    section = song.sections[bar // 4]
    calm = section in ("intro", "bridge", "break")
    energy = .65 if calm else 1.05 if section == "final" else .85
    start = bar * 4 * beat
    degree = song.chords[(bar // 2 + (1 if section == "answer" else 0)) % len(song.chords)]
    harmony = [pitch(song, degree + n) - 12 for n in (0, 2, 4)]
    bass = song.root - 24 + SCALES[song.mode][degree % 7]
    family = song.groove
    if family == "piano":
        chord(buffer, start, harmony, beat * 3.8, "piano", .055 * energy, .018)
        mix_at(buffer, start, voice(bass, beat * 3.5, "piano"), .12 * energy)
        if not calm:
            chord(buffer, start + 2.5 * beat, harmony[1:], beat, "piano", .035, .015)
    elif family in ("guitar", "bossa"):
        mix_at(buffer, start, voice(bass, beat * 1.8, "guitar"), .16 * energy)
        mix_at(buffer, start + 2 * beat, voice(bass + 7, beat * 1.6, "guitar"), .12 * energy)
        if family == "guitar":
            for index, step in enumerate((.5, 1.5, 2.5, 3.5)):
                mix_at(buffer, start + step * beat, voice(harmony[index % 3], beat, "guitar"), .10 * energy, (-1) ** index * .35)
        else:
            for step in (0, 1.5, 2.5):
                chord(buffer, start + step * beat, harmony, beat * .8, "guitar", .05 * energy, .012)
            for step in (1, 3.5):
                mix_at(buffer, start + step * beat, percussion("wood"), .027 * energy, .3)
            for step in (0, .5, 1, 1.5, 2, 2.5, 3, 3.5):
                mix_at(buffer, start + step * beat, percussion("shaker"), .008 * energy, -.4)
    elif family == "jazz":
        for index, step in enumerate((0, 1, 2, 3)):
            note = bass + (0, 4, 7, 2)[(index + bar) % 4]
            mix_at(buffer, start + step * beat, voice(note, beat * .85, "guitar"), .13 * energy, -.05)
        for step in (.5, 2.5):
            chord(buffer, start + step * beat, harmony, beat * 1.2, "rhodes", .055 * energy)
        for step in (1, 3):
            mix_at(buffer, start + step * beat, percussion("brush"), .04 * energy)
        for step in (0, 1.5, 2, 3.5):
            mix_at(buffer, start + step * beat, percussion("ride"), .014 * energy, .4)
    elif family == "musicbox":
        chord(buffer, start, harmony, beat * 4, "strings", .014 * energy)
        mix_at(buffer, start, voice(bass + 12, beat * 3, "musicbox"), .055 * energy, -.3)
        if bar % 2:
            mix_at(buffer, start + 3 * beat, voice(harmony[-1] + 12, beat, "musicbox"), .045, .4)
    elif family in ("strings", "orchestral"):
        chord(buffer, start, harmony, beat * 4.1, "strings", .038 * energy, .025)
        for step in (0, 2):
            mix_at(buffer, start + step * beat, voice(bass, beat * 1.7, "guitar"), .11 * energy, -.25)
        if family == "orchestral" and bar % 4 == 0:
            mix_at(buffer, start, voice(bass, beat * 2, "marimba"), .15 * energy)
        if family == "orchestral" and section in ("build", "final") and bar % 4 == 3:
            mix_at(buffer, start + 3 * beat, percussion("ride"), .022, .35)
    elif family == "woodwind":
        chord(buffer, start, harmony, beat * 2.5, "piano", .045 * energy, .025)
        mix_at(buffer, start + 2 * beat, voice(bass, beat * 1.6, "guitar"), .13 * energy)
        if not calm:
            chord(buffer, start + 3 * beat, harmony[1:], beat * .7, "piano", .03)
    elif family == "chip":
        for step in (0, 2):
            mix_at(buffer, start + step * beat, voice(bass + 12, beat * .75, "chip"), .11 * energy)
            mix_at(buffer, start + step * beat, percussion("chipkick"), .10 * energy)
        if not calm:
            for step in (1, 3):
                mix_at(buffer, start + step * beat, percussion("chipsnare"), .032 * energy)
            for index, step in enumerate((.5, 1.5, 3.5)):
                mix_at(buffer, start + step * beat, voice(harmony[index], beat * .35, "chip"), .045 * energy, .3)
    elif family == "marimba":
        for index, step in enumerate((0, 1.5, 2, 3.5)):
            note = bass + 12 if index % 2 == 0 else harmony[index % 3]
            mix_at(buffer, start + step * beat, voice(note, beat * 1.3, "marimba"), .12 * energy, (-1) ** index * .3)
        for step in (0, 2.5):
            mix_at(buffer, start + step * beat, percussion("hand"), .065 * energy)
        if not calm:
            for step in (1, 3):
                mix_at(buffer, start + step * beat, percussion("wood"), .022, .4)
    else:
        raise ValueError(family)


DRIVE_GROOVES = {
    "drive_pop": ((0, 1, 2, 3), (0, .5, 1.5, 2, 2.5, 3.5), (.5, 1.5, 2.5, 3.5)),
    "drive_funk": ((0, 1.5, 2.5), (0, .75, 1.5, 2.5, 3.5), (.5, 1.5, 2.75)),
    "drive_disco": ((0, 1, 2, 3), (0, .5, 1.5, 2, 2.5, 3.5), (.5, 1.5, 2.5, 3.5)),
    "drive_breaks": ((0, 1.5, 2.75), (0, .75, 2, 3.25), (0, 1.5, 3)),
    "drive_rock": ((0, 1.5, 2, 3.5), (0, 1, 2, 3), (0, 1, 2.5, 3.5)),
    "drive_trance": ((0, 1, 2, 3), (.5, 1.5, 2.5, 3.5), (0, 2)),
    "drive_chip": ((0, 1, 2, 3), (0, .5, 1.5, 2, 3, 3.5), (1, 2.5, 3.5)),
    "drive_anthem": ((0, 1, 2, 3), (0, .5, 1.5, 2, 3, 3.5), (0, 1.5, 2.5, 3)),
}


def render_drive(song, path, notes=None):
    """Use the 1-5-5 instrument bank and tension/release structure with this song's own hook."""
    beat = 60 / song.bpm
    count = round(song.duration * RATE)
    drums = np.zeros((count, 2), dtype=np.float32)
    backing = np.zeros_like(drums)
    lead = np.zeros_like(drums)
    bank = drive_percussion(np.random.default_rng(song.seed * 7919))
    kicks, bass_steps, stabs = DRIVE_GROOVES[song.groove]
    dance = song.chapter == 2 and song.level >= 4
    disco_funk = dance and song.groove in ("drive_disco", "drive_funk")
    if disco_funk:
        kicks = (0, 1, 2, 3)
        bass_steps = ((0, .5, 1.25, 1.5, 2, 2.5, 3.25, 3.5) if song.groove == "drive_funk"
                      else (0, .5, 1, 1.5, 2, 2.5, 3, 3.5))
    for bar in range(song.end_beat // 4):
        section = song.sections[bar // 4]
        energy = section_energy(song, section)
        calm = section in ("intro", "bridge", "break", "outro")
        chorus = section in CHORUSES
        start = bar * 4 * beat
        degree = song.chords[(bar // 2 + (1 if section == "answer" else 0)) % len(song.chords)]
        harmony = [pitch(song, degree + n) for n in ((0, 2, 4) if dance else (0, 2, 4, 6))]
        bass = song.root - 24 + SCALES[song.mode][degree % 7]
        for index, midi in enumerate(harmony):
            mix_at(backing, start, drive_instrument(midi, beat * 4.05, "pad"),
                   (.012 if dance else .018) + energy * .009, (index / (len(harmony) - 1) * 2 - 1) * .65)
        if calm:
            mix_at(backing, start, drive_instrument(bass, beat * 3.9, "pad"), .06)
            for index, midi in enumerate(harmony[:3]):
                mix_at(backing, start, voice(midi, beat * 2.5, song.voice), .025, (index - 1) * .5)
            if section == "intro":
                for step in (0, 2):
                    mix_at(drums, start + step * beat, bank["kick"], .16)
            elif section in ("bridge", "break") and bar % 2:
                mix_at(drums, start + 2 * beat, bank["snare"], .075)
            continue
        for step in kicks:
            mix_at(drums, start + step * beat, bank["kick"], .48 + energy * .18)
        for step in (1, 3):
            mix_at(drums, start + step * beat, bank["snare"], .25 + energy * .12)
            mix_at(drums, start + step * beat, bank["clap"], .07 + energy * .05, .16)
        for step in range(8):
            sound = bank["open_hat"] if (chorus or disco_funk) and step % 2 else bank["hat"]
            mix_at(drums, start + step * .5 * beat, sound, .025 + energy * .022, -.4 if step % 2 else .4)
        if disco_funk:
            for step in (.75, 1.75, 2.75, 3.75):
                mix_at(drums, start + step * beat, bank["hat"], .012 + energy * .008, .35)
            for step in (.5, 1.5, 2.5, 3.5):
                for index, midi in enumerate(harmony):
                    mix_at(backing, start + (step + index * .012) * beat,
                           voice(midi + 12, beat * .22, "guitar"), .055 + energy * .018, -.45)
                    mix_at(backing, start + step * beat, voice(midi, beat * .27, "clav"),
                           .035 + energy * .018, .4)
        for index, step in enumerate(bass_steps):
            octave = 12 if index % 2 and song.groove in ("drive_funk", "drive_disco", "drive_chip") else 0
            gain = (.27 if disco_funk else .24) if step in (0, 1.5, 3) else .17
            length = .32 if disco_funk else .45
            sound = drive_instrument(bass + octave, beat * length, "bass")
            if disco_funk:
                sound = sound * .85 + voice(bass + octave + 12, beat * length, "clav") * .22
            mix_at(backing, start + step * beat, sound, gain * (.7 + energy * .3))
        for step in stabs:
            for index, midi in enumerate(harmony):
                mix_at(backing, start + step * beat, drive_instrument(midi, beat * .62, "chord"),
                       .025 + energy * .025, (index / (len(harmony) - 1) * 2 - 1) * .55)
                if song.groove in ("drive_funk", "drive_disco", "drive_rock", "drive_chip"):
                    mix_at(backing, start + step * beat, voice(midi, beat * .55, song.voice), .024, (index - 1.5) * .3)
        if chorus and not disco_funk and (dance or song.groove in ("drive_trance", "drive_anthem")):
            for step in range(8):
                midi = harmony[(step + bar) % len(harmony)] + 12
                mix_at(backing, start + step * .5 * beat, drive_instrument(midi, beat * .23, "bell"),
                       .023 + energy * .008, -.65 if step % 2 else .65)
        if bar % 4 == 0:
            mix_at(drums, start, bank["crash"], .035 + energy * .045, -.15)
        if bar % 4 == 3:
            fill = (2.5, 3, 3.5, 3.75) if section == "build" else (3.25, 3.75)
            for index, step in enumerate(fill):
                mix_at(drums, start + step * beat, bank["tom"], .07 + energy * .06 + index * .012, -.3 if index % 2 else .3)
    for part, section in enumerate(song.sections):
        if section != "build":
            continue
        duration = 8 * beat
        t = np.arange(round(duration * RATE), dtype=np.float32) / RATE
        rng = np.random.default_rng(song.seed + part)
        sweep = np.sin(2 * np.pi * (110 * t + 95 * t * t))
        noise = rng.uniform(-1, 1, len(t)).astype(np.float32)
        riser = (.18 * noise + .15 * sweep) * (t / duration) ** 2 * np.clip((duration - t) / .02, 0, 1)
        mix_at(backing, (part * 16 + 8) * beat, riser, .11 + song.level * .015)
    notes = score(song) if notes is None else notes
    for index, note in enumerate(notes):
        section = song.sections[int(note.beat // 16)]
        calm = section in ("intro", "bridge", "break", "outro")
        chorus = section in CHORUSES
        later = next((n.beat for n in notes[index + 1:] if n.beat > note.beat), note.beat + 2)
        duration = note.duration * beat if note.duration else min(beat * (1.7 if calm else .65), (later - note.beat) * beat * .85)
        midi = note.midi + (12 if chorus and not dance else 0)
        if note.duration:
            sound = voice(midi, duration, song.voice if dance else "strings", True).copy() * .65
            attack = drive_instrument(midi, min(duration, beat * .65), "lead")
            sound[:len(attack)] += attack * .4
        elif calm:
            sound = voice(midi, duration, song.voice)
        elif note.key in "EI" and not dance:
            sound = drive_instrument(midi, duration, "bell")
        else:
            blend = .2 if disco_funk else .45 if song.groove in ("drive_funk", "drive_chip", "drive_rock") else .65
            sound = drive_instrument(midi, duration, "lead") * blend + voice(midi, duration, song.voice) * (1 - blend)
        pan = -.22 if KEY_LANES[note.key] == 0 else .22
        mix_at(lead, note.beat * beat, sound, .24 if calm else .34, pan)
        if chorus:
            mix_at(lead, note.beat * beat + .75 * beat, sound, .034, -pan * 2)
        if section in ("peak", "final") and not note.duration:
            mix_at(lead, note.beat * beat, drive_instrument(midi + 12, duration, "bell"), .025, -pan)
    times = np.arange(count, dtype=np.float32) / RATE
    duck = .7 + .3 * (1 - np.exp(-np.remainder(times, beat) / beat * 10))
    for part, section in enumerate(song.sections):
        if section in ("intro", "bridge", "break", "outro"):
            duck[round(part * 16 * beat * RATE):round((part + 1) * 16 * beat * RATE)] = 1
    backing *= duck[:, None]
    ending = song.end_beat * beat
    for index, degree in enumerate((0, 2, 4, 6)):
        mix_at(backing, ending, drive_instrument(pitch(song, degree), beat * 4, "pad"), .045, (index - 1.5) * .4)
    drums += backing
    drums += lead
    np.tanh(drums * 1.12, out=drums)
    drums *= .9 / max(.001, float(np.abs(drums).max()))
    tail = np.clip((times - ending) / (song.duration - ending), 0, 1)
    drums *= (np.minimum(times / .003, 1) * (1 - tail * tail * (3 - 2 * tail)))[:, None]
    if not np.isfinite(drums).all():
        raise ValueError(song.stem)
    with wave.open(str(path), "wb") as stream:
        stream.setnchannels(2)
        stream.setsampwidth(2)
        stream.setframerate(RATE)
        stream.writeframes(np.round(drums * 32767).astype("<i2").tobytes())
    drive_instrument.cache_clear()


def render_audio(song, path, notes=None):
    if song.groove in DRIVE_GROOVES:
        return render_drive(song, path, notes)
    beat = 60 / song.bpm
    count = round(song.duration * RATE)
    buffer = np.zeros((count, 2), dtype=np.float32)
    lead = np.zeros_like(buffer)
    for bar in range(song.end_beat // 4):
        arrange_bar(buffer, song, bar, beat)
    notes = score(song) if notes is None else notes
    for index, note in enumerate(notes):
        later = next((other.beat for other in notes[index + 1:] if other.beat > note.beat), note.beat + 2)
        duration = note.duration * beat if note.duration else min(beat * 1.35, max(.15, (later - note.beat) * beat * .88))
        kind = song.voice if note.key != "I" else "marimba" if song.voice in ("strings", "flute", "guitar") else "musicbox"
        sound = voice(note.midi, duration, kind, bool(note.duration))
        mix_at(lead, note.beat * beat, sound, .34 if note.key == "I" else .38, -.25 if KEY_LANES[note.key] == 0 else .25)
    buffer += lead
    if song.groove != "chip":
        delay = round((.09 if song.groove in ("guitar", "bossa") else .21) * RATE)
        buffer[delay:] += lead[:-delay, ::-1] * .055
    tail_start = song.end_beat * beat
    ending_kind = "strings" if song.groove in ("strings", "orchestral") else song.voice
    chord(buffer, tail_start, [pitch(song, n) - 12 for n in (0, 2, 4)], beat * 4, ending_kind, .065, .02)
    maximum = max(.001, float(np.abs(buffer).max()))
    buffer *= .86 / maximum
    times = np.arange(count, dtype=np.float32) / RATE
    tail = np.clip((times - tail_start) / (song.duration - tail_start), 0, 1)
    buffer *= (np.minimum(times / .004, 1) * (1 - tail * tail * (3 - 2 * tail)))[:, None]
    if not np.isfinite(buffer).all():
        raise ValueError(song.stem)
    with wave.open(str(path), "wb") as stream:
        stream.setnchannels(2)
        stream.setsampwidth(2)
        stream.setframerate(RATE)
        stream.writeframes(np.round(buffer * 32767).astype("<i2").tobytes())
