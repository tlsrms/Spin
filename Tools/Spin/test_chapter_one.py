"""Difficulty bridge, learning transfer, score/audio sync and middle-of-catalog insertion."""

from collections import Counter
import unittest
from unittest.mock import patch

import numpy as np

from chapter_catalog import CHAPTERS, register_catalog
from chapter_one_audio import render_audio
from chapter_one_score import FINALE, LESSONS, PHRASES, STAGES, chart, score
from chapter_zero_score import FINALE as DAWN, chart as dawn_chart
from generate_chapter_one import validate_score
from generate_demo_content import guid
from generate_neon_finale import BPM as NEON_BPM, DURATION as NEON_DURATION, make_chart as neon_chart
from generate_stage_shows import BackdropStyle


class ChapterOneTests(unittest.TestCase):
    def test_every_finale_phrase_is_learned_in_order_and_reused_exactly(self):
        finale = list(score(FINALE))
        learned = set()
        for lesson, additions in zip(LESSONS, (
                {"breathe", "drift"}, {"pairs"}, {"current"}, {"unison", "resolve"})):
            names = {p.phrase for p in lesson.passages}
            self.assertEqual(names - learned, additions)
            learned |= names
            notes = list(score(lesson))
            for index, passage in enumerate(lesson.passages):
                local = [(n.tick - index * 64, n.lane, n.midi)
                         for n in notes if index * 64 <= n.tick < (index + 1) * 64]
                match = next(i for i, p in enumerate(FINALE.passages) if p.phrase == passage.phrase)
                excerpt = [(n.tick - match * 64, n.lane, n.midi)
                           for n in finale if match * 64 <= n.tick < (match + 1) * 64]
                self.assertEqual(local, excerpt)
        self.assertEqual(learned, {p.phrase for p in FINALE.passages})
        self.assertEqual(learned, set(PHRASES))

    def test_finale_bridges_tempo_duration_density_and_chord_count(self):
        validate_score()
        self.assertLess(DAWN.bpm, FINALE.bpm)
        self.assertLess(FINALE.bpm, NEON_BPM)
        self.assertLess(DAWN.duration, FINALE.duration)
        self.assertLess(FINALE.duration, NEON_DURATION)
        low = len(dawn_chart(DAWN)) / DAWN.duration
        high = len(neon_chart()) / NEON_DURATION
        density = len(chart(FINALE)) / FINALE.duration
        self.assertGreater(density, low * 1.25)
        self.assertLess(density, high * .8)
        chord_count = lambda events: sum(n == 2 for n in Counter(b for b, _ in events).values())
        self.assertLess(chord_count(dawn_chart(DAWN)), chord_count(chart(FINALE)))
        self.assertLess(chord_count(chart(FINALE)), chord_count(neon_chart()))
        self.assertEqual(chord_count(chart(FINALE)), 7)

    def test_eighth_runs_stay_short_with_recovery_before_chords(self):
        longest = 1
        for stage in STAGES:
            events = chart(stage)
            beats = sorted({beat for beat, _ in events})
            run = 1
            for a, b in zip(beats, beats[1:]):
                self.assertGreaterEqual(b - a, .5)
                run = run + 1 if b - a == .5 else 1
                longest = max(longest, run)
            for beat, count in Counter(b for b, _ in events).items():
                if count == 2:
                    self.assertGreaterEqual(min(abs(other - beat) for other in beats if other != beat), 1)
        self.assertEqual(longest, 4)

    def test_every_playable_note_has_a_dry_melody_attack(self):
        for stage in STAGES:
            attacks = []

            def record_mix(buffer, seconds, sound, gain=1, pan=0):
                if gain == .34:
                    attacks.append((seconds, int(sound[0]), pan))

            with patch("chapter_one_audio.RATE", 100), \
                 patch("chapter_one_audio.instrument", side_effect=lambda midi, duration, kind: np.array([midi])), \
                 patch("chapter_one_audio.mix_at", side_effect=record_mix), \
                 patch("chapter_one_audio.arrange_bar"), patch("chapter_one_audio.chord"), \
                 patch("chapter_one_audio.drum_bank"), patch("chapter_one_audio.wave.open"), patch("builtins.print"):
                render_audio(stage, "unused.wav")
            expected = [(n.tick / 4 * 60 / stage.bpm, n.midi, -.2 if n.lane == 0 else .2) for n in score(stage)]
            self.assertEqual(len(attacks), len(expected))
            for actual, wanted in zip(attacks, expected):
                self.assertAlmostEqual(actual[0], wanted[0], places=10)
                self.assertEqual(actual[1:], wanted[1:])

    def test_music_break_and_outro_have_matching_visual_relief(self):
        for stage in STAGES:
            self.assertEqual(stage.show.style, BackdropStyle.LUNAR_CURRENT)
            cues = {cue.bar: cue for cue in stage.show.sections}
            for index, passage in enumerate(stage.passages):
                if passage.groove in ("break", "outro"):
                    self.assertLess(cues[index * 4].energy, .25)
                    self.assertLessEqual(cues[index * 4].brightness, .45)
                    self.assertLessEqual(cues[index * 4].blend_beats, .5)

    def test_insert_between_dawn_and_first_orbit_preserves_existing_identities(self):
        identities = ((0, "DawnOrbitChapter"), (2, "Chapter0"),
                      (3, "Chapter1"), (4, "GravityDriveChapter"))
        for index, name in identities:
            self.assertEqual(CHAPTERS[index].asset_guid, guid(f"Assets/Spin/Content/{name}.asset"))
        self.assertEqual(len({chapter.asset_guid for chapter in CHAPTERS}), len(CHAPTERS))
        for newline in ("\n", "\r\n"):
            refs = [f"  - {{fileID: 11400000, guid: {CHAPTERS[i].asset_guid}, type: 2}}" for i, _ in identities]
            original = newline.join(("  chapters:", *refs, "  selectionScene: custom/select.unity",
                                     "  gameplayScene: custom/play.unity", ""))
            updated = register_catalog(original, 1)
            added = f"  - {{fileID: 11400000, guid: {CHAPTERS[1].asset_guid}, type: 2}}{newline}"
            self.assertEqual(updated.replace(added, ""), original)
            self.assertEqual(register_catalog(updated, 1), updated)
            offsets = [updated.index(chapter.asset_guid) for chapter in CHAPTERS[:5]]
            self.assertEqual(offsets, sorted(offsets))
            with self.assertRaisesRegex(ValueError, "more than once"):
                register_catalog("  chapters:" + newline + added * 2, 1)


if __name__ == "__main__":
    unittest.main()
