"""Chapter 5 learning transfer, difficulty, musical sync and safe scene installation."""

from pathlib import Path
import unittest
from unittest.mock import Mock, patch

import numpy as np

from chapter_catalog import CHAPTERS, register_catalog
from chapter_five_audio import render_audio
from chapter_five_score import FINALE, LESSONS, PHRASES, STAGES, chart, score
from chapter_five_selection import SCENE, install_selection, validate_selection
from chapter_four_score import FINALE as PREVIOUS_FINALE, chart as previous_chart
from generate_chapter_five import validate_score
from generate_stage_shows import BackdropStyle


class ChapterFiveTests(unittest.TestCase):
    def test_lessons_teach_identical_finale_hands_and_pitches(self):
        finale = list(score(FINALE))
        practiced = set()
        for stage in LESSONS:
            notes = list(score(stage))
            for index, passage in enumerate(stage.passages):
                practiced.add(passage.phrase)
                local = [(note.tick - index * 64, note.lane, note.midi)
                         for note in notes if index * 64 <= note.tick < (index + 1) * 64]
                match = next(i for i, item in enumerate(FINALE.passages) if item.phrase == passage.phrase)
                excerpt = [(note.tick - match * 64, note.lane, note.midi)
                           for note in finale if match * 64 <= note.tick < (match + 1) * 64]
                self.assertEqual(local, excerpt, stage.stem)
        self.assertEqual(practiced, set(PHRASES))
        introduced = set()
        for stage, expected in zip(LESSONS, ({"coast", "spark"}, {"phase"}, {"flare"}, {"shell", "dock"})):
            phrases = {passage.phrase for passage in stage.passages}
            self.assertEqual(phrases - introduced, expected)
            introduced |= phrases

    def test_difficulty_steps_up_without_changing_controls_or_timing(self):
        validate_score()
        self.assertEqual([stage.bpm for stage in STAGES], [156, 160, 164, 168, 168])
        self.assertEqual([len(chart(stage)) for stage in STAGES], [104, 128, 143, 158, 655])
        self.assertGreater(min(stage.bpm for stage in STAGES), PREVIOUS_FINALE.bpm)
        density = len(chart(FINALE)) / FINALE.duration
        previous = len(previous_chart(PREVIOUS_FINALE)) / PREVIOUS_FINALE.duration
        self.assertGreater(density / previous, 1.2)
        self.assertLess(density / previous, 1.45)
        self.assertGreater(FINALE.duration, 130)
        self.assertLess(FINALE.duration, 150)
        longest = 1
        for stage in STAGES:
            run = 1
            for left, right in zip(list(score(stage)), list(score(stage))[1:]):
                if right.tick - left.tick == 1:
                    self.assertNotEqual(left.lane, right.lane, stage.stem)
                    run += 1
                else:
                    run = 1
                longest = max(longest, run)
        self.assertEqual(longest, 8)

    def test_every_playable_onset_has_the_exact_dry_lead_attack(self):
        for stage in STAGES:
            attacks = []

            def record_mix(buffer, seconds, sound, gain=1, pan=0):
                if gain == .36:
                    attacks.append((seconds, int(sound[0]), pan))

            with patch("chapter_five_audio.RATE", 100), \
                 patch("chapter_five_audio.instrument", side_effect=lambda midi, duration, kind: np.array([midi])), \
                 patch("chapter_five_audio.mix_at", side_effect=record_mix), \
                 patch("chapter_five_audio.arrange_bar"), patch("chapter_five_audio.chord"), \
                 patch("chapter_five_audio.percussion", return_value={}), \
                 patch("chapter_five_audio.wave.open"), patch("builtins.print"):
                render_audio(stage, "unused.wav")
            expected = [(note.tick / 4 * 60 / stage.bpm, note.midi, -.22 if note.lane == 0 else .22)
                        for note in score(stage)]
            self.assertEqual(len(attacks), len(expected))
            for actual, wanted in zip(attacks, expected):
                self.assertAlmostEqual(actual[0], wanted[0], places=10)
                self.assertEqual(actual[1:], wanted[1:])

    def test_break_and_outro_visuals_follow_the_arrangement(self):
        for stage in STAGES:
            self.assertEqual(stage.show.style, BackdropStyle.PULSAR_RIFT)
            cues = {cue.bar: cue for cue in stage.show.sections}
            for index, passage in enumerate(stage.passages):
                if passage.groove not in ("break", "outro"):
                    continue
                cue = cues[index * 4]
                self.assertLess(cue.energy, .25)
                self.assertEqual(cue.rays, 0)
                self.assertLessEqual(cue.blend_beats, .5)
        break_start = next(index for index, passage in enumerate(FINALE.passages) if passage.groove == "break")
        self.assertLess(len(PHRASES["coast"][0]), len(PHRASES["flare"][0]))
        self.assertGreaterEqual(sum(p.groove == "break" for p in FINALE.passages[break_start:]), 2)

    def test_catalog_appends_a_sixth_system_and_preserves_old_references(self):
        self.assertEqual([chapter.number for chapter in CHAPTERS], list(range(6)))
        self.assertEqual(len({chapter.asset_guid for chapter in CHAPTERS}), 6)
        for newline in ("\n", "\r\n"):
            refs = [f"  - {{fileID: 11400000, guid: {chapter.asset_guid}, type: 2}}" for chapter in CHAPTERS[:5]]
            original = newline.join(("  chapters:", *refs, "  selectionScene: custom/select.unity",
                                     "  gameplayScene: custom/play.unity", ""))
            updated = register_catalog(original, 5)
            added = f"  - {{fileID: 11400000, guid: {CHAPTERS[5].asset_guid}, type: 2}}{newline}"
            self.assertEqual(updated.replace(added, ""), original)
            self.assertEqual(register_catalog(updated, 5), updated)
            with self.assertRaisesRegex(ValueError, "more than once"):
                register_catalog("  chapters:" + newline + added * 2, 5)

    def test_selection_regeneration_preserves_authored_scene_edits(self):
        validate_selection(STAGES)
        original = SCENE.read_bytes().replace(b"Fractured stellar shells surround a violet pulsar.",
                                             b"An authored chapter description.")
        path = Mock(spec=Path)
        path.read_bytes.return_value = original
        path.read_text.return_value = original.decode("utf-8")
        install_selection(STAGES, path)
        path.write_bytes.assert_not_called()


if __name__ == "__main__":
    unittest.main()
