"""LUNAR CURRENT bridges DAWN ORBIT and FIRST ORBIT with short eighth-note runs."""

from generate_stage_shows import BackdropStyle, Section, Show
from phrase_score import Harmony, Passage, Stage, bar, score as iter_score, chart as make_chart

SILVER = (.76, .85, .94)
MINT = (.42, .82, .74)
GOLD = (.94, .79, .54)

HARMONY = (
    Harmony(31, (55, 59, 62, 66, 69)),
    Harmony(28, (55, 59, 62, 64)),
    Harmony(36, (60, 64, 67, 71)),
    Harmony(38, (62, 66, 69, 71)),
)

# Four bars per phrase. Lessons and finale share timing, hand order and pitches.
PHRASES = {
    "drift": (
        bar((0, 4, 8, 12), "FJFJ", (74, 78, 81, 78)),
        bar((0, 4, 8, 12), "FFJJ", (76, 79, 78, 74)),
        bar((0, 4, 8, 12), "JFJF", (76, 79, 83, 79)),
        bar((0, 4, 8, 12), "JJFF", (78, 81, 78, 74)),
    ),
    "pairs": (
        bar((0, 4, 6, 8, 12), "JFFJJ", (74, 78, 81, 78, 74)),
        bar((0, 4, 6, 8, 12), "FJJFF", (76, 79, 83, 79, 76)),
        bar((0, 4, 6, 8, 12), "JFFJJ", (76, 79, 83, 79, 76)),
        bar((0, 4, 6, 8, 12), "FJJFF", (78, 81, 83, 81, 78)),
    ),
    "current": (
        bar((0, 4, 6, 8, 10, 14), "FJFJFJ", (74, 78, 81, 83, 81, 78)),
        bar((0, 4, 8, 10, 12), "JFJFJ", (76, 79, 83, 81, 79)),
        bar((0, 4, 6, 8, 10, 14), "JFJFJF", (76, 79, 83, 84, 83, 79)),
        bar((0, 4, 8, 10, 12), "FJFJF", (78, 81, 83, 81, 78)),
    ),
    "unison": (
        bar((0, 0, 4, 8, 12), "FJFJF", (74, 81, 78, 81, 78)),
        bar((0, 4, 6, 8, 12), "JFJFJ", (76, 79, 83, 79, 76)),
        bar((0, 4, 8, 8, 12), "FJFJF", (76, 79, 76, 83, 79)),
        bar((0, 4, 6, 8, 12), "JFJFJ", (78, 81, 83, 81, 78)),
    ),
    "breathe": (
        bar((0, 8), "FJ", (74, 78)),
        bar((0, 8), "JF", (76, 79)),
        bar((0, 8), "FJ", (76, 79)),
        bar((0, 8), "JF", (78, 74)),
    ),
    "resolve": (bar((0, 0), "FJ", (74, 81)), (), (), ()),
}


def cue(bar_index, passage):
    calm = passage.groove in ("break", "outro")
    energy = passage.energy
    return Section(bar_index, passage.phrase.title(), energy,
                   primary=SILVER, secondary=GOLD if passage.phrase == "unison" else MINT,
                   waves=.18 + energy * .7, corona=.3 + energy * .6,
                   stardust=.4 + energy * .45, brightness=.45 if calm else .82,
                   blend_beats=.5 if calm else 2)


def lesson(stem, title, bpm, phrases, energy, tail_bars=2):
    passages = tuple(Passage(phrase, .12 if phrase == "resolve" else energy + index * .025,
                             "outro" if phrase == "resolve" else "pulse")
                     for index, phrase in enumerate(phrases))
    cues = tuple(cue(index * 4, passage) for index, passage in enumerate(passages))
    if tail_bars:
        cues += (cue(len(passages) * 4, Passage("Afterglow", .04, "outro")),)
    return Stage(stem, title, bpm, passages,
                 Show(.87, .52, .5, cues, 3, style=BackdropStyle.LUNAR_CURRENT), tail_bars)


LESSONS = (
    lesson("MoonlitSteps", "MOONLIT STEPS", 116, ("breathe", "drift", "drift"), .3),
    lesson("TidalPairs", "TIDAL PAIRS", 118, ("pairs", "pairs", "drift", "pairs"), .4),
    lesson("SilverStream", "SILVER STREAM", 120, ("current", "current", "pairs", "current"), .48),
    lesson("LunarHarmony", "LUNAR HARMONY", 120,
           ("unison", "unison", "current", "unison", "resolve"), .53, tail_bars=0),
)

MAIN_PASSAGES = (
    Passage("drift", .32, "intro"), Passage("pairs", .44, "pulse"),
    Passage("current", .55, "lift"), Passage("unison", .62, "lift"),
    Passage("pairs", .58, "pulse"), Passage("current", .66, "lift"),
    Passage("breathe", .18, "break"), Passage("drift", .4, "pulse"),
    Passage("pairs", .55, "pulse"), Passage("current", .68, "lift"),
    Passage("unison", .73, "lift"), Passage("current", .77, "lift"),
    Passage("unison", .8, "lift"), Passage("resolve", .1, "outro"),
)
FINALE = Stage("LunarCurrent", "LUNAR CURRENT", 120, MAIN_PASSAGES,
               Show(.94, .7, .58, tuple(cue(index * 4, passage)
                    for index, passage in enumerate(MAIN_PASSAGES)), 5,
                    style=BackdropStyle.LUNAR_CURRENT))
STAGES = LESSONS + (FINALE,)


def score(stage):
    return iter_score(stage, PHRASES)


def chart(stage):
    return make_chart(stage, PHRASES)
