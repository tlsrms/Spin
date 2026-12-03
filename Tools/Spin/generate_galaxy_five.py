"""Build the five-level final chapter and move 1-6's illustration into 5-5.

python -B Tools/Spin/generate_galaxy_five.py [--validate-only]
Only Chapter 5 content and the requested catalog/selection changes are written.
No Unity process is launched. Original 1-6 music and art assets are retained.
"""

import argparse
import json
import re

from asset_paths import content_path, content_relative
from chapter_arrangement_audio import render_audio
from chapter_arrangements import section_energy
from galaxy_five_score import LEVELS, SONGS, chart, key_roles, metrics, score, stages, track_arguments, validate_score
from galaxy_five_selection import install_selection, level_path, validate_selection
from generate_demo_content import ROOT, guid, write_audio_meta, write_track
from generate_galaxy_four import references, write_data_asset
from generate_stage_shows import BackdropStyle, Section, Show, write_stage_show
from rework_chapters_two_three import metadata_guid, validate_audio


CHAPTER_PATH = 'Assets/GameData/Chapters/Chapter5Galaxy.asset'
REPORT = ROOT / 'Tools/Spin/Galaxy5Metrics.json'


def show_for(song):
    styles = {1: BackdropStyle.DAWN_NEBULA, 2: BackdropStyle.PRISM_CITY,
              3: BackdropStyle.LUNAR_CURRENT, 4: BackdropStyle.GRAVITY_DRIVE, 5: BackdropStyle.PULSAR_RIFT}
    cues = []
    for part, name in enumerate(song.sections):
        energy = section_energy(song, name)
        quiet = name in ('intro', 'bridge', 'break', 'outro')
        # Keep 1-6's ice/violet/pink palette and pulsar shell lighting in the final system.
        primary = (.70, .88, 1.) if quiet else (.61, .39, 1.) if song.level == 5 else (.18, .90, .48)
        secondary = (.61, .39, 1.) if quiet else (1., .38, .68) if song.level == 5 else (1., .73, .38)
        cues.append(Section(part * 4, name.upper(), energy, primary=primary, secondary=secondary,
                            waves=.3 if quiet else .48 + energy * .25, rays=0 if quiet else energy * .75,
                            corona=.18 + energy * .64, brightness=.32 + energy * .6,
                            nebula=.35 + energy * .4, aurora=.25 + energy * .45,
                            stardust=.2 + energy * .4, skyline=.3 + energy * .5,
                            prisms=.2 + energy * .5, confetti=0 if quiet else energy * .3,
                            accretion=.2 + energy * .65, debris=.1 + energy * .5,
                            jets=0 if quiet else max(0, energy - .35), blend_beats=.5 if quiet else -1))
    cues.append(Section(song.end_beat // 4, 'RESOLVE', 0, primary=(.7, .88, 1.),
                        secondary=(.61, .39, 1.), brightness=.15))
    return Show(.92, .76, .68, tuple(cues), style=styles[song.level])


def register_chapter():
    path = content_path('StageCatalog.asset')
    original = path.read_bytes()
    text = original.decode('utf-8')
    identity = guid(CHAPTER_PATH)
    count = len(re.findall(rf'^  - .*guid: {identity},', text, re.M))
    if count > 1:
        raise ValueError('Chapter 5 is registered more than once')
    if count:
        return
    newline = '\r\n' if b'\r\n' in original else '\n'
    updated, count = re.subn(r'(^  chapters:\r?\n(?:  - [^\r\n]+\r?\n)*)',
        lambda m: m[1] + references((CHAPTER_PATH,)).replace('\n', newline), text, flags=re.M)
    if count != 1:
        raise ValueError('Missing chapter catalog array')
    if path.read_bytes() != original:
        raise ValueError('Catalog changed during registration')
    path.write_bytes(updated.encode('utf-8'))


def retire_level_six():
    path = ROOT / 'Assets/GameData/Chapters/Chapter1Galaxy.asset'
    original = path.read_bytes()
    text = original.decode('utf-8')
    identity = guid('Assets/GameData/Levels/Level6.asset')
    text, count = re.subn(rf'^  - .*guid: {identity},[^\r\n]*\r?\n', '', text, flags=re.M)
    if count > 1:
        raise ValueError('Level 1-6 was registered more than once')
    if not count:
        return
    text = text.replace('through six star systems', 'through five star systems')
    if path.read_bytes() != original:
        raise ValueError('Chapter 1 changed while removing 1-6')
    path.write_bytes(text.encode('utf-8'))


