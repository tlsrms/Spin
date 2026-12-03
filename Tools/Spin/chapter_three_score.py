"""Chapter 3: one score shared by the practice tracks, finale, audio and shows.

Positions use integer sixteenth-note ticks (four ticks per beat). Each lesson
repeats complete four-bar phrases from PRISM PARADE, including their pitches.
Changing a phrase therefore changes both the lesson and the corresponding finale.
"""

from phrase_score import Harmony, Passage, Stage, bar, score as iter_score, chart as make_chart

from generate_stage_shows import BackdropStyle, Section, Show, IVORY, AMBER, WHITE

TICKS_PER_BEAT = 4
TICKS_PER_BAR = 16
CYAN = (.25, .82, .92)
CORAL = (1.0, .42, .34)
LILAC = (.66, .52, .95)


# Dmaj9 / Bm9 / Gmaj9 / A6: a bright four-bar refrain with warm extended chords.
HARMONY = (
    Harmony(38, (62, 66, 69, 73, 76)),
    Harmony(35, (59, 62, 66, 69, 73)),
    Harmony(31, (55, 59, 62, 66, 69)),
    Harmony(33, (57, 61, 64, 66, 69)),
)


# These are the playable melodies, not approximations of the backing rhythm.
# A chord is two notes at one tick; the sixteenth bursts always alternate hands.
PHRASES = {
    "skip": (
        bar((0, 4, 6, 10, 12), "FJFJF", (74, 78, 81, 78, 76)),
        bar((0, 4, 6, 10, 14), "JFJFJ", (74, 78, 81, 78, 73)),
        bar((0, 4, 6, 10, 12), "FJFJF", (74, 79, 83, 81, 79)),
        bar((0, 4, 6, 10, 12), "JFJFJ", (76, 78, 81, 78, 73)),
    ),
    "bounce": (
        bar((0, 2, 4, 8, 10, 12), "FFJJFF", (74, 78, 81, 78, 76, 74)),
        bar((0, 2, 4, 8, 10, 12), "JJFFJJ", (73, 74, 78, 81, 78, 74)),
        bar((0, 4, 6, 8, 12, 14), "FJJFJJ", (71, 74, 79, 83, 81, 79)),
        bar((0, 2, 4, 8, 10, 12), "JJFFJF", (81, 78, 76, 73, 76, 78)),
    ),
    "chase": (
        bar((0, 2, 4, 6, 8, 10, 12, 14), "FJFJFJFJ", (74, 78, 81, 85, 83, 81, 78, 76)),
        bar((0, 2, 4, 6, 8, 10, 12), "JFJFJFJ", (74, 78, 81, 85, 81, 78, 74)),
        bar((0, 2, 4, 6, 8, 10, 12, 14), "FJFJFJFJ", (71, 74, 78, 79, 83, 81, 79, 78)),
        bar((0, 2, 4, 8, 10, 12), "JFJFJF", (76, 78, 81, 83, 81, 78)),
    ),
    "spark": (
        bar((0, 4, 8, 9, 10, 11, 14), "FJFJFJF", (74, 78, 81, 83, 85, 83, 81)),
        bar((0, 4, 6, 8, 12), "JFJFJ", (78, 74, 73, 74, 78)),
        bar((0, 4, 8, 9, 10, 11, 14), "JFJFJFJ", (79, 83, 86, 85, 83, 81, 79)),
        bar((0, 4, 6, 8, 12), "FJFJF", (81, 78, 76, 73, 69)),
    ),
    "together": (
        bar((0, 0, 4, 6, 8, 10, 12), "FJFJFJF", (74, 81, 78, 81, 85, 83, 81)),
        bar((0, 2, 4, 8, 12, 12), "JFJFFJ", (78, 81, 78, 74, 73, 78)),
        bar((0, 0, 4, 6, 8, 10, 12), "FJFJFJF", (71, 79, 74, 79, 83, 81, 79)),
        bar((0, 2, 4, 8, 12, 12), "JFJFFJ", (81, 78, 76, 73, 69, 76)),
    ),
    "breathe": (
        bar((0, 8), "FJ", (74, 78)),
        bar((0, 8), "JF", (78, 74)),
        bar((0, 8), "FJ", (71, 79)),
        bar((0, 8), "JF", (76, 73)),
    ),
    "resolve": (
        bar((0, 0), "FJ", (74, 81)), (), (), (),
    ),
}


