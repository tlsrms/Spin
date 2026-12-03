"""The revised chapters: real progression, distinct music and stable identities."""

import hashlib
import json
from pathlib import Path
import re
import tempfile
import unittest
from unittest.mock import patch

from chapter_arrangements import LEVELS, SONGS, benchmark, chart, hold_notes, key_roles, metrics, score, secondary_notes, validate_score
from chapter_arrangement_audio import DRIVE_GROOVES, render_audio
import generate_demo_content as writer
import rework_chapters_two_three as content


class ChapterArrangementTests(unittest.TestCase):
    def test_twenty_four_distinct_melodies_and_arrangements(self):
        self.assertEqual(len(SONGS),24)
        shapes = {tuple(b-a for a,b in zip(s.motif,s.motif[1:])) for s in SONGS}
        self.assertEqual(len(shapes),24,"Do not reuse the same melody in another key")
        self.assertEqual(len({s.chords for s in SONGS}),24,"Do not put every song over one chord loop")
        self.assertGreaterEqual(len({s.groove for s in SONGS}),8)
        self.assertGreaterEqual(len({s.voice for s in SONGS}),7)
        self.assertGreaterEqual(len({s.root for s in SONGS}),10)
        self.assertEqual(len({s.stem for s in SONGS}),24)

    def test_level_density_and_difficulty_rise(self):
        for chapter in (2,3):
            levels = [level for level in LEVELS if level.chapter == chapter]
            self.assertEqual([level.number for level in levels],[1,2,3])
            for before,after in zip(levels,levels[1:]):
                self.assertGreater(min(s.bpm for s in after.stages),max(s.bpm for s in before.stages))
                old = [metrics(s)['difficulty'] for s in before.stages]
                new = [metrics(s)['difficulty'] for s in after.stages]
                self.assertGreater(sum(new)/4,sum(old)/4*1.10)
        chapter_two = [level for level in LEVELS if level.chapter == 2]
        for before,after in zip(chapter_two,chapter_two[1:]):
            self.assertGreater(min(metrics(s)['nps'] for s in after.stages),max(metrics(s)['nps'] for s in before.stages))

    def test_i_remains_secondary_and_no_e_or_flick_is_introduced(self):
        validate_score()
        for song in SONGS:
            notes = score(song)
            self.assertTrue(all(n.key in 'FJI' for n in notes))
            self.assertGreaterEqual(sum(n.key in 'FJ' for n in notes),len(notes)*.75)
            self.assertTrue(all(n.key in 'FJ' for n in notes if n.duration))
            if song.chapter == 2:self.assertFalse(hold_notes(song))
        first = score(SONGS[0])
        self.assertGreaterEqual(next(n.beat for n in first if n.key == 'I'),12)
        self.assertLess(len(secondary_notes(SONGS[0]))/len(first),.08)

    def test_variety_comes_from_combinations_without_fast_bursts(self):
        for song in SONGS:
            times=sorted(set(n.beat for n in score(song)))
            self.assertGreaterEqual(min(b-a for a,b in zip(times,times[1:])),.5)
        self.assertTrue(all(metrics(s)['chords'] > 0 for s in LEVELS[1].stages))
        self.assertTrue(all(metrics(s)['chords'] > 0 for s in LEVELS[2].stages))
        notes=score(LEVELS[2].stages[0])
        self.assertTrue(any(a.key=='J' and b.key=='I' and c.key=='J'
                            for a,b,c in zip(notes,notes[1:],notes[2:])))

    def test_gravity_drive_is_the_conservative_difficulty_ceiling(self):
        reference=benchmark()
        self.assertEqual(reference['bpm'],148)
        self.assertAlmostEqual(reference['nps'],3.6159,places=3)
        for song in SONGS:
            data=metrics(song)
            self.assertLessEqual(song.bpm,reference['bpm'])
            self.assertLessEqual(data['nps'],reference['nps']*.85)
            self.assertLessEqual(data['peak_1s'],5)
            self.assertLessEqual(data['peak_2s'],4.5)
            self.assertLessEqual(data['difficulty'],reference['nps'])

    def test_holds_grow_into_free_hand_and_staggered_overlap(self):
        levels = [level for level in LEVELS if level.chapter == 3]
        for level,maximum in zip(levels,(1,3,4)):
            self.assertEqual(max(n.duration for s in level.stages for n in score(s)),maximum)
        first = levels[0].stages[0]
        notes = score(first)
        self.assertEqual(next(n.beat for n in notes if n.duration),16)
        self.assertFalse(any(h.beat<n.beat<h.beat+h.duration for h in notes if h.duration for n in notes))
        self.assertTrue(all(metrics(s)['dual_hold_load'] == 0 for level in levels for s in level.stages))
        for song in levels[1].stages + levels[2].stages:
            self.assertGreater(metrics(song)['hold_auxiliary_taps'],0)
        for song in SONGS:
            notes = score(song)
            for hold in (n for n in notes if n.duration):
                later = [n for n in notes if n.beat>hold.beat and n.key==hold.key]
                if later:self.assertGreaterEqual(later[0].beat-hold.beat-hold.duration,.25)

    def test_later_levels_build_into_drops_and_playable_chorus_accents(self):
        for song in SONGS:
            if song.level == 1 and song.index != 4:
                continue
            self.assertIn(song.groove,DRIVE_GROOVES)
            self.assertIn('build',song.sections)
            self.assertIn('drop',song.sections)
            self.assertIn('final',song.sections)
            if song.level >= 2:
                self.assertGreater(metrics(song)['main_chords'],0)
            if song.level == 3 and song.index == 4:
                self.assertGreaterEqual(song.sections.count('drop'),2)
                self.assertIn('bridge',song.sections)
                self.assertIn('peak',song.sections)
                self.assertEqual(song.sections[-1],'outro')

    def test_later_audio_has_an_audible_return_after_quiet_sections(self):
        import wave
        import numpy as np
        for song in SONGS:
            if song.groove not in DRIVE_GROOVES:
                continue
            with wave.open(str(content.content_path(song.stem+'.wav')),'rb') as stream:
                rate=stream.getframerate()
                samples=np.frombuffer(stream.readframes(stream.getnframes()),dtype='<i2').reshape(-1,2).astype(np.float32)
            rms={}
            for index,section in enumerate(song.sections):
                start=round((index*16+.25)*60/song.bpm*rate)
                end=round(((index+1)*16-.25)*60/song.bpm*rate)
                rms.setdefault(section,[]).append(float(np.sqrt(np.mean(samples[start:end]**2))))
            chorus=max(value for section in ('drop','peak','final') for value in rms.get(section,[]))
            quiet=min(value for section in ('intro','bridge') for value in rms.get(section,[]))
            self.assertGreater(chorus/quiet,1.3,song.stem+' lost its musical build and release')

    def test_track_writer_round_trip_includes_hold_and_i_metadata(self):
        for song in SONGS:
            expected = content.content_path(song.stem+'.asset').read_bytes()
            with tempfile.TemporaryDirectory() as temporary:
                folder=Path(temporary)
                with patch.object(writer,'content_path',side_effect=lambda name:folder/name):
                    writer.write_track(chart(song),stem=song.stem,display_name=song.title,bpm=song.bpm,
                                       stage_show=song.stem+'Show',description=song.description,
                                       secondary_notes=secondary_notes(song),hold_notes=hold_notes(song),key_roles=key_roles(song))
                    self.assertEqual((folder/(song.stem+'.asset')).read_bytes(),expected)

    def test_invalid_holds_are_rejected_before_any_write(self):
        for holds,secondary in (([(1,0,1)],()), ([(0,0,0)],()), ([(0,0,float('nan'))],()),
                                ([(0,0,1),(0,0,2)],()), ([(0,0,1)],[(0,0)])):
            with self.assertRaises(ValueError):writer.write_track([(0,0)],hold_notes=holds,secondary_notes=secondary)

    def test_actual_assets_audio_and_show_cues(self):
        content.validate_assets()

    def test_manifest_matches_the_authored_scores(self):
        self.assertEqual(json.loads(content.REPORT.read_text(encoding='utf-8')),[metrics(s) for s in SONGS])

    def test_audio_renderer_is_deterministic(self):
        song=SONGS[0]
        with tempfile.TemporaryDirectory() as temporary:
            path=Path(temporary)/'preview.wav'
            render_audio(song,path)
            self.assertEqual(hashlib.sha256(path.read_bytes()).digest(),hashlib.sha256(content.content_path(song.stem+'.wav').read_bytes()).digest())

    def test_save_id_and_static_selection_descriptions(self):
        scene=(content.ROOT/'Assets/Scenes/StageSelect.unity').read_text(encoding='utf-8')
        documents=re.findall(r'^--- !u!\d+ &\d+\n(?:(?!^--- !u!).)*',scene,re.M|re.S)
        for song in SONGS:
            identity=content.guid(content.content_relative(song.stem+'.asset'))
            star,=[b for b in documents if f'  track: {{fileID: 11400000, guid: {identity},' in b]
            self.assertIn(song.description,star)
        for level in LEVELS:
            system,=[b for b in documents if f'  level: {{fileID: 11400000, guid: {content.guid(level.path)},' in b]
            self.assertIn(level.description,system)
        catalog=content.content_path('StageCatalog.asset').read_text(encoding='utf-8')
        for chapter in (2,3):
            path=f'Assets/GameData/Chapters/Chapter{chapter}Galaxy.asset'
            self.assertEqual(catalog.count(content.guid(path)),1)
            text=(content.ROOT/path).read_text(encoding='utf-8')
            self.assertEqual(re.findall(r'^  - .*guid: ([0-9a-f]{32})',text,re.M),
                             [content.guid(level.path) for level in LEVELS if level.chapter==chapter])


if __name__ == '__main__':unittest.main()
