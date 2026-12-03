"""PULSAR RIFT: faster syncopation, eight-note rolls and offset chord accents.

Lessons and finale use the same hand/pitch phrases. Sixteenths alternate hands;
chords retain a half-beat recovery margin and judgement windows stay unchanged.
"""

from phrase_score import Harmony, Passage, Stage, bar, score as iter_score, chart as make_chart
from generate_stage_shows import BackdropStyle, Section, Show

VIOLET = (.61, .39, 1.0)
ROSE = (1.0, .38, .68)
ICE = (.70, .88, 1.0)

# Dm9 / Bbmaj9 / Fmaj9 / C9: glassy melody over a broken-beat bass arrangement.
HARMONY = (
    Harmony(38, (62, 65, 69, 72, 76)),
    Harmony(34, (58, 62, 65, 69, 72)),
    Harmony(29, (53, 57, 60, 64, 67)),
    Harmony(36, (60, 64, 67, 70, 74)),
)

PHRASES = {
    "spark": (
        bar((0, 2, 4, 6, 8, 10, 12, 14), "FJFJFJFJ", (74, 77, 81, 84, 86, 84, 81, 77)),
        bar((0, 2, 4, 6, 8, 10, 12, 14), "JFJFJFJF", (74, 77, 81, 84, 81, 77, 74, 72)),
        bar((0, 2, 4, 6, 8, 10, 12, 14), "FJFJFJFJ", (72, 76, 79, 81, 84, 81, 79, 76)),
        bar((0, 2, 4, 6, 8, 10, 12, 14), "JFJFJFJF", (74, 76, 79, 82, 84, 82, 79, 76)),
    ),
    "phase": (
        bar((0, 2, 5, 7, 8, 10, 12, 14), "FJFJFJFJ", (74, 81, 77, 84, 86, 84, 81, 77)),
        bar((0, 3, 5, 6, 8, 10, 12, 14), "JFJFJFJF", (74, 81, 77, 84, 81, 77, 74, 72)),
        bar((0, 2, 5, 7, 8, 10, 12, 14), "JFJFJFJF", (72, 79, 76, 81, 84, 81, 79, 76)),
        bar((0, 3, 5, 6, 8, 10, 12, 14), "FJFJFJFJ", (74, 79, 76, 82, 84, 82, 79, 76)),
    ),
    "flare": (
        bar((0, 2, 4, 8, 9, 10, 11, 12, 13, 14, 15), "FJFJFJFJFJF",
            (74, 77, 81, 84, 86, 89, 88, 86, 84, 81, 77)),
        bar((2, 4, 6, 8, 10, 12, 14), "JFJFJFJ", (74, 77, 81, 84, 81, 77, 74)),
        bar((0, 2, 4, 5, 6, 7, 8, 9, 10, 11, 14), "JFJFJFJFJFJ",
            (72, 76, 79, 81, 84, 86, 84, 81, 79, 76, 72)),
        bar((0, 2, 4, 6, 8, 10, 12, 14), "FJFJFJFJ", (74, 76, 79, 82, 84, 82, 79, 76)),
    ),
    "shell": (
        bar((2, 2, 6, 8, 10, 10, 14), "FJFJFJF", (74, 81, 77, 84, 81, 88, 77)),
        bar((0, 2, 4, 4, 8, 10, 12, 12), "JFJFJFJF", (74, 77, 81, 86, 84, 81, 74, 81)),
        bar((2, 2, 6, 8, 10, 10, 14), "JFJFJFJ", (72, 79, 76, 81, 79, 86, 76)),
        bar((0, 2, 6, 6, 10, 12, 14), "FJFJFJF", (74, 76, 79, 86, 82, 79, 76)),
    ),
    "coast": (
        bar((0, 8), "FJ", (74, 81)), bar((0, 8), "JF", (77, 74)),
        bar((0, 8), "FJ", (72, 79)), bar((0, 8), "JF", (74, 76)),
    ),
    "dock": (bar((0, 0), "FJ", (74, 81)), (), (), ()),
}


def cue(index, passage):
    quiet = passage.groove in ("intro", "break", "outro")
    energy = passage.energy
    return Section(index * 4, passage.phrase.title(), energy,
                   primary=ICE if quiet else VIOLET, secondary=VIOLET if quiet else ROSE,
                   waves=.18 + energy * .6, rays=0 if quiet else energy * .75,
                   corona=.14 + energy * .72, brightness=.34 + energy * .5,
                   blend_beats=.5 if quiet else 1)


def make_stage(stem, title, bpm, passages, tail_bars=0):
    sections = tuple(cue(index, passage) for index, passage in enumerate(passages))
    if tail_bars:
        sections += (Section(len(passages) * 4, "Afterglow", .03, waves=.1,
                             primary=ICE, secondary=VIOLET, brightness=.25),)
    return Stage(stem, title, bpm, tuple(passages),
                 Show(.92, .76, .68, sections, 8 * 60 / bpm, BackdropStyle.PULSAR_RIFT), tail_bars)


def lesson(stem, title, bpm, phrases, energy, tail_bars=2):
    return make_stage(stem, title, bpm, tuple(
        Passage(phrase, .08 if phrase == "dock" else .2 if phrase == "coast"
                else min(.9, energy + index * .04),
                "outro" if phrase == "dock" else "intro" if phrase == "coast" else "drive")
        for index, phrase in enumerate(phrases)), tail_bars)


LESSONS = (
    lesson("RiftSignal", "RIFT SIGNAL", 156, ("coast", "spark", "spark", "spark"), .46),
    lesson("PhaseShift", "PHASE SHIFT", 160, ("phase", "phase", "spark", "phase"), .56),
    lesson("FlareRun", "FLARE RUN", 164, ("flare", "flare", "phase", "flare"), .65),
    lesson("ShatteredPulse", "SHATTERED PULSE", 168,
           ("shell", "shell", "flare", "shell", "phase", "dock"), .72, tail_bars=0),
)

FINALE = make_stage("PulsarRift", "PULSAR RIFT", 168, (
    Passage("coast", .2, "intro"),
    Passage("spark", .5, "drive"), Passage("phase", .6, "drive"), Passage("spark", .68, "drive"),
    Passage("phase", .76, "build"), Passage("flare", .86, "drive"), Passage("shell", .9, "drive"),
    Passage("flare", .94, "drive"), Passage("phase", .88, "drive"),
    Passage("coast", .16, "break"), Passage("coast", .22, "break"),
    Passage("spark", .54, "half"), Passage("phase", .7, "build"),
    Passage("flare", .88, "drive"), Passage("shell", .92, "drive"), Passage("spark", .94, "drive"),
    Passage("flare", .98, "drive"), Passage("shell", 1, "drive"), Passage("flare", 1, "drive"),
    Passage("phase", .96, "drive"), Passage("shell", 1, "drive"), Passage("spark", .88, "drive"),
    Passage("coast", .16, "outro"), Passage("dock", .04, "outro"),
))

STAGES = LESSONS + (FINALE,)


def score(stage):
    return iter_score(stage, PHRASES)


def chart(stage):
    return make_chart(stage, PHRASES)