def lesson(stem, title, bpm, phrases, tint):
    detail = {"skip": .3, "bounce": .42, "chase": .55, "spark": .68, "together": .8}[phrases[0]]
    passages = tuple(Passage(phrase, .42 + .09 * index)
                     for index, phrase in enumerate(phrases))
    cues = tuple(Section(index * 4, f"{phrase.title()} {index + 1}", passage.energy,
                         primary=tint if index % 2 else IVORY, secondary=AMBER,
                         brightness=.82, skyline=.4 + index * .06,
                         prisms=detail * (.5 + index * .1), confetti=detail * index * .12)
                 for index, (phrase, passage) in enumerate(zip(phrases, passages)))
    cues += (Section(len(phrases) * 4, "Settle", .06, primary=tint,
                     brightness=.25, blend_beats=.5, skyline=.18, prisms=.08),)
    return Stage(stem, title, bpm, passages,
                 Show(.88, detail, .5 + detail * .4, cues, 2.5, BackdropStyle.PRISM_CITY), tail_bars=2)


LESSONS = (
    lesson("SidewalkSkip", "SIDEWALK SKIP", 128, ("skip",) * 4, CYAN),
    lesson("DoubleBounce", "DOUBLE BOUNCE", 132, ("bounce",) * 4, CORAL),
    lesson("PrismChase", "PRISM CHASE", 136, ("chase",) * 4, CYAN),
    lesson("PocketSpark", "POCKET SPARK", 132, ("spark",) * 4, LILAC),
    lesson("TogetherWeGlow", "TOGETHER WE GLOW", 136,
           ("together", "together", "chase", "together", "spark", "together"), CORAL),
)

FINALE = Stage("PrismParade", "PRISM PARADE", 136, (
    Passage("skip", .46, "intro"), Passage("skip", .55),
    Passage("bounce", .64), Passage("bounce", .72, "build"),
    Passage("skip", .9), Passage("bounce", .94),
    Passage("chase", .96), Passage("together", .96),
    Passage("breathe", .24, "break"), Passage("breathe", .34, "break"),
    Passage("chase", .66, "breakbeat"), Passage("chase", .78, "build"),
    Passage("spark", .9, "breakbeat"), Passage("spark", .94, "breakbeat"),
    Passage("skip", .96), Passage("bounce", .98),
    Passage("spark", 1), Passage("together", 1),
    Passage("chase", 1), Passage("together", 1),
    Passage("breathe", .2, "outro"), Passage("resolve", .08, "outro"),
), Show(.95, .9, .92, (
    Section(0, "Streetlights", .4, primary=CYAN, secondary=IVORY, brightness=.8,
            skyline=.55, prisms=.18, confetti=.02),
    Section(8, "Sidewalk bounce", .65, primary=CORAL, secondary=AMBER, brightness=.85,
            skyline=.75, prisms=.35, confetti=.12),
    Section(16, "Prism parade", .95, primary=CYAN, secondary=CORAL, brightness=.9,
            skyline=.9, prisms=.8, confetti=.5),
    Section(24, "Open avenue", .96, primary=CORAL, secondary=WHITE, brightness=.9,
            skyline=.95, prisms=.9, confetti=.7),
    Section(32, "Rooftop interlude", .22, primary=LILAC, secondary=CYAN, brightness=.6,
            blend_beats=.5, skyline=.3, prisms=.15),
    Section(40, "Chase the light", .65, primary=CYAN, secondary=LILAC, brightness=.85,
            skyline=.65, prisms=.55, confetti=.25),
    Section(48, "Pocket sparks", .9, primary=LILAC, secondary=CORAL, brightness=.9,
            skyline=.8, prisms=.9, confetti=.65),
    Section(56, "Full color", 1, primary=CORAL, secondary=CYAN, brightness=.92,
            skyline=1, prisms=.95, confetti=.85),
    Section(64, "Skyline", 1, primary=CYAN, secondary=WHITE, brightness=.92,
            skyline=.9, prisms=1, confetti=.9),
    Section(72, "Confetti", 1, primary=AMBER, secondary=CORAL, brightness=.95,
            skyline=1, prisms=1, confetti=1),
    Section(80, "Afterglow", .14, primary=LILAC, secondary=IVORY, brightness=.4,
            blend_beats=.5, skyline=.25, prisms=.14, confetti=.03),
    Section(84, "Home in color", .02, primary=CYAN, secondary=IVORY, brightness=.25,
            skyline=.08, prisms=.04),
), fade_out_seconds=7.0588235, style=BackdropStyle.PRISM_CITY))

STAGES = LESSONS + (FINALE,)


def score(stage):
    return iter_score(stage, PHRASES)


def chart(stage):
    return make_chart(stage, PHRASES)
