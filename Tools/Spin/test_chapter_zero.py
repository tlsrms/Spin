"""Difficulty, learning transfer, audio sync and chapter migration contracts."""

from collections import Counter
import unittest
from unittest.mock import patch
import numpy as np

from chapter_catalog import CHAPTERS, register_catalog
from chapter_zero_audio import render_audio
from chapter_zero_score import FINALE, LESSONS, STAGES, chart, score
from generate_chapter_zero import validate_score
from generate_chapter_two import LESSONS as NEON_LESSONS, make_lesson_chart, validate_chart, write_lesson_track
from generate_demo_content import guid
from generate_neon_finale import DURATION as NEON_DURATION, make_chart as neon_chart


class ChapterZeroTests(unittest.TestCase):
    def test_lessons_introduce_skills_before_combining_them(self):
        prerequisites = {"exchange": {"signal"}, "steady": {"exchange"},
                         "leap": {"steady"}, "shared": {"steady", "leap"}}
        learned = set()
        for lesson in LESSONS:
            for passage in lesson.passages:
                self.assertTrue(prerequisites.get(passage.phrase, set()) <= learned,
                                f"{lesson.stem}: {passage.phrase} introduced before its prerequisites")
                learned.add(passage.phrase)
        self.assertEqual(learned, {passage.phrase for passage in FINALE.passages})

    def test_every_practiced_phrase_is_an_exact_finale_excerpt(self):
        finale = list(score(FINALE))
        for lesson in LESSONS:
            notes = list(score(lesson))
            for index, passage in enumerate(lesson.passages):
                local = [(note.tick - index * 64, note.lane, note.midi)
                         for note in notes if index * 64 <= note.tick < (index + 1) * 64]
                match = next(i for i, item in enumerate(FINALE.passages) if item.phrase == passage.phrase)
                excerpt = [(note.tick - match * 64, note.lane, note.midi)
                           for note in finale if match * 64 <= note.tick < (match + 1) * 64]
                self.assertEqual(local, excerpt, lesson.stem)
        practiced = {item.phrase for stage in LESSONS for item in stage.passages}
        self.assertEqual(practiced, {item.phrase for item in FINALE.passages})

    def test_finale_is_easier_but_still_covers_all_input_skills(self):
        validate_score()
        notes = chart(FINALE)
        self.assertEqual(FINALE.bpm, 112)
        self.assertAlmostEqual(FINALE.duration, 90)
        density = len(notes) / FINALE.duration
        previous_density = len(neon_chart()) / NEON_DURATION
        self.assertLess(density, previous_density * .6)
        self.assertGreater(density, previous_density * .4)
        self.assertGreaterEqual(max(sum(bar * 4 <= beat < (bar + 1) * 4 for beat, _ in notes)
                                    for bar in range(FINALE.bars)), 5)
        chords = sum(count == 2 for count in Counter(beat for beat, _ in notes).values())
        self.assertEqual(chords, 4)
        self.assertTrue(any(right - left == .5 for left, right in zip(sorted(set(beat for beat, _ in notes)),
                                                                     sorted(set(beat for beat, _ in notes))[1:])))

    def test_strengthened_practices_are_a_small_increase(self):
        previous_counts = (16, 36, 64, 80, 104)
        expected_additions = (4, 4, 8, 8, 12)
        for index, lesson in enumerate(NEON_LESSONS):
            events = make_lesson_chart(index)
            validate_chart(index, events)
            self.assertEqual(len(events) - previous_counts[index], expected_additions[index])
            self.assertLessEqual(len(events), previous_counts[index] * 1.25)
            for lane in (0, 1):
                beats = [beat for beat, hand in events if hand == lane]
                self.assertGreaterEqual(min(b - a for a, b in zip(beats, beats[1:])), .5)

    def test_note_rewrite_preserves_custom_settings_and_progress_identity(self):
        with patch("generate_chapter_two.content_path") as content:
            path = content.return_value
            path.exists.return_value = True
            header = "  progressId: saved-player-progress\r\n  bpm: 120\r\n  stageShow: custom-show\r\n"
            path.read_bytes.return_value = (header + "  notes:\r\n  - beat: 0\r\n    lane: 0\r\n  extra: keep\r\n").encode()
            write_lesson_track(NEON_LESSONS[0], [(0, 0), (2, 1)])
            result = path.write_bytes.call_args.args[0].decode()
            self.assertTrue(result.startswith(header))
            self.assertTrue(result.endswith("  extra: keep\r\n"))
            self.assertIn("  - beat: 2\r\n    lane: 1\r\n", result)

    def test_chapter_insertion_preserves_old_guids_order_and_scene_paths(self):
        self.assertEqual(CHAPTERS[2].asset_guid, guid("Assets/Spin/Content/Chapter0.asset"))
        self.assertEqual(CHAPTERS[3].asset_guid, guid("Assets/Spin/Content/Chapter1.asset"))
        self.assertEqual(len({chapter.asset_guid for chapter in CHAPTERS}), len(CHAPTERS))
        for newline in ("\n", "\r\n"):
            old = newline.join(("  chapters:",
                f"  - {{fileID: 11400000, guid: {CHAPTERS[2].asset_guid}, type: 2}}",
                f"  - {{fileID: 11400000, guid: {CHAPTERS[3].asset_guid}, type: 2}}",
                "  selectionScene: custom/select.unity", "  gameplayScene: custom/play.unity", ""))
            updated = register_catalog(old, 0)
            self.assertEqual(register_catalog(updated, 0), updated)
            self.assertLess(updated.index(CHAPTERS[0].asset_guid), updated.index(CHAPTERS[2].asset_guid))
            added = f"  - {{fileID: 11400000, guid: {CHAPTERS[0].asset_guid}, type: 2}}{newline}"
            self.assertEqual(updated.replace(added, ""), old)

    def test_audio_attacks_follow_every_chart_note_including_chords(self):
        for stage in STAGES:
            attacks = []

            def record_mix(buffer, seconds, sound, gain=1, pan=0):
                if gain == .33:
                    attacks.append((seconds, int(sound[0]), pan))

            with patch("chapter_zero_audio.RATE", 100), \
                 patch("chapter_zero_audio.melody_tone", side_effect=lambda midi, duration: np.array([midi])), \
                 patch("chapter_zero_audio.mix_at", side_effect=record_mix), \
                 patch("chapter_zero_audio.arrange_bar"), \
                 patch("chapter_zero_audio.drum_bank"), \
                 patch("chapter_zero_audio.tone", return_value=np.zeros(1)), \
                 patch("chapter_zero_audio.wave.open"), patch("builtins.print"):
                render_audio(stage, "unused.wav")
            expected = [(note.tick / 4 * 60 / stage.bpm, note.midi, -.2 if note.lane == 0 else .2)
                        for note in score(stage)]
            self.assertEqual(len(attacks), len(expected))
            for actual, wanted in zip(attacks, expected):
                self.assertAlmostEqual(actual[0], wanted[0], places=10)
                self.assertEqual(actual[1:], wanted[1:])


if __name__ == "__main__":
    unittest.main()
