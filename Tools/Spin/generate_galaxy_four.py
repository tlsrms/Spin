"""Build Chapter 4's music, flick charts, shows and static selection bindings.

python -B Tools/Spin/generate_galaxy_four.py [--validate-only]
Only Chapter 4 content and its catalog/selection entries are written. Never runs Unity.
"""

import argparse
import json
import re

from asset_paths import content_path, content_relative
from chapter_arrangement_audio import render_audio
from chapter_arrangements import KEY_LANES, section_energy
from generate_demo_content import ROOT, guid, write_audio_meta, write_track
from generate_stage_shows import BackdropStyle, Section, Show, write_stage_show
from galaxy_four_score import LEVELS, SONGS, chart, metrics, score, validate_score
from galaxy_four_selection import install_selection, level_path, validate_selection
from rework_chapters_two_three import metadata_guid, validate_audio

CHAPTER_PATH = "Assets/GameData/Chapters/Chapter4Galaxy.asset"
REPORT = ROOT / "Tools/Spin/Galaxy4Metrics.json"


def write_data_asset(relative, script, body):
    path = ROOT / relative
    meta = ROOT / (relative + ".meta")
    if meta.exists() and metadata_guid(relative) != guid(relative):
        raise ValueError(f"Changed asset identity: {relative}")
    path.write_text(f"""%YAML 1.1
%TAG !u! tag:unity3d.com,2011:
--- !u!114 &11400000
MonoBehaviour:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {{fileID: 0}}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {{fileID: 11500000, guid: {metadata_guid(script)}, type: 3}}
  m_Name: {path.stem}
  m_EditorClassIdentifier:
{body}""", encoding="utf-8")
    if not meta.exists():
        meta.write_text(f"""fileFormatVersion: 2
guid: {guid(relative)}
NativeFormatImporter:
  externalObjects: {{}}
  mainObjectFileID: 11400000
  userData:
  assetBundleName:
  assetBundleVariant:
""", encoding="utf-8")


def references(paths):
    return "".join(f"  - {{fileID: 11400000, guid: {guid(path)}, type: 2}}\n" for path in paths)


