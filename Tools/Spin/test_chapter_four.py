"""Learning transfer, input safety, musical sync and Chapter 4 registration contracts."""

import unittest
from unittest.mock import patch

import numpy as np

from chapter_catalog import CHAPTERS, register_catalog
from chapter_four_audio import render_audio
from chapter_four_score import FINALE, LESSONS, PHRASES, STAGES, chart, score
from chapter_three_score import FINALE as PREVIOUS_FINALE, chart as previous_chart
from generate_chapter_four import validate_score
from generate_stage_shows import BackdropStyle


class ChapterFourTests(unittest.TestCase):
    def test_every_finale_phrase_is_practiced_with_identical_hands_and_pitches(self):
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
        self.assertEqual(practiced, {passage.phrase for passage in FINALE.passages})
        self.assertEqual(practiced, set(PHRASES))

    def test_learning_order_and_tempo_build_toward_the_finale(self):
        self.assertEqual([stage.bpm for stage in STAGES], [136, 140, 144, 148, 148])
        new_skills = [{p.phrase for p in stage.passages} for stage in LESSONS]
        learned = set()
        for actual, expected_new in zip(new_skills, (
                {"coast", "slingshot"}, {"polarity"}, {"relay"}, {"converge", "dock"})):
            self.assertEqual(actual - learned, expected_new)
            learned |= actual
        self.assertLess(FINALE.duration, 160)
        self.assertGreater(FINALE.duration, 130)
        density = len(chart(FINALE)) / FINALE.duration
        previous_density = len(previous_chart(PREVIOUS_FINALE)) / PREVIOUS_FINALE.duration
        self.assertGreater(density / previous_density, 1.1)
        self.assertLess(density / previous_density, 1.3)

    def test_fast_runs_alternate_hands_and_chords_leave_recovery_space(self):
        validate_score()
        longest_run = 0
        for stage in STAGES:
            notes = list(score(stage))
            run = 1
            for left, right in zip(notes, notes[1:]):
                if right.tick - left.tick == 1:
                    self.assertNotEqual(left.lane, right.lane)
                    run += 1
                else:
                    run = 1
                longest_run = max(longest_run, run)
        self.assertEqual(longest_run, 6)
        self.assertEqual([len(chart(stage)) for stage in STAGES], [86, 110, 118, 148, 516])

    def test_dry_lead_attacks_match_every_chart_onset_including_chords(self):
        for stage in STAGES:
            attacks = []

            def record_mix(buffer, seconds, sound, gain=1, pan=0):
                if gain == .34:
                    attacks.append((seconds, int(sound[0]), pan))

            with patch("chapter_four_audio.RATE", 100), \
                 patch("chapter_four_audio.instrument", side_effect=lambda midi, duration, kind: np.array([midi])), \
                 patch("chapter_four_audio.mix_at", side_effect=record_mix), \
                 patch("chapter_four_audio.arrange_bar"), patch("chapter_four_audio.chord"), \
                 patch("chapter_four_audio.percussion", return_value={}), \
                 patch("chapter_four_audio.wave.open"), patch("builtins.print"):
                render_audio(stage, "unused.wav")
            expected = [(note.tick / 4 * 60 / stage.bpm, note.midi, -.2 if note.lane == 0 else .2)
                        for note in score(stage)]
            self.assertEqual(len(attacks), len(expected))
            for actual, wanted in zip(attacks, expected):
                self.assertAlmostEqual(actual[0], wanted[0], places=10)
                self.assertEqual(actual[1:], wanted[1:])

    def test_background_and_music_share_break_and_outro_boundaries(self):
        for stage in STAGES:
            self.assertEqual(stage.show.style, BackdropStyle.GRAVITY_DRIVE)
        cues = {cue.bar: cue for cue in FINALE.show.sections}
        for index, passage in enumerate(FINALE.passages):
            if index == 0 or passage.groove not in ("break", "outro"):
                continue
            if FINALE.passages[index - 1].groove == passage.groove:
                continue
            cue = cues[index * 4]
            self.assertLess(cue.energy, .25)
            self.assertEqual(cue.jets, 0)
            self.assertLessEqual(cue.blend_beats, .5)
        self.assertLess(cues[84].brightness, cues[68].brightness)

    def test_catalog_adds_fifth_system_without_changing_existing_references(self):
        self.assertEqual([chapter.number for chapter in CHAPTERS[:5]], [0, 1, 2, 3, 4])
        self.assertEqual(len({chapter.asset_guid for chapter in CHAPTERS}), len(CHAPTERS))
        for newline in ("\n", "\r\n"):
            previous_refs = [f"  - {{fileID: 11400000, guid: {chapter.asset_guid}, type: 2}}"
                             for chapter in CHAPTERS[:4]]
            original = newline.join(("  chapters:", *previous_refs,
                                     "  selectionScene: custom/select.unity", "  gameplayScene: custom/play.unity", ""))
            updated = register_catalog(original, 4)
            added = f"  - {{fileID: 11400000, guid: {CHAPTERS[4].asset_guid}, type: 2}}{newline}"
            self.assertEqual(updated.replace(added, ""), original)
            self.assertEqual(register_catalog(updated, 4), updated)
            self.assertLess(updated.index(CHAPTERS[3].asset_guid), updated.index(CHAPTERS[4].asset_guid))
            with self.assertRaisesRegex(ValueError, "more than once"):
                register_catalog("  chapters:" + newline + added * 2, 4)


if __name__ == "__main__":
    unittest.main()
