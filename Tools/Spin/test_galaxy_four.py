"""Chapter 4 progression, safe role changes, serialization and authored bindings."""

from dataclasses import replace
from pathlib import Path
import tempfile
import unittest
from unittest.mock import patch

from chapter_arrangements import KEY_LANES, SONGS as PREVIOUS_SONGS, benchmark
from galaxy_four_score import LEVELS, SONGS, chart, metrics, score, validate_score
from galaxy_four_selection import SCENE, install_selection
from generate_galaxy_four import validate_assets
import generate_demo_content as writer


class GalaxyFourTests(unittest.TestCase):
    def test_difficulty_increases_across_all_twelve_stages_with_bounded_finale(self):
        validate_score()
        values = [metrics(song)["difficulty"] for song in SONGS]
        self.assertTrue(all(a < b for a, b in zip(values, values[1:])))
        self.assertEqual([s.bpm for s in SONGS], sorted(s.bpm for s in SONGS))
        self.assertEqual(len(SONGS), 12)
        self.assertEqual(len(LEVELS), 3)
        finale = metrics(SONGS[-1])
        self.assertGreaterEqual(finale["presses_per_second"], benchmark()["nps"])
        self.assertLessEqual(finale["difficulty"], benchmark()["nps"] * 1.12)
        self.assertLessEqual(finale["peak_1s"], benchmark()["peak_1s"] + 1)

    def test_outer_flicks_are_followed_by_both_physical_primaries_and_holds(self):
        physical_holds = set()
        for song in SONGS:
            primary = "J"
            notes = score(song)
            self.assertGreaterEqual(sum(n.flick for n in notes), 4)
            for note in notes:
                physical = "F" if note.key == "F" else primary if note.key == "J" else "I" if primary == "J" else "J"
                self.assertNotEqual(physical, "E")
                if note.flick:
                    self.assertEqual(note.key, "J")
                    self.assertEqual(KEY_LANES[note.key], 1)
                    primary = "I" if primary == "J" else "J"
                    self.assertTrue(any(n.beat > note.beat and n.key == "J" for n in notes))
                elif note.duration and note.key == "J":
                    physical_holds.add(physical)
        self.assertEqual(physical_holds, {"J", "I"})
        self.assertGreaterEqual(next(n.beat for n in score(SONGS[0]) if n.flick), 16)

    def test_music_has_distinct_hooks_grooves_and_two_finale_drops(self):
        self.assertEqual(len({s.motif for s in SONGS}), 12)
        self.assertFalse({s.motif for s in SONGS} & {s.motif for s in PREVIOUS_SONGS})
        self.assertGreaterEqual(len({s.groove for s in SONGS}), 7)
        self.assertTrue(all("build" in s.sections and "drop" in s.sections and "final" in s.sections for s in SONGS))
        self.assertEqual(SONGS[-1].sections.count("drop"), 2)
        self.assertIn("bridge", SONGS[-1].sections)
        self.assertIn("peak", SONGS[-1].sections)

    def test_writer_serializes_flicks_and_preserves_chapter_four_chart(self):
        for song in SONGS:
            notes = score(song)
            with tempfile.TemporaryDirectory() as temporary:
                folder = Path(temporary)
                with patch.object(writer, "content_path", side_effect=lambda name: folder / name):
                    writer.write_track(chart(song), stem=song.stem, display_name=song.title, bpm=song.bpm,
                                       stage_show=song.stem + "Show", description=song.description,
                                       key_roles=[int(n.key == "I") for n in notes],
                                       hold_notes=[(n.beat, KEY_LANES[n.key], n.duration) for n in notes if n.duration],
                                       flick_notes=[(n.beat, 1) for n in notes if n.flick])
                self.assertEqual((folder / (song.stem + ".asset")).read_bytes(), writer.content_path(song.stem + ".asset").read_bytes())

    def test_invalid_flick_metadata_fails_before_writing(self):
        for flicks, holds, roles in (([(2, 1)], (), [0]), ([(0, 1), (0, 1)], (), [0]),
                                    ([(0, 1)], [(0, 1, 1)], [0]), ([(0, 1)], (), [1])):
            with self.assertRaises(ValueError), patch.object(writer, "content_path") as output:
                writer.write_track([(0, 1)], flick_notes=flicks, hold_notes=holds, key_roles=roles)
            output.assert_not_called()

    def test_audio_renders_supplied_flick_score_instead_of_legacy_chart(self):
        from chapter_arrangement_audio import render_audio
        song = replace(SONGS[0], sections=("intro",))
        with tempfile.TemporaryDirectory() as temporary, patch("chapter_arrangement_audio.score", side_effect=AssertionError("Legacy score was used")):
            render_audio(song, Path(temporary) / "preview.wav", score(song))

    def test_selection_install_is_idempotent(self):
        with tempfile.TemporaryDirectory() as temporary:
            path = Path(temporary) / "StageSelect.unity"
            original = SCENE.read_bytes()
            path.write_bytes(original)
            install_selection(path)
            self.assertEqual(path.read_bytes(), original)

    def test_actual_charts_references_music_and_shows(self):
        validate_assets()

    def test_choruses_are_audibly_stronger_than_intros_and_bridges(self):
        import wave
        import numpy as np
        for song in SONGS:
            with wave.open(str(writer.content_path(song.stem + ".wav")), "rb") as stream:
                rate = stream.getframerate()
                pcm = np.frombuffer(stream.readframes(stream.getnframes()), dtype="<i2").reshape(-1, 2).astype(np.float32)
            levels = {}
            for part, section in enumerate(song.sections):
                start = round((part * 16 + .25) * 60 / song.bpm * rate)
                end = round(((part + 1) * 16 - .25) * 60 / song.bpm * rate)
                levels.setdefault(section, []).append(float(np.sqrt(np.mean(pcm[start:end] ** 2))))
            quiet = min(value for name in ("intro", "bridge") for value in levels.get(name, []))
            loud = max(value for name in ("drop", "peak", "final") for value in levels.get(name, []))
            self.assertGreater(loud / quiet, 1.3, song.stem)


if __name__ == "__main__":
    unittest.main()