def show_for(song):
    primary, secondary = (.22, .82, .73), (1., .42, .25)
    cues = []
    for part, name in enumerate(song.sections):
        energy = section_energy(song, name)
        cues.append(Section(part * 4, name.upper(), energy, primary=primary, secondary=secondary,
                            brightness=.35 + energy * .55, accretion=.2 + energy * .65,
                            debris=.1 + energy * .65, jets=max(0, energy - .35),
                            blend_beats=.5 if name in ("bridge", "outro") else -1))
    cues.append(Section(song.end_beat // 4, "RESOLVE", 0, primary=primary, secondary=secondary, brightness=.15))
    return Show(.8, .5 + song.level * .1, .45 + song.level * .1, tuple(cues), style=BackdropStyle.GRAVITY_DRIVE)


def validate_assets():
    validate_score()
    hashes = []
    for song in SONGS:
        text = content_path(song.stem + ".asset").read_text(encoding="utf-8")
        matches = re.findall(r"  - beat: ([\d.]+)\n    lane: (\d+)\n((?:    [^\n]+\n)*)", text)
        assert [(float(b), int(l)) for b, l, _ in matches] == chart(song), song.stem
        for (_, _, fields), note in zip(matches, score(song)):
            data = dict(re.findall(r"^    (\w+): ([\d.]+)$", fields, re.M))
            assert int(data.get("kind", 0)) == (2 if note.flick else 1 if note.duration else 0)
            assert int(data.get("keyRole", 0)) == int(note.key == "I")
            assert float(data.get("durationBeats", 0)) == note.duration
        assert f"  bpm: {song.bpm}\n" in text and song.description in text
        assert f"  progressId: {guid(content_relative(song.stem + '.asset'))}\n" in text
        for field, suffix in (("music", ".wav"), ("stageShow", "Show.asset")):
            relative = content_relative(song.stem + suffix)
            assert metadata_guid(relative) == guid(relative)
            assert re.search(rf"^  {field}: .*guid: {guid(relative)},", text, re.M)
        assert metadata_guid(content_relative(song.stem + ".asset")) == guid(content_relative(song.stem + ".asset"))
        show = content_path(song.stem + "Show.asset").read_text(encoding="utf-8")
        assert [float(b) for b in re.findall(r"^  - beat: ([\d.]+)", show, re.M)] == [c.bar * 4 for c in show_for(song).sections]
        hashes.append(validate_audio(song, score(song)))
        print(json.dumps(metrics(song)), flush=True)
    assert len(hashes) == len(set(hashes)), "Duplicate audio"
    for number, title, description in LEVELS:
        text = (ROOT / level_path(number)).read_text(encoding="utf-8")
        assert title in text and description in text
        assert re.findall(r"^  - .*guid: ([0-9a-f]{32})", text, re.M) == [
            guid(content_relative(s.stem + ".asset")) for s in SONGS if s.level == number]
    chapter = (ROOT / CHAPTER_PATH).read_text(encoding="utf-8")
    assert re.findall(r"^  - .*guid: ([0-9a-f]{32})", chapter, re.M) == [guid(level_path(n)) for n, _, _ in LEVELS]
    catalog = content_path("StageCatalog.asset").read_text(encoding="utf-8")
    assert len(re.findall(rf"^  - .*guid: {guid(CHAPTER_PATH)},", catalog, re.M)) == 1
    assert json.loads(REPORT.read_text(encoding="utf-8")) == [metrics(song) for song in SONGS]
    validate_selection()


def build():
    validate_score()
    for song in SONGS:
        for suffix in (".asset", ".wav", "Show.asset"):
            relative = content_relative(song.stem + suffix)
            if (ROOT / (relative + ".meta")).exists() and metadata_guid(relative) != guid(relative):
                raise ValueError(f"Changed asset identity: {relative}")
    for song in SONGS:
        print(f"Building 4-{song.level}-{song.index} {song.title}", flush=True)
        notes = score(song)
        render_audio(song, content_path(song.stem + ".wav"), notes)
        write_audio_meta(content_relative(song.stem + ".wav"))
        show = write_stage_show(song.stem, show_for(song))
        write_track(chart(song), stem=song.stem, display_name=song.title, bpm=song.bpm,
                    stage_show=show, description=song.description,
                    key_roles=[int(n.key == "I") for n in notes],
                    hold_notes=[(n.beat, KEY_LANES[n.key], n.duration) for n in notes if n.duration],
                    flick_notes=[(n.beat, 1) for n in notes if n.flick])
    for number, title, description in LEVELS:
        body = f"  number: {number}\n  displayName: {title}\n  description: {json.dumps(description)}\n  tracks:\n"
        body += references(content_relative(song.stem + ".asset") for song in SONGS if song.level == number)
        write_data_asset(level_path(number), "Assets/Scripts/Data/SpinLevel.cs", body)
    body = "  number: 4\n  displayName: POLARIS RALLY\n"
    body += '  description: "Learn J/I flicks, sustain the switched primary, then race through driving chorus relays. E arrives in Chapter 5."\n'
    body += "  primary: {r: 0.22, g: 0.82, b: 0.73, a: 1}\n  secondary: {r: 1, g: 0.42, b: 0.25, a: 1}\n  levels:\n"
    body += references(level_path(number) for number, _, _ in LEVELS)
    write_data_asset(CHAPTER_PATH, "Assets/Scripts/Data/SpinChapter.cs", body)
    install_selection()
    catalog_path = content_path("StageCatalog.asset")
    original = catalog_path.read_bytes()
    if guid(CHAPTER_PATH).encode() not in original:
        newline = "\r\n" if b"\r\n" in original else "\n"
        text = original.decode("utf-8")
        updated, count = re.subn(r"(^  chapters:\r?\n(?:  - [^\r\n]+\r?\n)*)",
                                 lambda m: m[1] + references((CHAPTER_PATH,)).replace("\n", newline), text, flags=re.M)
        if count != 1:
            raise ValueError("Missing catalog chapter array")
        catalog_path.write_bytes(updated.encode("utf-8"))
    REPORT.write_text(json.dumps([metrics(song) for song in SONGS], indent=2) + "\n", encoding="utf-8")
    validate_assets()


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--validate-only", action="store_true")
    args = parser.parse_args()
    validate_assets() if args.validate_only else build()
