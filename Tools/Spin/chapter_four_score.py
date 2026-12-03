"""GRAVITY DRIVE: every playable phrase is shared by lessons and the finale.

Four sixteenth ticks per beat; all rapid runs alternate hands. No new controls,
timing-window changes or surprise finale patterns are introduced.
"""

from phrase_score import Harmony, Passage, Stage, bar, score as iter_score, chart as make_chart
from generate_stage_shows import BackdropStyle, Section, Show

TEAL = (.22, .82, .73)
COPPER = (1.0, .61, .30)
ICE = (.78, .91, .94)

# Em9 / Cmaj9 / Gmaj9 / D6: a darker, forward-moving counterpart to PRISM PARADE.
HARMONY = (
    Harmony(40, (64, 67, 71, 74, 78)),
    Harmony(36, (60, 64, 67, 71, 74)),
    Harmony(31, (55, 59, 62, 66, 69)),
    Harmony(38, (62, 66, 69, 71, 76)),
)

PHRASES = {
    "slingshot": (
        bar((0, 2, 6, 8, 12, 14), "FJFJFJ", (76, 79, 83, 86, 83, 79)),
        bar((0, 2, 4, 6, 10, 12, 14), "JFJFJFJ", (76, 79, 83, 84, 83, 79, 76)),
        bar((0, 2, 6, 8, 12, 14), "FJFJFJ", (74, 78, 79, 83, 81, 79)),
        bar((0, 2, 4, 6, 10, 12, 14), "JFJFJFJ", (78, 81, 83, 86, 83, 81, 78)),
    ),
    "polarity": (
        bar((0, 2, 4, 6, 8, 10, 12), "FFFJJJF", (76, 79, 83, 86, 83, 79, 76)),
        bar((0, 2, 4, 6, 8, 10, 12), "JJJFFFJ", (72, 76, 79, 83, 79, 76, 74)),
        bar((0, 2, 4, 6, 8, 10, 12), "FFFJJJF", (74, 78, 79, 83, 81, 79, 78)),
        bar((0, 2, 4, 6, 8, 10, 12), "JJJFFFJ", (78, 81, 83, 86, 83, 81, 78)),
    ),
    "relay": (
        bar((0, 2, 4, 8, 9, 10, 11, 12, 13), "FJFJFJFJF", (76, 79, 83, 86, 88, 86, 83, 81, 79)),
        bar((0, 2, 4, 6, 8, 12), "JFJFJF", (76, 79, 83, 84, 83, 76)),
        bar((0, 2, 4, 8, 9, 10, 11, 12, 13), "JFJFJFJFJ", (74, 78, 79, 83, 86, 83, 81, 79, 78)),
        bar((0, 2, 4, 6, 8, 12), "FJFJFJ", (78, 81, 83, 86, 83, 78)),
    ),
    "converge": (
        bar((0, 0, 4, 6, 8, 10, 12, 14), "FJFJFJFJ", (76, 83, 79, 83, 86, 83, 79, 76)),
        bar((0, 2, 4, 8, 8, 12, 14), "JFJFJFJ", (76, 79, 83, 72, 79, 76, 74)),
        bar((0, 0, 4, 6, 8, 10, 12, 14), "FJFJFJFJ", (74, 83, 78, 79, 83, 81, 79, 78)),
        bar((0, 2, 4, 8, 8, 12, 14), "JFJFJFJ", (78, 81, 83, 74, 81, 78, 76)),
    ),
    "coast": (
        bar((0, 8), "FJ", (76, 83)), bar((0, 8), "JF", (79, 76)),
        bar((0, 8), "FJ", (74, 79)), bar((0, 8), "JF", (78, 81)),
    ),
    "dock": (bar((0, 0), "FJ", (76, 83)), (), (), ()),
}


