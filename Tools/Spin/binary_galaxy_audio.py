"""Original Chapter 3 hooks and grooves on the existing chart grid."""

from dataclasses import dataclass
from functools import lru_cache
import wave

import numpy as np

from chapter_arrangement_audio import percussion, voice
from chapter_four_audio import instrument, percussion as drum_kit
from fixed_orbit_content import CHORD
from generate_demo_content import RATE
from generate_neon_finale import mix_at


@dataclass(frozen=True)
class Groove:
    kick: tuple
    backbeat: tuple
    hats: tuple
    bass: tuple
    stabs: tuple
    gate: float
    kit: str


GROOVES = {
    "tropical": Groove((0, 1.5, 2.75), (1, 3), (.5, 1.5, 2.25, 3.5),
                      ((0, 0), (1.5, 4), (2.5, 7), (3.5, 4)), (.5, 1.75, 2.5, 3.5), .28, "hand"),
    "boogie": Groove((0, .75, 2, 3.5), (1, 3), (0, .5, 1.5, 2, 2.5, 3.5),
                    ((0, 0), (.75, 7), (1.5, 4), (2, 0), (2.5, 6), (3.5, 2)), (.25, 1, 2.75, 3.5), .22, "funk"),
    "swing": Groove((0, 2, 2.67), (1, 3), (0, .67, 1.67, 2, 2.67, 3.67),
                   ((0, 0), (1, 2), (2, 4), (3, 5), (3.67, 6)), (.67, 1.67, 2.67, 3.67), .24, "ride"),
    "house": Groove((0, 1, 2, 3), (1, 3), (.5, 1.5, 2.5, 3.5),
                   ((.5, 0), (1.5, 4), (2.5, 0), (3.5, 7)), (0, .75, 1.5, 2.75, 3.5), .32, "club"),
    "garage": Groove((0, 1.75, 2.5), (1, 3), (.25, .625, 1.5, 2.25, 2.625, 3.5, 3.875),
                    ((0, 0), (.75, 4), (1.75, 0), (2.5, 7), (3.25, 3)), (.375, 1.5, 2.625, 3.5), .19, "club"),
    "rock": Groove((0, 1.5, 2, 2.5), (1, 3), (0, .5, 1, 1.5, 2, 2.5, 3, 3.5),
                  ((0, 0), (.5, 0), (1, 4), (1.5, 0), (2, 5), (3, 4), (3.5, 2)), (0, 1.5, 2, 3.25), .43, "band"),
    "ska": Groove((0, 2, 2.5), (1, 3), (.5, 1.5, 2.5, 3.5),
                 ((0, 0), (1, 2), (1.5, 4), (2, 7), (3, 4), (3.5, 6)), (.5, 1.5, 2.5, 3.5), .16, "band"),
    "arcade": Groove((0, 1.5, 2, 3.75), (1, 2.75), (0, .75, 1.25, 2, 2.75, 3.5),
                    ((0, 0), (.5, 7), (1.5, 4), (2, 0), (2.5, 7), (3.25, 5), (3.75, 4)), (.25, 1.25, 2.25, 3.25), .18, "chip"),
    "afro": Groove((0, 1.75, 2.75), (.75, 2.5, 3.5), (0, .75, 1.5, 2, 2.75, 3.5),
                  ((0, 0), (1.5, 4), (2.75, 7), (3.5, 1)), (.5, 1.25, 2, 3.25), .38, "hand"),
    "breaks": Groove((0, .75, 2.5, 3.5), (1, 2.25, 3), (0, .5, .75, 1.5, 2, 2.75, 3.5, 3.75),
                    ((0, 0), (.75, 0), (1.625, 7), (2.5, 3), (3.5, 4)), (0, 1.25, 2.5, 3.75), .25, "funk"),
    "march": Groove((0, 2, 3.5), (.75, 1, 2.75, 3, 3.5, 3.75), (0, 1.5, 2, 3.5),
                   ((0, 0), (1.5, 4), (2, 0), (3, 7)), (0, 1.25, 2, 3.5), .58, "band"),
    "samba": Groove((0, 1.75, 2, 3.75), (.5, 1.25, 2.5, 3.25), (0, .25, .75, 1.5, 2, 2.75, 3.25, 3.5),
                   ((0, 0), (.75, 4), (1.5, 7), (2, 0), (3.25, 3)), (.25, 1, 1.75, 2.5, 3.5), .22, "hand"),
    "trance": Groove((0, 1, 2, 3), (1, 3), (.5, 1.5, 2.25, 2.5, 3.5, 3.75),
                    ((.25, 0), (.5, 7), (.75, 0), (1.25, 0), (1.5, 4), (1.75, 7), (2.25, 0), (2.5, 7),
                     (2.75, 0), (3.25, 4), (3.5, 0), (3.75, 7)), (0, 1.5, 2, 3.5), .39, "club"),
    "future": Groove((0, 1.25, 2.75), (2,), (.5, 1, 1.25, 1.5, 2.5, 3, 3.33, 3.67),
                    ((0, 0), (1.25, 7), (2.75, 0), (3.5, 5)), (0, .75, 1.25, 2.5, 3.25), .48, "club"),
    "rush": Groove((0, .625, 1.75, 2.5, 3.25), (.5, 1.5, 2.25, 3.5), (0, .25, .75, 1.25, 2, 2.75, 3, 3.75),
                  ((0, 0), (.75, 7), (1.5, 3), (2.5, 0), (3.25, 6), (3.75, 4)), (.25, 1.125, 2, 3), .2, "chip"),
    "electrofunk": Groove((0, .75, 1.5, 2.5, 3.25), (1, 2.75, 3.5), (.25, 1, 1.75, 2.25, 3, 3.75),
                          ((0, 0), (.5, 0), (.75, 2), (1.5, 7), (2.5, 4), (3, 6), (3.5, 7)), (.75, 1.5, 2.25, 3.25), .15, "funk"),
    "surf": Groove((0, .5, 2, 2.75), (1, 3, 3.75), (.5, 1.5, 2.5, 3.5),
                  ((0, 0), (1, 4), (2, 0), (2.5, 4), (3, 5), (3.5, 6)), (0, .5, 1, 1.5, 2, 2.5, 3, 3.5), .42, "band"),
    "shuffle": Groove((0, .67, 2, 3.67), (1, 2.67, 3), (.33, .67, 1.67, 2.33, 2.67, 3.33, 3.67),
                     ((0, 0), (.67, 2), (1.67, 4), (2, 5), (2.67, 4), (3.67, 2)), (0, 1.67, 2, 3.67), .27, "ride"),
    "fusion": Groove((0, 1.5, 3, 3.75), (.75, 2.25, 3.5), (.5, 1.5, 2.25, 3, 3.5),
                    ((0, 0), (.75, 4), (1.5, 7), (2.25, 6), (3, 4), (3.5, 2)), (0, .75, 1.5, 2.25, 3.25), .33, "ride"),
    "anthem": Groove((0, .75, 2, 2.75, 3.5), (1, 3), (0, .5, 1.5, 2, 2.5, 3, 3.5),
                    ((0, 0), (.75, 7), (1.5, 0), (2, 4), (2.75, 7), (3.5, 5)), (0, .75, 2, 2.75, 3.5), .65, "band"),
}


