"""DAWN ORBIT: a moderate introduction, with every finale phrase practiced first."""

from generate_stage_shows import BackdropStyle, Section, Show
from phrase_score import Harmony, Passage, Stage, bar, score as iter_score, chart as make_chart

DAWN_BLUE = (.52, .62, .82)
DAWN_GOLD = (.97, .75, .48)
DAWN_ROSE = (.83, .61, .68)

HARMONY = (
    Harmony(36, (60, 64, 67, 71)),
    Harmony(33, (57, 60, 64, 67)),
    Harmony(29, (57, 60, 64, 65)),
    Harmony(31, (55, 59, 62, 64)),
)

PHRASES = {
    "signal": (
        bar((0, 8), "FF", (72, 76)),
        bar((0, 4, 8), "FFF", (76, 74, 72)),
        bar((0, 8), "JJ", (69, 72)),
        bar((0, 4, 8), "JJJ", (71, 74, 67)),
    ),
    "exchange": (
        bar((0, 4, 8), "FJF", (72, 76, 79)),
        bar((0, 4, 12), "JFJ", (76, 72, 69)),
        bar((0, 8, 12), "FJF", (69, 72, 77)),
        bar((0, 4, 8, 12), "JFJF", (74, 71, 69, 67)),
    ),
    "steady": (
        bar((0, 4, 8, 12), "FJFJ", (72, 76, 79, 76)),
        bar((0, 4, 8, 12), "FFJJ", (72, 76, 74, 72)),
        bar((0, 4, 8, 12), "JFJF", (69, 72, 77, 76)),
        bar((0, 4, 8, 12), "JJFF", (74, 71, 69, 67)),
    ),
    "leap": (
        bar((0, 4, 6, 8, 12), "FJFJF", (72, 76, 79, 76, 74)),
        bar((0, 4, 8, 12), "JFJF", (72, 69, 72, 76)),
        bar((0, 4, 8, 10, 12), "FJFJF", (69, 72, 77, 76, 72)),
        bar((0, 4, 8, 12), "JFJF", (74, 71, 69, 67)),
    ),
    "shared": (
        bar((0, 0, 8, 12), "FJFJ", (72, 79, 76, 74)),
        bar((0, 4, 8, 12), "FJFJ", (72, 69, 72, 76)),
        bar((0, 4, 8, 8), "FJFJ", (69, 72, 72, 77)),
        bar((0, 4, 8, 12), "JFJF", (74, 71, 69, 67)),
    ),
}


def lesson(stem, title, bpm, phrases, energy):
    passages = tuple(Passage(phrase, energy + index * .04, "pulse")
                     for index, phrase in enumerate(phrases))
    cues = tuple(Section(index * 4, passage.phrase.title(), passage.energy,
                         primary=DAWN_BLUE, secondary=DAWN_GOLD, brightness=.8,
                         nebula=.62 + passage.energy * .36, aurora=.24 + passage.energy * .55,
                         stardust=.7 + passage.energy * .3)
                 for index, passage in enumerate(passages))
    cues += (Section(len(passages) * 4, "Settle", .04, primary=DAWN_BLUE, secondary=DAWN_GOLD,
                     nebula=.45, aurora=.08, stardust=.5, brightness=.3, blend_beats=.5),)
    return Stage(stem, title, bpm, passages,
                 Show(.84, .42, .5, cues, 1.8, style=BackdropStyle.DAWN_NEBULA), tail_bars=1)


LESSONS = (
    lesson("FirstSignal", "FIRST SIGNAL", 108, ("signal", "exchange"), .22),
    lesson("SmallLeap", "SMALL LEAP", 112, ("steady", "leap", "leap"), .34),
    lesson("SharedLight", "SHARED LIGHT", 112, ("shared", "shared", "leap", "shared"), .44),
)

FINALE = Stage("DawnOrbit", "DAWN ORBIT", 112, (
    Passage("signal", .26, "intro"), Passage("exchange", .34, "pulse"),
    Passage("steady", .43, "pulse"), Passage("leap", .5, "lift"),
    Passage("shared", .57, "lift"), Passage("signal", .2, "break"),
    Passage("exchange", .4, "pulse"), Passage("leap", .55, "lift"),
    Passage("steady", .6, "lift"), Passage("shared", .64, "lift"),
), Show(.94, .6, .58, (
    Section(0, "Dawn", .25, primary=DAWN_BLUE, secondary=DAWN_GOLD,
            nebula=.6, aurora=.22, stardust=.65, brightness=.76),
    Section(4, "Twin lights", .34, primary=DAWN_BLUE, secondary=DAWN_GOLD,
            nebula=.67, aurora=.32, stardust=.72, brightness=.8),
    Section(8, "A steady orbit", .43, primary=DAWN_BLUE, secondary=DAWN_GOLD,
            nebula=.73, aurora=.44, stardust=.78, brightness=.83),
    Section(12, "Small leap", .5, primary=DAWN_BLUE, secondary=DAWN_ROSE,
            nebula=.78, aurora=.57, stardust=.82, brightness=.85),
    Section(16, "Shared light", .57, primary=DAWN_ROSE, secondary=DAWN_GOLD,
            nebula=.84, aurora=.7, stardust=.86, brightness=.87),
    Section(20, "Breathe", .18, primary=DAWN_BLUE, secondary=DAWN_ROSE,
            nebula=.5, aurora=.12, stardust=.55, brightness=.5, blend_beats=1),
    Section(24, "Return", .4, primary=DAWN_BLUE, secondary=DAWN_GOLD,
            nebula=.68, aurora=.38, stardust=.74, brightness=.78),
    Section(28, "Morning current", .55, primary=DAWN_BLUE, secondary=DAWN_GOLD,
            nebula=.8, aurora=.62, stardust=.83, brightness=.84),
    Section(32, "Homeward", .6, primary=DAWN_ROSE, secondary=DAWN_GOLD,
            nebula=.86, aurora=.76, stardust=.9, brightness=.87),
    Section(36, "Dawn orbit", .64, primary=DAWN_ROSE, secondary=DAWN_GOLD,
            nebula=.92, aurora=.88, stardust=.95, brightness=.9),
    Section(40, "Afterlight", .04, primary=DAWN_BLUE, secondary=DAWN_GOLD,
            nebula=.4, aurora=.06, stardust=.45, brightness=.25, blend_beats=.5),
), fade_out_seconds=4.285714, style=BackdropStyle.DAWN_NEBULA), tail_bars=2)

STAGES = LESSONS + (FINALE,)


def score(stage):
    return iter_score(stage, PHRASES)


def chart(stage):
    return make_chart(stage, PHRASES)
