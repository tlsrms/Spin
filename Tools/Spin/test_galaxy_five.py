"""Final chapter progression, four-key playability and safe removal of 1-6."""

from collections import Counter
from dataclasses import replace
from pathlib import Path
import re
import tempfile
import unittest
from unittest.mock import patch

from chapter_arrangements import KEY_LANES, SONGS as OLD_SONGS, benchmark
from galaxy_four_score import SONGS as FOUR_SONGS
from galaxy_five_score import LEVELS, SONGS, chart, key_roles, metrics, score, stages, track_arguments, validate_score
from galaxy_five_selection import SCENE, array, component, documents, guid, install_selection, level_path, reference, subtree
from generate_galaxy_five import retire_level_six, show_for, validate_assets
from generate_stage_shows import BackdropStyle
import generate_demo_content as writer


class GalaxyFiveTests(unittest.TestCase):
    def test_twenty_stages_in_five_levels_with_increasing_difficulty(self):
        validate_score()
        self.assertEqual([l.number for l in LEVELS], [1, 2, 3, 4, 5])
        self.assertTrue(all(len(stages(l)) == 4 for l in LEVELS))
        values = [metrics(s)['difficulty'] for s in SONGS]
        self.assertTrue(all(a < b for a, b in zip(values, values[1:])))
        self.assertLessEqual(max(values[:16]), benchmark()['nps'] * 1.12)
        self.assertGreater(values[-1], benchmark()['nps'] * 1.2)
        self.assertLess(values[-1], benchmark()['nps'] * 1.65)
        self.assertGreaterEqual(SONGS[-1].duration, 100)

    def test_e_arrives_alone_then_chords_holds_and_inner_flicks_follow(self):
        first = score(SONGS[0])
        first_e = next(n for n in first if n.key == 'E')
        self.assertGreaterEqual(first_e.beat, 16)
        self.assertEqual(sum(n.beat == first_e.beat for n in first), 1)
        self.assertFalse(any(n.duration or n.flick for n in first))
        notes = score(SONGS[2])
        self.assertTrue(any({n.key for n in notes if n.beat == beat} == {'E', 'F'} for beat in {n.beat for n in notes}))
        self.assertTrue(any(n.key == 'E' and h.key == 'F' and h.beat < n.beat < h.beat + h.duration
                            for h in score(SONGS[4]) if h.duration for n in score(SONGS[4])))
        self.assertFalse(any(n.flick and KEY_LANES[n.key] == 0 for s in SONGS[:8] for n in score(s)))
        self.assertTrue(any(n.flick and KEY_LANES[n.key] == 0 for n in score(SONGS[8])))

    def test_flick_recovery_and_current_primary_holds_use_all_four_keys(self):
        held_keys, swapped_lanes = set(), set()
        for song in SONGS:
            notes = score(song)
            roles = key_roles(song)
            for n, role in zip(notes, roles):
                if n.duration:
                    self.assertEqual(role, 0)
                    held_keys.add(n.key)
                if n.flick:
                    swapped_lanes.add(KEY_LANES[n.key])
                    self.assertEqual(role, 0)
                    self.assertTrue(all(abs(other.beat - n.beat) >= 1 for other in notes
                                        if other is not n and KEY_LANES[other.key] == KEY_LANES[n.key]))
            for beat in sorted({n.beat for n in notes}):
                active = {n.key for n in notes if n.beat == beat or n.beat < beat < n.beat + n.duration}
                self.assertLessEqual(len(active), 2, (song.stem, beat, active))
        self.assertEqual(held_keys, set('FEJI'))
        self.assertEqual(swapped_lanes, {0, 1})
        final = score(SONGS[-1])
        self.assertEqual({n.key for n in final}, set('FEJI'))
        self.assertTrue(any(n.duration for n in final))
        self.assertTrue(any(n.flick for n in final))
        self.assertEqual(max(Counter(n.beat for n in final).values()), 2)

    def test_original_hooks_and_final_pulsar_art(self):
        self.assertEqual(len({s.motif for s in SONGS}), 20)
        self.assertFalse({s.motif for s in SONGS} & {s.motif for s in OLD_SONGS + FOUR_SONGS})
        self.assertGreaterEqual(len({s.groove for s in SONGS}), 7)
        self.assertGreaterEqual(SONGS[-1].sections.count('drop'), 2)
        self.assertIn('break', SONGS[-1].sections)
        self.assertTrue(all(show_for(s).style == BackdropStyle.PULSAR_RIFT for s in stages(LEVELS[-1])))
        self.assertTrue(any(c.primary == (.61, .39, 1.) and c.secondary == (1., .38, .68)
                            for c in show_for(SONGS[-1]).sections))

    def test_serialized_roles_match_notes_after_both_orbit_swaps(self):
        for song in SONGS:
            with tempfile.TemporaryDirectory() as temporary:
                folder = Path(temporary)
                with patch.object(writer, 'content_path', side_effect=lambda name: folder / name):
                    writer.write_track(chart(song), stem=song.stem, display_name=song.title, bpm=song.bpm,
                                       stage_show=song.stem + 'Show', description=song.description, **track_arguments(song))
                text = (folder / (song.stem + '.asset')).read_text(encoding='utf-8')
                matches = re.findall(r'  - beat: ([\d.]+)\n    lane: (\d+)\n((?:    [^\n]+\n)*)', text)
                self.assertEqual([(float(b), int(l)) for b, l, _ in matches], chart(song))
                self.assertEqual([int(re.search(r'keyRole: (\d+)', f)[1]) if 'keyRole:' in f else 0
                                  for _, _, f in matches], key_roles(song))
                self.assertEqual(text.count('    kind: 2\n'), sum(n.flick for n in score(song)))

    def test_remove_old_level_preserves_other_chapter_data_and_is_idempotent(self):
        identity = guid('Assets/GameData/Levels/Level6.asset')
        for newline in ('\n', '\r\n'):
            with tempfile.TemporaryDirectory() as temporary:
                folder = Path(temporary)
                path = folder / 'Assets/GameData/Chapters/Chapter1Galaxy.asset'
                path.parent.mkdir(parents=True)
                original = newline.join(('  displayName: FIRST LIGHT', '  levels:',
                    '  - {fileID: 11400000, guid: keep-this-level, type: 2}',
                    f'  - {{fileID: 11400000, guid: {identity}, type: 2}}', ''))
                path.write_bytes(original.encode())
                with patch('generate_galaxy_five.ROOT', folder):
                    retire_level_six()
                    changed = path.read_bytes()
                    retire_level_six()
                self.assertEqual(path.read_bytes(), changed)
                self.assertNotIn(identity.encode(), changed)
                self.assertEqual(changed.decode(), original.replace(
                    f'  - {{fileID: 11400000, guid: {identity}, type: 2}}{newline}', ''))

    def test_scene_install_keeps_other_objects_and_has_no_new_dangling_references(self):
        raw = SCENE.read_bytes()
        old = documents(raw.decode('utf-8').replace('\r\n', '\n'))
        installed = any(f'guid: {guid(level_path(1))},' in block for _, block in old.values())
        with tempfile.TemporaryDirectory() as temporary:
            path = Path(temporary) / 'StageSelect.unity'
            path.write_bytes(raw)
            install_selection(path)
            updated = path.read_bytes()
            install_selection(path)
            self.assertEqual(path.read_bytes(), updated)
            new = documents(updated.decode('utf-8').replace('\r\n', '\n'))
        unresolved = lambda blocks: {int(i) for _, b in blocks.values() for i in re.findall(r'\{fileID: (\d+)\}', b)
                                     if int(i) and int(i) not in blocks}
        self.assertLessEqual(unresolved(new), unresolved(old))
        if not installed:
            retired_id = component(old, 'SelectionSystemGraphic', guid('Assets/GameData/Levels/Level6.asset'))
            removed = subtree(old, reference(old[retired_id][1], 'm_GameObject'))
            map_id = component(old, 'SolarSystemMapGraphic')
            parent = reference(old[map_id][1], 'systemSpace')
            repositioned = {reference(old[reference(old[view][1], 'orbitPlane')][1], 'm_Father')
                            for view in array(old[map_id][1], 'systemViews') if view != retired_id}
            for identity in old.keys() - removed - {map_id, parent} - repositioned:
                self.assertEqual(new[identity], old[identity])

    def test_audio_renderer_accepts_four_key_score(self):
        from chapter_arrangement_audio import render_audio
        song = replace(SONGS[-1], sections=('verse',))
        with tempfile.TemporaryDirectory() as temporary, patch('chapter_arrangement_audio.score', side_effect=AssertionError('Legacy chart')):
            render_audio(song, Path(temporary) / 'four-keys.wav', score(song))

    def test_actual_assets_catalog_audio_and_scene(self):
        validate_assets()


if __name__ == '__main__':
    unittest.main()