@dataclass(frozen=True)
class Arrangement:
    tonic: int
    groove: str
    lead: str
    keys: str
    bass: str
    harmony: tuple
    hook: tuple


# Hook entries are (sixteenth-note position, scale degree) in each of two answering bars.
# Harmony entries are (root in semitones from the tonic, quality).
ARRANGEMENTS = {
    "PrismEcho": Arrangement(62, "tropical", "marimba", "guitar", "rhodes", ((0, "M7"), (5, "M7"), (9, "m7"), (7, "7")),
        (((0, 0), (3, 2), (6, 4), (8, 7), (11, 5), (14, 4)), ((0, 2), (2, 1), (5, 0), (9, 4), (12, 2), (15, 1)))),
    "SplitLumen": Arrangement(60, "boogie", "brass", "clav", "funkbass", ((0, "7"), (3, "M7"), (5, "7"), (7, "m7")),
        (((0, 4), (2, 4), (5, 2), (7, 3), (10, 1), (12, 0), (14, -2)), ((1, 0), (4, 2), (6, 4), (9, 3), (11, 1), (12, 0)))),
    "PhasePair": Arrangement(65, "swing", "brass", "piano", "guitar", ((0, "m7"), (5, "m7"), (8, "M7"), (7, "7")),
        (((0, 0), (3, 2), (4, 3), (7, 4), (8, 6), (11, 4), (13, 3)), ((0, 2), (3, 4), (4, 2), (8, 1), (11, 0), (12, -2), (15, -1)))),
    "GlassBloom": Arrangement(63, "house", "glass", "saw", "funkbass", ((0, "M7"), (4, "m7"), (9, "m7"), (5, "M7")),
        (((0, 7), (4, 6), (6, 4), (10, 2), (14, 4)), ((0, 5), (2, 4), (4, 2), (7, 4), (10, 7), (12, 9), (15, 7)))),
    "DuetWake": Arrangement(60, "garage", "organ", "rhodes", "funkbass", ((0, "m7"), (3, "M7"), (10, "7"), (5, "m7")),
        (((0, 2), (5, 4), (7, 2), (9, 0), (11, -2), (14, 0)), ((0, 4), (3, 3), (6, 1), (8, 2), (13, 4), (15, 2)))),
    "AmberLock": Arrangement(64, "rock", "electric", "electric", "funkbass", ((0, "5"), (3, "5"), (5, "5"), (10, "5")),
        (((0, 0), (2, 0), (4, 2), (6, 3), (8, 4), (12, 2), (14, 0)), ((0, -2), (3, 0), (4, 3), (8, 4), (10, 3), (12, 2), (15, 1)))),
    "SolarTwins": Arrangement(67, "ska", "organ", "guitar", "rhodes", ((0, "M"), (7, "7"), (9, "m7"), (5, "M")),
        (((0, 4), (2, 5), (4, 7), (8, 4), (10, 2), (14, 0)), ((0, 2), (2, 4), (6, 3), (8, 2), (12, 1), (13, 2), (15, 4)))),
    "TwinHorizon": Arrangement(66, "arcade", "chip", "glass", "chip", ((0, "m"), (8, "M"), (3, "M"), (10, "7")),
        (((0, 0), (1, 2), (2, 4), (4, 7), (6, 4), (8, 5), (10, 7), (12, 9), (14, 7)), ((0, 11), (4, 9), (5, 7), (7, 6), (9, 4), (12, 2), (14, 0)))),
    "RelayLines": Arrangement(59, "electrofunk", "funkbass", "organ", "funkbass", ((0, "m7"), (5, "7"), (3, "M7"), (7, "7")),
        (((0, 0), (3, 0), (5, 3), (6, 2), (8, 4), (11, 6), (13, 5), (15, 4)), ((0, 2), (4, 7), (6, 4), (7, 2), (10, 0), (11, -2), (14, 0)))),
    "OppositeEnds": Arrangement(62, "surf", "guitar", "organ", "guitar", ((0, "m"), (5, "m"), (7, "7"), (0, "m")),
        (((0, 7), (2, 4), (4, 2), (6, 0), (8, -1), (10, 0), (13, 2), (14, 4)), ((0, 3), (2, 5), (5, 4), (7, 2), (8, 0), (12, -2), (15, 0)))),
    "TwinRelay": Arrangement(69, "afro", "guitar", "rhodes", "funkbass", ((0, "M7"), (2, "m7"), (5, "M7"), (7, "7")),
        (((0, 2), (2, 4), (5, 2), (8, 5), (10, 4), (13, 0)), ((1, 4), (3, 6), (6, 7), (9, 4), (10, 2), (13, 1), (15, 0)))),
    "Crossfire": Arrangement(61, "breaks", "electric", "glass", "funkbass", ((0, "m7"), (1, "M"), (8, "M7"), (7, "7")),
        (((0, 0), (2, 0), (3, 4), (4, 3), (7, 2), (10, -1), (13, 4), (15, 2)), ((0, 7), (3, 6), (5, 7), (8, 4), (9, 3), (11, 2), (14, 0)))),
    "AnchoredEcho": Arrangement(65, "march", "brass", "strings", "rhodes", ((0, "M"), (5, "M"), (2, "m7"), (7, "sus")),
        (((0, 0), (4, 4), (6, 7), (8, 9), (12, 7), (14, 4)), ((0, 7), (6, 5), (8, 2), (10, 4), (12, 1), (14, -1)))),
    "SustainDoubles": Arrangement(64, "samba", "flute", "guitar", "guitar", ((0, "M7"), (9, "m7"), (2, "m7"), (7, "7")),
        (((0, 7), (3, 6), (5, 5), (6, 4), (9, 2), (11, 4), (13, 5), (15, 4)), ((0, 0), (3, 2), (5, 4), (8, 6), (10, 5), (14, 2)))),
    "CounterWeight": Arrangement(57, "shuffle", "clav", "organ", "funkbass", ((0, "7"), (6, "7"), (5, "7"), (0, "7")),
        (((0, -2), (3, 0), (5, 0), (7, 3), (8, 2), (11, 6), (12, 4)), ((0, 4), (1, 6), (4, 7), (7, 5), (8, 2), (11, 1), (13, -1)))),
    "LatticeDrive": Arrangement(64, "trance", "saw", "glass", "funkbass", ((0, "m"), (10, "M"), (8, "M7"), (5, "m7")),
        (((0, 0), (3, 4), (6, 7), (8, 6), (11, 4), (14, 2)), ((0, 4), (3, 5), (6, 7), (8, 9), (11, 7), (14, 5)))),
    "TripleCurrent": Arrangement(68, "future", "saw", "organ", "funkbass", ((0, "M7"), (7, "sus"), (9, "m7"), (2, "m7")),
        (((0, 7), (5, 9), (7, 8), (9, 7), (12, 4), (15, 2)), ((0, 5), (2, 5), (5, 7), (8, 4), (10, 2), (13, 3), (15, 1)))),
    "FusionPulse": Arrangement(61, "fusion", "rhodes", "clav", "guitar", ((0, "m7"), (5, "7"), (9, "m7"), (8, "7")),
        (((0, 2), (1, 3), (3, 4), (6, 6), (8, 5), (9, 3), (12, 2), (15, 0)), ((0, 0), (4, 2), (5, 4), (7, 6), (10, 5), (12, 7), (13, 6), (15, 4)))),
    "TwinEngine": Arrangement(62, "rush", "chip", "electric", "funkbass", ((0, "m"), (3, "M"), (1, "M"), (7, "7")),
        (((0, 0), (2, 7), (3, 0), (5, 6), (6, 2), (8, 0), (10, 4), (11, 7), (13, 9), (14, 6)), ((0, 7), (1, 6), (3, 4), (5, 2), (6, 4), (8, 6), (10, 7), (12, 11), (14, 9), (15, 7)))),
    "BinaryBloom": Arrangement(65, "anthem", "piano", "electric", "organ", ((0, "M"), (2, "m7"), (5, "M7"), (7, "7")),
        (((0, 0), (2, 4), (4, 7), (7, 9), (8, 11), (12, 9), (14, 7)), ((0, 4), (3, 7), (4, 9), (7, 7), (9, 4), (10, 3), (12, 2), (15, 1)))),
}

