"""Build Chapter 2's five strengthened practice stages. NeonOrbit is never rewritten.

All stages keep 120 BPM, a four-beat revolution, and 30/50 ms timing windows.
This legacy level belongs to Galaxy 1 and introduces only F/J taps.
Existing track settings, progress IDs and stage shows are preserved.
"""

from asset_paths import content_path, content_relative, ensure_content_directories
from array import array
from collections import Counter
from dataclasses import dataclass
import argparse
import random
import re
import wave
import numpy as np

from generate_demo_content import RATE, BEAT, add_drum, add_tone, write_audio_meta, write_track, write_wav
from generate_stage_shows import write_stage_show
from chapter_catalog import validate_chapter


@dataclass(frozen=True)
class Lesson:
    stem: str
    title: str
    bars: int
    expected_notes: int


LESSONS = (
    Lesson("FirstContact", "FIRST CONTACT", 8, 20),
    Lesson("BackAndForth", "BACK AND FORTH", 12, 40),
    Lesson("DoubleStep", "DOUBLE STEP", 16, 72),
    Lesson("Offbeat", "OFFBEAT", 16, 88),
    Lesson("Together", "TOGETHER", 20, 116),
)


def make_lesson_chart(index):
    events = []
    for bar in range(LESSONS[index].bars):
        start = bar * 4
        if index == 0:
            # Keep the F/J introduction, with a short quarter-note pickup every other bar.
            lane = 0 if bar < 4 else 1
            beats = (0, 2, 3) if bar % 2 else (0, 2)
            events.extend((start + beat, lane) for beat in beats)
        elif index == 1:
            beats = ((0, 1, 2), (0, 2, 3), (0, 1, 3))[bar % 3]
            if bar % 3 == 2:
                beats = (0, 1, 2, 3)
            first_hand = len(events) % 2
            events.extend((start + beat, (first_hand + step) % 2) for step, beat in enumerate(beats))
        elif index == 2:
            # Familiar quarter notes, first alternating and then repeating the same hand.
            patterns = ((0, 1, 0, 1), (0, 0, 1, 1), (1, 1, 0, 0), (0, 1, 1, 0))
            pattern = patterns[bar // 4]
            events.extend((start + beat, lane) for beat, lane in enumerate(pattern))
            if bar % 2:
                events.append((start + 3.5, 1 - pattern[-1]))
        elif index == 3:
            # One eighth-note pair per bar, predictable for four bars before changing position.
            beats = (0, 1, 1.5, 2, 3) if (bar // 4) % 2 == 0 else (0, 1, 2, 2.5, 3)
            if bar % 2:
                beats += (3.5,)
            events.extend((start + beat, step % 2) for step, beat in enumerate(beats))
        else:
            if bar < 4:
                beats = (0, 1, 2, 3)
            elif 12 <= bar < 16:
                beats = (0, 0.5, 1, 2, 2.5, 3)
            else:
                beats = (0, 1, 1.5, 2, 3)
            if bar in (4, 6, 8, 10, 16, 18):
                beats = tuple(sorted(beats + (0.5,)))
            elif 12 <= bar < 16:
                beats = tuple(sorted(beats + (1.5,)))
            events.extend((start + beat, step % 2) for step, beat in enumerate(beats))
            # Isolated chords first, then a return to them after the short eighth-note bursts.
            if bar in (1, 3, 7, 11, 17, 19):
                last_lane = (len(beats) - 1) % 2
                events.append((start + 3, 1 - last_lane))
    return sorted(events)


def write_lesson_audio(index, events):
    lesson = LESSONS[index]
    song_seconds = lesson.bars * 4 * BEAT
    duration = song_seconds + 2
    samples = array("f", [0]) * round(duration * RATE)
    rng = random.Random(3100 + index)
    roots = (110.0, 87.3071, 130.8128, 97.9989)
    chords = ((220, 261.6256, 329.6276), (174.6141, 220, 261.6256),
              (261.6256, 329.6276, 391.9954), (195.9977, 246.9417, 293.6648))
    # The same F/J pitches lead into the existing finale; backing layers enter gradually.
    for bar in range(lesson.bars):
        start = bar * 4 * BEAT
        chord = (bar // 2 + index) % len(chords)
        for pitch in chords[chord]:
            add_tone(samples, start, pitch, 1.9, 0.018 + index * 0.003, "pad")
        for beat in range(4):
            time = start + beat * BEAT
            if index == 0:
                # Audible but soft quarter-note guide, without extra melodic note attacks.
                add_tone(samples, time, 110, 0.075, 0.05, "bass")
            else:
                add_drum(samples, time, "kick", rng)
                if beat % 2 and index >= 2:
                    add_drum(samples, time, "snare", rng)
                if beat % 2 == 0 or index >= 3:
                    add_tone(samples, time, roots[chord], 0.3, 0.075, "bass")
                if index >= 3:
                    add_drum(samples, time + BEAT / 2, "hat", rng)
    for beat, lane in events:
        add_tone(samples, beat * BEAT, (440.0, 659.2551)[lane], 0.23, 0.18)
    for pitch in (110, 220, 261.6256, 329.6276):
        add_tone(samples, song_seconds, pitch, 1.9, 0.035, "pad")
    write_wav(content_path(f"{lesson.stem}.wav"), samples, peak=0.8)
    write_audio_meta(content_relative(f"{lesson.stem}.wav"))
    return duration


def validate_chart(index, events):
    lesson = LESSONS[index]
    assert len(events) == lesson.expected_notes
    assert len(events) == len(set(events)), "Duplicate lane/beat"
    assert all(0 <= beat < lesson.bars * 4 and lane in (0, 1) for beat, lane in events)
    beats = sorted({beat for beat, _ in events})
    expected_gap = 1 if index < 2 else 0.5
    assert min(right - left for left, right in zip(beats, beats[1:])) == expected_gap
    chord_count = sum(count == 2 for count in Counter(beat for beat, _ in events).values())
    assert chord_count == (6 if index == 4 else 0)


def write_lesson_track(lesson, events):
    path = content_path(f"{lesson.stem}.asset")
    if not path.exists():
        show = write_stage_show(lesson.stem)
        write_track(events, stem=lesson.stem, display_name=lesson.title, stage_show=show)
    original = path.read_bytes().decode("utf-8")
    newline = "\r\n" if "\r\n" in original else "\n"
    notes = "".join(f"  - beat: {beat:g}{newline}    lane: {lane}{newline}    key: {lane}{newline}" for beat, lane in events)
    updated, count = re.subn(r"(?ms)^  notes:\r?\n(?:  - beat:[^\r\n]*\r?\n(?:    [^\r\n]+\r?\n)*)*",
                            lambda _: f"  notes:{newline}" + notes, original)
    if count != 1:
        raise ValueError(f"Expected one notes list: {path}")
    path.write_bytes(updated.encode("utf-8"))


def preflight():
    for lesson in LESSONS:
        path = content_path(f"{lesson.stem}.asset")
        if path.exists():
            text = path.read_text(encoding="utf-8")
            if "  bpm: 120\n" not in text or "  firstBeatOffset: 0\n" not in text:
                raise ValueError(f"{lesson.stem}: custom tempo/offset needs a matching audio arrangement")


def validate_assets():
    for index, lesson in enumerate(LESSONS):
        events = make_lesson_chart(index)
        validate_chart(index, events)
        text = content_path(f"{lesson.stem}.asset").read_text(encoding="utf-8")
        serialized = [(float(beat), int(lane)) for beat, lane in re.findall(r"  - beat: ([\d.]+)\n    lane: (\d+)", text)]
        assert serialized == events, f"{lesson.stem}: serialized chart mismatch"
        with wave.open(str(content_path(f"{lesson.stem}.wav")), "rb") as stream:
            assert (stream.getnchannels(), stream.getsampwidth(), stream.getframerate()) == (1, 2, RATE)
            assert abs(stream.getnframes() / RATE - (lesson.bars * 4 * BEAT + 2)) <= 1 / RATE
            pcm = np.frombuffer(stream.readframes(stream.getnframes()), dtype="<i2").astype(np.float32)
        assert 1000 < np.abs(pcm).max() < 32767, f"{lesson.stem}: silent or clipped audio"
        assert np.abs(pcm[-256:]).max() < 10, f"{lesson.stem}: tail not silent"
        for beat, _ in events:
            start = round(beat * BEAT * RATE)
            window = pcm[start:start + round(.04 * RATE)]
            assert float(np.sqrt(np.mean(window ** 2))) > 100, f"{lesson.stem}: inaudible note at {beat}"
        print(f"  verified {lesson.stem}: {len(events)} notes", flush=True)
    validate_chapter(2, [lesson.stem for lesson in LESSONS] + ["NeonOrbit"])


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--validate-only", action="store_true")
    args = parser.parse_args()
    preflight()
    if args.validate_only:
        validate_assets()
        return
    ensure_content_directories()
    for index, lesson in enumerate(LESSONS):
        events = make_lesson_chart(index)
        validate_chart(index, events)
        duration = write_lesson_audio(index, events)
        write_lesson_track(lesson, events)
        print(f"2-{index + 1} {lesson.title}: {len(events)} notes, {duration:g}s", flush=True)
    validate_assets()
    print("Five Chapter 2 practices rebuilt; NeonOrbit, existing settings and progress IDs preserved.")


if __name__ == "__main__":
    main()
