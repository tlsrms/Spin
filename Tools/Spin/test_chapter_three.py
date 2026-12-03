"""Contract tests for learning transfer, playability and safe catalog registration."""

import unittest
from unittest.mock import patch

import numpy as np

from chapter_three_audio import render_audio
from chapter_three_score import FINALE, LESSONS, PHRASES, STAGES, chart, score
from generate_chapter_three import CHAPTER_GUID, registered_catalog, validate_score
from generate_demo_content import guid


class ChapterThreeTests(unittest.TestCase):
    def test_lessons_are_exact_finale_excerpts_including_pitch(self):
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

    def test_playability_and_difficulty_progression(self):
        validate_score()
        self.assertEqual([len(chart(stage)) for stage in LESSONS], [80, 96, 116, 96, 157])
        for stage in STAGES:
            events = chart(stage)
            for lane in (0, 1):
                times = [beat * 60 / stage.bpm for beat, hand in events if hand == lane]
                # Two +/-50ms judgement windows must never overlap on the same hand.
                self.assertGreater(min(b - a for a, b in zip(times, times[1:])), .1)
            for beat, _ in events:
                if events.count((beat, 0)) and events.count((beat, 1)):
                    neighbours = [abs(other - beat) for other, _ in events if other != beat]
                    self.assertGreaterEqual(min(neighbours), .5)
        for name, bars in PHRASES.items():
            for notes in bars:
                ordered = sorted(notes, key=lambda note: note.tick)
                for left, right in zip(ordered, ordered[1:]):
                    if right.tick - left.tick == 1:
                        self.assertEqual(name, "spark")
                        self.assertNotEqual(left.lane, right.lane)

    def test_catalog_registration_preserves_other_fields_and_is_idempotent(self):
        for newline in ("\n", "\r\n"):
            original = newline.join(("MonoBehaviour:", "  chapters:",
                "  - {fileID: 11400000, guid: " + "a" * 32 + ", type: 2}",
                "  selectionScene: custom/select.unity", "  gameplayScene: custom/play.unity", ""))
            updated = registered_catalog(original)
            self.assertEqual(registered_catalog(updated), updated)
            added = f"  - {{fileID: 11400000, guid: {CHAPTER_GUID}, type: 2}}{newline}"
            self.assertEqual(updated.replace(added, ""), original)
            self.assertLess(updated.index("a" * 32), updated.index(CHAPTER_GUID))

    def test_catalog_rejects_duplicate_registration(self):
        ref = f"  - {{fileID: 11400000, guid: {CHAPTER_GUID}, type: 2}}\n"
        with self.assertRaisesRegex(ValueError, "more than once"):
            registered_catalog("  chapters:\n" + ref * 2)

    def test_renderer_uses_the_score_for_every_lead_attack(self):
        # Silence the backing and intercept dry lead attacks. Rendering at a tiny
        # sample rate keeps this test fast while checking the actual render path.
        for stage in STAGES:
            attacks = []

            def fake_instrument(midi, duration, kind):
                return np.array([midi], dtype=np.float32)

            def record_mix(buffer, seconds, sound, gain=1, pan=0):
                if gain in (.23, .3):
                    attacks.append((seconds, int(sound[0]), pan))

            with patch("chapter_three_audio.RATE", 100), \
                 patch("chapter_three_audio.instrument", side_effect=fake_instrument), \
                 patch("chapter_three_audio.mix_at", side_effect=record_mix), \
                 patch("chapter_three_audio.arrange_bar"), \
                 patch("chapter_three_audio.play_chord"), \
                 patch("chapter_three_audio.percussion", return_value={}), \
                 patch("chapter_three_audio.wave.open"), patch("builtins.print"):
                render_audio(stage, "unused.wav")
            expected = [(note.tick / 4 * 60 / stage.bpm, note.midi,
                         -.22 if note.lane == 0 else .22) for note in score(stage)]
            self.assertEqual(len(attacks), len(expected))
            for actual, wanted in zip(attacks, expected):
                self.assertAlmostEqual(actual[0], wanted[0], places=10)
                self.assertEqual(actual[1:], wanted[1:])


if __name__ == "__main__":
    unittest.main()