VOICINGS = {"M": (0, 4, 7), "M7": (0, 4, 7, 11), "m": (0, 3, 7), "m7": (0, 3, 7, 10),
            "7": (0, 4, 7, 10), "5": (0, 7, 12), "sus": (0, 5, 7, 10)}
MAJOR = (0, 2, 4, 5, 7, 9, 11)
MINOR = (0, 2, 3, 5, 7, 8, 10)
MIXOLYDIAN = (0, 2, 4, 5, 7, 9, 10)
KIT = {"hand": ("kick", "hand", "shaker"), "funk": ("kick", "snare", "hat"),
       "ride": ("kick", "snare", "ride"), "club": ("kick", "clap", "open_hat"),
       "band": ("kick", "snare", "ride"), "chip": ("chipkick", "chipsnare", "hat")}


def pitch(root, quality, degree):
    scale = MINOR if quality in ("m", "m7", "5") else MIXOLYDIAN if quality in ("7", "sus") else MAJOR
    octave, step = divmod(degree, len(scale))
    return root + octave * 12 + scale[step]


@lru_cache(maxsize=128)
def tone(midi, seconds, patch, hold=False):
    if patch == "glass":
        return instrument(midi, seconds, "lead")
    if patch not in ("saw", "brass", "funkbass", "organ", "electric"):
        return voice(midi, seconds, patch, hold)
    t = np.arange(max(1, round(seconds * RATE)), dtype=np.float32) / RATE
    angle = (2 * np.pi * 440 * 2 ** ((midi - 69) / 12)) * t
    if patch == "saw":
        partials = sum((np.sin(angle * n) + .55 * np.sin(angle * n * 1.004)
                        + .45 * np.sin(angle * n * .996)) * np.exp(-t * n * .36) / n for n in range(1, 9))
    elif patch == "brass":
        opening = 1 - np.exp(-t * 42)
        partials = np.sin(angle + .055 * np.sin(t * 31)) + opening * (
            .58 * np.sin(2 * angle) + .34 * np.sin(3 * angle) + .19 * np.sin(5 * angle))
    elif patch == "funkbass":
        partials = np.sin(angle) + .65 * np.exp(-t * 7) * np.sin(angle * 2 + np.sin(angle * 3) * 1.6)
    elif patch == "organ":
        partials = (np.sin(angle) + .42 * np.sin(angle * 2) + .26 * np.sin(angle * 3)
                    + .12 * np.sin(angle * 4)) * (.86 + .14 * np.sin(t * 37))
    else:
        string = sum(np.sin(angle * n * (1 + .0001 * n * n)) * np.exp(-t * n * .8) / n
                     for n in range(1, 12))
        partials = np.tanh(string * 2.5) * (1 + .14 * np.sin(t * 42))
    attack = .022 if patch == "brass" else .004
    envelope = np.minimum(t / attack, 1) * np.clip((seconds - t) / .032, 0, 1) * np.exp(-t * (.2 if hold else 1.0))
    return (partials * envelope * (.8 / max(.01, float(np.abs(partials).max())))).astype(np.float32)


