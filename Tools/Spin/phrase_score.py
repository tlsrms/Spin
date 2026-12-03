"""Shared score types for exact lesson-to-finale phrase reuse."""

from dataclasses import dataclass
from generate_stage_shows import Show

TICKS_PER_BEAT = 4
TICKS_PER_BAR = 16


@dataclass(frozen=True)
class Note:
    tick: int
    lane: int
    midi: int


@dataclass(frozen=True)
class Harmony:
    bass: int
    voices: tuple


@dataclass(frozen=True)
class Passage:
    phrase: str
    energy: float
    groove: str = "disco"


@dataclass(frozen=True)
class Stage:
    stem: str
    title: str
    bpm: int
    passages: tuple
    show: Show
    tail_bars: int = 0

    @property
    def bars(self):
        return len(self.passages) * 4 + self.tail_bars

    @property
    def duration(self):
        return self.bars * 4 * 60 / self.bpm


def bar(ticks, hands, pitches):
    if len(ticks) != len(hands) or len(ticks) != len(pitches):
        raise ValueError("Every onset needs a hand and a melody pitch")
    return tuple(Note(tick, "FJ".index(hand), midi)
                 for tick, hand, midi in zip(ticks, hands, pitches))


def score(stage, phrases):
    for index, passage in enumerate(stage.passages):
        for bar_index, notes in enumerate(phrases[passage.phrase]):
            offset = (index * 4 + bar_index) * TICKS_PER_BAR
            for note in sorted(notes, key=lambda item: (item.tick, item.lane)):
                yield Note(offset + note.tick, note.lane, note.midi)


def chart(stage, phrases):
    return [(note.tick / TICKS_PER_BEAT, note.lane) for note in score(stage, phrases)]