def validate_assets():
    validate_score()
    hashes = []
    for song in SONGS:
        text = content_path(song.stem + '.asset').read_text(encoding='utf-8')
        matches = re.findall(r'  - beat: ([\d.]+)\n    lane: (\d+)\n((?:    [^\n]+\n)*)', text)
        assert [(float(b), int(l)) for b, l, _ in matches] == chart(song), song.stem
        for (_, _, fields), note, role in zip(matches, score(song), key_roles(song)):
            data = dict(re.findall(r'^    (\w+): ([\d.]+)$', fields, re.M))
            assert int(data.get('kind', 0)) == (2 if note.flick else 1 if note.duration else 0)
            assert int(data.get('keyRole', 0)) == role
            assert float(data.get('durationBeats', 0)) == note.duration
        for field, value in (('bpm', song.bpm), ('firstBeatOffset', 0), ('beatsPerRevolution', 4),
                             ('countInBeats', 4)):
            assert f'  {field}: {value}\n' in text, song.stem
        assert song.description in text
        assert f"  progressId: {guid(content_relative(song.stem + '.asset'))}\n" in text
        assert metadata_guid(content_relative(song.stem + '.asset')) == guid(content_relative(song.stem + '.asset'))
        for field, suffix in (('music', '.wav'), ('stageShow', 'Show.asset')):
            relative = content_relative(song.stem + suffix)
            assert metadata_guid(relative) == guid(relative)
            assert re.search(rf'^  {field}: .*guid: {guid(relative)},', text, re.M)
        show = content_path(song.stem + 'Show.asset').read_text(encoding='utf-8')
        assert f'  style: {int(show_for(song).style)}\n' in show
        assert [float(b) for b in re.findall(r'^  - beat: ([\d.]+)', show, re.M)] == [c.bar * 4 for c in show_for(song).sections]
        hashes.append(validate_audio(song, score(song)))
        print(f'verified 5-{song.level}-{song.index}: {song.title}', flush=True)
    assert len(set(hashes)) == len(SONGS), 'Duplicate music'
    for level in LEVELS:
        text = (ROOT / level_path(level.number)).read_text(encoding='utf-8')
        assert level.title in text and level.description in text
        assert re.findall(r'^  - .*guid: ([0-9a-f]{32})', text, re.M) == [
            guid(content_relative(song.stem + '.asset')) for song in stages(level)]
    chapter = (ROOT / CHAPTER_PATH).read_text(encoding='utf-8')
    assert re.findall(r'^  - .*guid: ([0-9a-f]{32})', chapter, re.M) == [guid(level_path(l.number)) for l in LEVELS]
    catalog = content_path('StageCatalog.asset').read_text(encoding='utf-8')
    assert len(re.findall(rf'^  - .*guid: {guid(CHAPTER_PATH)},', catalog, re.M)) == 1
    first = (ROOT / 'Assets/GameData/Chapters/Chapter1Galaxy.asset').read_text(encoding='utf-8')
    assert guid('Assets/GameData/Levels/Level6.asset') not in first
    assert len(re.findall(r'^  - .*guid:', first, re.M)) == 5
    assert json.loads(REPORT.read_text(encoding='utf-8')) == [metrics(s) for s in SONGS]
    validate_selection()


def build():
    validate_score()
    for song in SONGS:
        for suffix in ('.asset', '.wav', 'Show.asset'):
            relative = content_relative(song.stem + suffix)
            if (ROOT / (relative + '.meta')).exists():
                if metadata_guid(relative) != guid(relative):
                    raise ValueError(f'Changed asset identity: {relative}')
            elif (ROOT / relative).exists():
                raise ValueError(f'Refusing to overwrite an asset without metadata: {relative}')
    for song in SONGS:
        print(f'Building 5-{song.level}-{song.index} {song.title}', flush=True)
        render_audio(song, content_path(song.stem + '.wav'), score(song))
        write_audio_meta(content_relative(song.stem + '.wav'))
        show = write_stage_show(song.stem, show_for(song))
        write_track(chart(song), stem=song.stem, display_name=song.title, bpm=song.bpm,
                    stage_show=show, description=song.description, **track_arguments(song))
    for level in LEVELS:
        body = f'  number: {level.number}\n  displayName: {level.title}\n  description: {json.dumps(level.description)}\n  tracks:\n'
        body += references(content_relative(song.stem + '.asset') for song in stages(level))
        write_data_asset(level_path(level.number), 'Assets/Scripts/Data/SpinLevel.cs', body)
    body = '  number: 5\n  displayName: EMERALD REUNION\n'
    body += '  description: "Learn E, unite both orbit pairs and finish the journey inside the violet pulsar."\n'
    body += '  primary: {r: 0.18, g: 0.90, b: 0.48, a: 1}\n  secondary: {r: 0.61, g: 0.39, b: 1, a: 1}\n  levels:\n'
    body += references(level_path(level.number) for level in LEVELS)
    write_data_asset(CHAPTER_PATH, 'Assets/Scripts/Data/SpinChapter.cs', body)
    install_selection()
    retire_level_six()
    register_chapter()
    REPORT.write_text(json.dumps([metrics(s) for s in SONGS], indent=2) + '\n', encoding='utf-8')
    validate_assets()


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--validate-only', action='store_true')
    args = parser.parse_args()
    validate_assets() if args.validate_only else build()