def play(mix, start, midi, duration, patch, gain, pan=0, hold=False):
    mix_at(mix, start, tone(midi, round(duration, 5), patch, hold), gain, pan)


def render(stem, bpm, bars, notes, path):
    song = ARRANGEMENTS[stem]
    groove = GROOVES[song.groove]
    beat = 60 / bpm
    rng = np.random.default_rng(sum((index + 1) * ord(letter) for index, letter in enumerate(stem)))
    kit = drum_kit(rng)
    kit.update({name: percussion(name) for name in ("hand", "shaker", "ride", "chipkick", "chipsnare", "wood")})
    kick, snare, hat = KIT[groove.kit]
    mix = np.zeros((round((bars * 4 + 3) * beat * RATE), 2), dtype=np.float32)

    for bar in range(bars):
        start = bar * 4 * beat
        offset, quality = song.harmony[bar % 4]
        root = song.tonic + offset
        bridge = 8 <= bar < 10
        finale = bar >= bars - 4
        energy = .72 if bridge else 1.08 if finale else .92 if bar < 4 else 1.
        for step in groove.kick[:2] if bridge else groove.kick:
            mix_at(mix, start + step * beat, kit[kick], (.54 if step == 0 else .42) * energy)
        for index, step in enumerate(groove.backbeat):
            mix_at(mix, start + step * beat, kit[snare], (.18 if index % 2 == 0 else .23) * energy, .12)
        for index, step in enumerate(groove.hats[::2] if bridge else groove.hats):
            mix_at(mix, start + step * beat, kit[hat], (.043 if index % 2 == 0 else .029) * energy, (-1) ** index * .54)
        if groove.kit in ("hand", "ride"):
            mix_at(mix, start + (1.75 if bar % 2 else 2.75) * beat, kit["wood"], .075, -.26)
        if bar in (4, bars - 4):
            mix_at(mix, start, kit["crash"], .18)
        if bar in (3, bars - 5):
            for tick in (3, 3.25, 3.5, 3.75):
                mix_at(mix, start + tick * beat, kit["tom"], .12 + (tick - 3) * .07, (tick - 3.375) * 1.4)

        for index, (step, degree) in enumerate(groove.bass):
            until = groove.bass[index + 1][0] if index + 1 < len(groove.bass) else 4
            # Keep all roots in the same bass octave across different keys and progressions.
            bass_root = 36 + (root - 36) % 12
            play(mix, start + step * beat, pitch(bass_root, quality, degree),
                 min(until - step, .9) * beat * .88, song.bass, .33 * energy)

        offsets = VOICINGS[quality]
        chord_root = 51 + (root - 51) % 12
        stabs = groove.stabs if not bridge else groove.stabs[::2]
        for step in stabs:
            for index, degree in enumerate(offsets):
                pan = (index - (len(offsets) - 1) / 2) * .37
                play(mix, start + step * beat, chord_root + degree, min(groove.gate, 4 - step) * beat,
                     song.keys, .092 * energy, pan)

        phrase = song.hook[bar % 2]
        if bridge:
            phrase = phrase[::2]
        for index, (tick, degree) in enumerate(phrase):
            next_tick = phrase[index + 1][0] if index + 1 < len(phrase) else 16
            gate = .88 if song.lead in ("flute", "brass", "saw", "electric") else .69
            length = (next_tick - tick) * .25 * beat * gate
            midi = pitch(root, quality, degree) - (12 if bridge else 0)
            play(mix, start + tick * .25 * beat, midi, length, song.lead, .32 * energy, -.12, gate > .8)
            if finale and index % 2 == 0:
                play(mix, start + tick * .25 * beat, midi - 12, length, song.keys, .12, .38)

    # Chart cues share the harmony and retain their exact onset. A dyad distinguishes each double tap by ear.
    for onset, lane, _, kind, hold in notes:
        offset, quality = song.harmony[int(onset // 4) % 4]
        midi = song.tonic + offset + (7 if lane == 0 else -5)
        pan = -.4 if lane == 0 else .4
        length = (hold if kind == 1 else .5 if kind == CHORD else .22) * beat
        play(mix, onset * beat, midi, length, "glass" if lane == 0 else "marimba", .17, pan, kind == 1)
        if kind == CHORD:
            play(mix, onset * beat, midi + (3 if quality in ("m", "m7", "5") else 4),
                 length, "glass" if lane == 0 else "marimba", .17, -pan)

    final = bars * 4 * beat
    for index, offset in enumerate(VOICINGS[song.harmony[0][1]]):
        play(mix, final, song.tonic - 12 + offset, beat * 2.75, song.keys, .19, (index - 1) * .28, True)
    mix_at(mix, final, kit[kick], .48)

    # Soft limiting keeps the backbeat and chart accents audible under chorus layers.
    mix = np.tanh(mix * 1.38)
    peak = float(np.abs(mix).max())
    if not .05 < peak <= 1 or not np.isfinite(mix).all():
        raise ValueError(f"Invalid audio mix: {stem}")
    mix *= .90 / peak
    tail = round(beat * .45 * RATE)
    mix[-tail:] *= np.linspace(1, 0, tail, dtype=np.float32)[:, None]
    with wave.open(str(path), "wb") as stream:
        stream.setparams((2, 2, RATE, 0, "NONE", "not compressed"))
        stream.writeframes(np.rint(mix * 32767).astype("<i2").tobytes())
    tone.cache_clear()
    voice.cache_clear()
    instrument.cache_clear()


def validate_arrangements(stems):
    assert set(stems) == ARRANGEMENTS.keys() and len(stems) == len(ARRANGEMENTS)
    assert len({song.hook for song in ARRANGEMENTS.values()}) == len(ARRANGEMENTS)
    assert len({song.harmony for song in ARRANGEMENTS.values()}) == len(ARRANGEMENTS)
    assert {song.groove for song in ARRANGEMENTS.values()} == GROOVES.keys() and len(GROOVES) == len(ARRANGEMENTS)
    assert len({(groove.kick, groove.backbeat, groove.hats) for groove in GROOVES.values()}) == len(GROOVES)
    for song in ARRANGEMENTS.values():
        assert song.groove in GROOVES and len(song.harmony) == 4
        assert all(quality in VOICINGS for _, quality in song.harmony)
        assert len(song.hook) == 2 and all(bar and 0 <= bar[0][0] <= bar[-1][0] < 16 for bar in song.hook)
        assert all(a[0] < b[0] for bar in song.hook for a, b in zip(bar, bar[1:]))
