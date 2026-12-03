"""Current fixed-orbit gameplay and the five-level Chapter 2 content contracts."""

from collections import Counter
from pathlib import Path
import json
import re
import tempfile
import unittest
import wave
from unittest.mock import patch

import numpy as np

from asset_paths import content_path, content_relative
from chapter_two_campaign import CHAPTER, LEVELS, SONGS, expected_notes, metrics, score, validate
from fixed_orbit_content import ROOT, chapter_one_stems, migrate_track, normalize_orbits, read_notes
from generate_demo_content import guid
import generate_demo_content as writer
from rework_chapters_two_three import metadata_guid, validate_audio


class FixedOrbitTests(unittest.TestCase):
    def test_legacy_migration_groups_keys_by_hand_and_preserves_holds(self):
        original = """  progressId: keep-this-id
  lanes:
  - id: ring-1
    defaultKey: F
    radius: 0.48
  - id: ring-2
    defaultKey: J
    radius: 0.8
  notes:
  - beat: 0
    lane: 0
    kind: 1
    durationBeats: 2
  - beat: 1
    lane: 0
    keyRole: 1
  - beat: 2
    lane: 1
    kind: 2
  - beat: 3
    lane: 1
    keyRole: 1
"""
        converted = migrate_track(original)
        self.assertEqual(read_notes(converted), [(0,0,0,1,2),(1,0,1,0,0),(2,1,0,0,0),(3,1,1,0,0)])
        self.assertIn("keep-this-id", converted)
        self.assertNotIn("keyRole", converted)
        self.assertEqual(migrate_track(converted), converted)
        with self.assertRaises(ValueError):
            migrate_track(original.replace("    durationBeats: 2\n", ""))

    def test_writer_cannot_reintroduce_flick_or_role_metadata(self):
        with tempfile.TemporaryDirectory() as temporary:
            folder = Path(temporary)
            with patch.object(writer,"content_path",side_effect=lambda name:folder/name):
                writer.write_track([(0,0),(1,1),(2,0),(3,1)],key_roles=[0,0,1,1],flick_notes=[(1,1)],hold_notes=[(0,0,1)])
            text=(folder/'NeonOrbit.asset').read_text(encoding='utf-8')
        self.assertEqual(read_notes(text),[(0,0,0,1,1),(1,1,0,0,0),(2,0,1,0,0),(3,1,1,0,0)])
        self.assertNotIn('keyRole:',text)
        self.assertNotIn('kind: 2',text)

    def test_all_authored_tracks_have_fixed_labels_and_no_flicks(self):
        for path in (ROOT/'Assets/GameData/Tracks').glob('*.asset'):
            text=path.read_text(encoding='utf-8')
            self.assertNotIn('keyRole:',text,path.name)
            self.assertNotIn('kind: 2',text,path.name)
            self.assertEqual(re.findall(r'^    firstKey: (\w+)',text,re.M),['F','J'])
            self.assertEqual(re.findall(r'^    secondKey: (\w+)',text,re.M),['E','I'])
            colors = re.findall(r'^    color: \{r: ([\d.]+), g: ([\d.]+), b: ([\d.]+), a: ([\d.]+)\}',text,re.M)
            self.assertEqual([tuple(map(float,c)) for c in colors],[(.38,.68,1,1),(.95,.73,.38,1)])
            self.assertTrue(all(lane in (0,1) and key in (0,1) and kind in (0,1) for _,lane,key,kind,_ in read_notes(text)))
            targets = [(beat, lane) for beat, lane, _, _, _ in read_notes(text)]
            self.assertEqual(len(targets),len(set(targets)),path.name+' hides simultaneous notes on one circle')

    def test_campaign_writer_matches_rearranged_orbits(self):
        with tempfile.TemporaryDirectory() as temporary:
            folder = Path(temporary)
            with patch.object(writer, 'content_path', side_effect=lambda name: folder / name):
                for song in SONGS:
                    notes = score(song)
                    writer.write_track([(n.beat, int(n.key in 'JI')) for n in notes], stem=song.stem,
                        key_roles=[int(n.key in 'EI') for n in notes],
                        hold_notes=[(n.beat, int(n.key in 'JI'), n.duration) for n in notes if n.duration])
                    self.assertEqual(read_notes((folder / (song.stem + '.asset')).read_text(encoding='utf-8')),
                                     expected_notes(song), song.stem)

    def test_chapter_one_restores_both_orbits_without_changing_authored_beats(self):
        stems=chapter_one_stems()
        self.assertEqual(len(stems),26)
        for stem in stems:
            notes=read_notes(content_path(stem+'.asset').read_text(encoding='utf-8'))
            self.assertEqual({lane for _,lane,_,_,_ in notes},{0,1},stem)
            counts=Counter(lane for _,lane,_,_,_ in notes)
            self.assertGreaterEqual(min(counts.values())/len(notes),.2,stem)

    def test_previous_fixed_pairs_migrate_by_physical_key_and_remain_idempotent(self):
        source = """  progressId: keep-this-id
  bpm: 148
  lanes:
  - id: ring-1
    firstKey: F
    secondKey: J
    radius: 0.48
  - id: ring-2
    firstKey: E
    secondKey: I
    radius: 0.8
  notes:
  - beat: 0
    lane: 0
    key: 0
    kind: 1
    durationBeats: 2
  - beat: 1
    lane: 0
    key: 1
  - beat: 2
    lane: 1
    key: 0
  - beat: 3
    lane: 1
    key: 1
"""
        converted = migrate_track(source)
        self.assertEqual(read_notes(converted), [(0,0,0,1,2),(1,1,0,0,0),(2,0,1,0,0),(3,1,1,0,0)])
        self.assertIn('  progressId: keep-this-id\n  bpm: 148\n', converted)
        self.assertEqual(migrate_track(converted), converted)
        with self.assertRaises(ValueError):
            migrate_track(source.replace('firstKey: F', 'firstKey: D'))

    def test_normalization_makes_chords_visible_and_preserves_held_orbit(self):
        notes=[(0,0,0,1,2),(0,0,1,0,0),(1,1,0,0,0),(2,1,0,0,0),(2,1,1,0,0)]
        expected=[(0,0,0,1,2),(0,1,1,0,0),(1,1,0,0,0),(2,1,0,0,0),(2,0,1,0,0)]
        self.assertEqual(normalize_orbits(notes),expected)
        self.assertEqual(normalize_orbits(expected),expected)
        with self.assertRaises(ValueError):
            normalize_orbits([(0,0,0,0,0)]*3)

    def test_chapter_two_has_five_levels_and_only_active_campaigns_are_registered(self):
        catalog=content_path('StageCatalog.asset').read_text(encoding='utf-8')
        self.assertEqual(re.findall(r'^  - .*guid: (\w+)',catalog,re.M),[
            metadata_guid('Assets/GameData/Chapters/Chapter1Galaxy.asset'),metadata_guid(str(CHAPTER.relative_to(ROOT)))])
        chapter=CHAPTER.read_text(encoding='utf-8')
        self.assertIn('  number: 2\n',chapter)
        self.assertEqual(re.findall(r'^  - .*guid: (\w+)',chapter,re.M),[guid(path) for path,_,_ in LEVELS])
        for number,(path,_,_) in enumerate(LEVELS,1):
            text=(ROOT/path).read_text(encoding='utf-8')
            self.assertIn(f'  number: {number}\n',text)
            self.assertEqual(re.findall(r'^  - .*guid: (\w+)',text,re.M),[
                guid(content_relative(s.stem+'.asset')) for s in SONGS if s.level==number])

    def test_late_charts_add_a_small_input_increase_and_keep_holds_separate(self):
        validate()
        values=[metrics(s) for s in SONGS[12:]]
        previous_counts=(94,94,108,126,112,112,130,198)
        self.assertTrue(all(a['difficulty']<b['difficulty'] for a,b in zip(values,values[1:])))
        for index,song in enumerate(SONGS[12:]):
            notes=score(song)
            self.assertGreater(len(notes),previous_counts[index])
            self.assertLessEqual(len(notes),previous_counts[index]*1.1)
            old_seconds=(song.end_beat+4)*60/(song.bpm-4)
            density_ratio=values[index]['presses_per_second']/(previous_counts[index]/old_seconds)
            self.assertGreater(density_ratio,1.04)
            self.assertLess(density_ratio,1.1)
            self.assertLessEqual(values[index]['peak_1s'],5)
            self.assertEqual({n.key for n in notes},set('FEJI'))
            self.assertLessEqual(max(Counter(n.beat for n in notes).values()),2)
            self.assertLessEqual(sum(bool(n.duration) for n in notes),4)
            self.assertTrue(any(h.duration and h.beat<n.beat<h.beat+h.duration and (n.key in 'JI')!=(h.key in 'JI')
                                for h in notes for n in notes))
            for hold in (n for n in notes if n.duration):
                self.assertEqual(hold.duration,1.5)
                replies=[n for n in notes if hold.beat<n.beat<hold.beat+hold.duration]
                self.assertEqual(len(replies),1)
                self.assertNotEqual(replies[0].key in 'JI',hold.key in 'JI')
                self.assertFalse(any(n.beat==hold.beat and n!=hold for n in notes))
            self.assertEqual(read_notes(content_path(song.stem+'.asset').read_text(encoding='utf-8')),expected_notes(song))

    def test_late_music_has_distinct_major_hooks_and_stays_on_the_same_timeline(self):
        from chapter_two_campaign import AUTHORED
        self.assertEqual(len({(s.root,s.motif) for s in SONGS[12:]}),8)
        self.assertEqual({s.groove for s in SONGS[12:]},{'drive_disco','drive_funk'})
        self.assertGreaterEqual(len({s.voice for s in SONGS[12:]}),3)
        for song,(original,_) in zip(SONGS[12:],AUTHORED[12:]):
            self.assertEqual(song.mode,'major')
            self.assertEqual(song.bpm,original.bpm+4)
            self.assertEqual(song.sections,original.sections)
            track=content_path(song.stem+'.asset').read_text(encoding='utf-8')
            self.assertIn(f'  bpm: {song.bpm}\n',track)
            notes=score(song)
            self.assertTrue(all(0<=n.beat<n.beat+max(n.duration,.001)<song.end_beat for n in notes))
            self.assertTrue(all(48<=n.midi<=96 for n in notes))

    def test_clav_voice_is_finite_bounded_and_has_a_percussive_decay(self):
        from chapter_arrangement_audio import RATE, voice
        for midi in (48,72,92):
            for sustain in (False,True):
                sound=voice(midi,.4,'clav',sustain)
                self.assertEqual(len(sound),round(.4*RATE))
                self.assertTrue(np.isfinite(sound).all())
                self.assertLessEqual(float(np.abs(sound).max()),.800001)
                self.assertGreater(float(np.abs(sound).max()),.1)
                attack=float(np.sqrt(np.mean(sound[round(.01*RATE):round(.08*RATE)]**2)))
                tail=float(np.sqrt(np.mean(sound[round(.28*RATE):round(.36*RATE)]**2)))
                self.assertLess(tail,attack)

    def test_rebuilt_late_audio_matches_notes_and_has_a_clear_chorus_lift(self):
        hashes=set()
        for song in SONGS[12:]:
            hashes.add(validate_audio(song,score(song)))
            with wave.open(str(content_path(song.stem+'.wav')),'rb') as stream:
                rate=stream.getframerate()
                pcm=np.frombuffer(stream.readframes(stream.getnframes()),dtype='<i2').reshape(-1,2).astype(np.float32)
            levels={}
            for part,section in enumerate(song.sections):
                start=round((part*16+1)*60/song.bpm*rate)
                end=round(((part+1)*16-1)*60/song.bpm*rate)
                levels.setdefault(section,[]).append(float(np.sqrt(np.mean(pcm[start:end]**2))))
            quiet=min(value for section in ('intro','bridge') for value in levels.get(section,[]))
            chorus=max(value for section in ('drop','peak','final') for value in levels.get(section,[]))
            self.assertGreater(chorus/quiet,1.3,song.stem)
        self.assertEqual(len(hashes),8)

    def test_audio_duration_sync_identity_and_pulsar_art_are_preserved(self):
        for song in SONGS:
            track=content_path(song.stem+'.asset').read_text(encoding='utf-8')
            self.assertIn('  progressId: '+guid(content_relative(song.stem+'.asset')),track)
            for field,suffix in (('music','.wav'),('stageShow','Show.asset')):
                self.assertEqual(re.search(rf'^  {field}: .*guid: (\w+)',track,re.M)[1],metadata_guid(content_relative(song.stem+suffix)))
            validate_audio(song,score(song))
            if song.level==5:
                self.assertIn('  style: 5\n',content_path(song.stem+'Show.asset').read_text(encoding='utf-8'))
        for song in SONGS[12:]:
            with wave.open(str(content_path(song.stem+'.wav')),'rb') as stream:
                rate=stream.getframerate()
                pcm=np.frombuffer(stream.readframes(stream.getnframes()),dtype='<i2').reshape(-1,2).astype(np.float32)
            levels={}
            for part,name in enumerate(song.sections):
                start=round((part*16+.25)*60/song.bpm*rate)
                end=round(((part+1)*16-.25)*60/song.bpm*rate)
                levels.setdefault(name,[]).append(float(np.sqrt(np.mean(pcm[start:end]**2))))
            quiet=min(v for name in ('intro','bridge') for v in levels.get(name,[]))
            loud=max(v for name in ('drop','peak','final') for v in levels.get(name,[]))
            self.assertGreater(loud/quiet,1.3,song.stem)


if __name__=='__main__':
    unittest.main()