def cue(bar_index, name, energy, primary=TEAL, secondary=COPPER):
    return Section(bar_index, name, energy, primary=primary, secondary=secondary,
                   brightness=.42 + energy * .5, accretion=.3 + energy * .65,
                   debris=.18 + energy * .75, jets=max(0, energy - .35) * 1.35)


def lesson(stem, title, bpm, phrases, energy, tail_bars=2):
    passages = tuple(Passage(phrase, .16 if phrase == "dock" else .24 if phrase == "coast"
                             else min(.85, energy + index * .06),
                             "outro" if phrase == "dock" else "intro" if phrase == "coast" else "drive")
                     for index, phrase in enumerate(phrases))
    cues = tuple(cue(index * 4, passage.phrase.title(), passage.energy)
                 for index, passage in enumerate(passages))
    if tail_bars:
        cues += (cue(len(passages) * 4, "Settle", .04),)
    return Stage(stem, title, bpm, passages,
                 Show(.9, .42 + energy * .3, .56 + energy * .2, cues,
                      tail_bars * 4 * 60 / bpm if tail_bars else 8 * 60 / bpm,
                      BackdropStyle.GRAVITY_DRIVE), tail_bars)


LESSONS = (
    lesson("GravityWake", "GRAVITY WAKE", 136, ("coast", "slingshot", "slingshot", "slingshot"), .42),
    lesson("IonSwitch", "ION SWITCH", 140, ("polarity", "polarity", "slingshot", "polarity"), .5),
    lesson("PulseRelay", "PULSE RELAY", 144, ("relay", "relay", "polarity", "relay"), .58),
    lesson("CoreResonance", "CORE RESONANCE", 148,
           ("converge", "converge", "relay", "converge", "slingshot", "dock"), .62, tail_bars=0),
)

FINALE = Stage("GravityDrive", "GRAVITY DRIVE", 148, (
    Passage("coast", .22, "intro"),
    Passage("slingshot", .48, "drive"), Passage("slingshot", .58, "drive"),
    Passage("polarity", .68, "drive"), Passage("polarity", .78, "build"),
    Passage("relay", .86, "drive"), Passage("converge", .9, "drive"),
    Passage("slingshot", .92, "drive"), Passage("relay", .96, "drive"),
    Passage("coast", .22, "break"), Passage("coast", .32, "break"),
    Passage("polarity", .58, "half"), Passage("relay", .72, "build"),
    Passage("slingshot", .86, "drive"), Passage("polarity", .92, "drive"),
    Passage("relay", .98, "drive"), Passage("converge", 1, "drive"),
    Passage("relay", 1, "drive"), Passage("converge", 1, "drive"),
    Passage("slingshot", .88, "drive"),
    Passage("coast", .18, "outro"), Passage("dock", .06, "outro"),
), Show(.96, .86, .88, (
    cue(0, "Wake in the dark", .22, ICE, TEAL),
    cue(4, "Slingshot", .48), cue(12, "Polarity", .68),
    cue(16, "Charge", .78, TEAL, ICE),
    cue(20, "Gravity drive", .92), cue(28, "Debris current", .96, COPPER, ICE),
    cue(36, "Weightless", .18, ICE, TEAL)._replace(blend_beats=.5),
    cue(40, "Distant signal", .3, ICE, TEAL),
    cue(44, "Half gravity", .58), cue(48, "Re-ignite", .72, TEAL, ICE),
    cue(52, "Escape velocity", .9), cue(60, "Core resonance", 1, COPPER, TEAL),
    cue(68, "Event horizon", 1, ICE, TEAL), cue(76, "Last slingshot", .88),
    cue(80, "Coasting home", .14, TEAL, ICE)._replace(blend_beats=.5),
    cue(84, "Dock", .03, ICE, TEAL),
), fade_out_seconds=8 * 60 / 148, style=BackdropStyle.GRAVITY_DRIVE))

STAGES = LESSONS + (FINALE,)


def score(stage):
    return iter_score(stage, PHRASES)


def chart(stage):
    return make_chart(stage, PHRASES)
