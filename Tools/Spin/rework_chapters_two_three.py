"""Rebuild the 24 distinct arrangements while keeping assets and save IDs stable.

python -B Tools/Spin/rework_chapters_two_three.py [--validate-only]
Never launches Unity. Selection objects remain statically authored in the scene.
"""

import argparse
import hashlib
import json
import re
import wave

import numpy as np

from asset_paths import content_path, content_relative
from chapter_arrangements import LEVELS, SONGS, chart, hold_notes, key_roles, metrics, score, secondary_notes, section_energy, validate_score
from chapter_arrangement_audio import render_audio
from generate_demo_content import RATE, ROOT, guid, write_track
from generate_stage_shows import BackdropStyle, Section, Show, write_stage_show


REPORT = ROOT / "Tools/Spin/ChapterArrangementMetrics.json"


def metadata_guid(relative):
    text = (ROOT / (relative + ".meta")).read_text(encoding="utf-8")
    match = re.search(r"^guid: ([0-9a-f]{32})$", text, re.M)
    if match is None: raise ValueError(f"Missing identity: {relative}")
    return match[1]


def write_data_asset(relative, body):
    path = ROOT / relative
    text = path.read_text(encoding="utf-8")
    header, separator, _ = text.partition("  m_EditorClassIdentifier:\n")
    if not separator: raise ValueError(f"Invalid data asset: {relative}")
    path.write_text(header + separator + body, encoding="utf-8")


def show_for(song):
    styles = {(2,1):BackdropStyle.ORBIT,(2,2):BackdropStyle.PRISM_CITY,(2,3):BackdropStyle.GRAVITY_DRIVE,
              (3,1):BackdropStyle.DAWN_NEBULA,(3,2):BackdropStyle.LUNAR_CURRENT,(3,3):BackdropStyle.PULSAR_RIFT}
    primary = (.18,.9,.48) if song.chapter == 2 else (.62,.52,1)
    secondary = (1,.3,.35) if song.chapter == 2 else (.98,.72,.4)
    cues = []
    for index,name in enumerate(song.sections):
        quiet = name in ("intro", "bridge", "break", "outro")
        energy = section_energy(song, name)
        cues.append(Section(index*4,name.upper(),energy,tunnel=.08 if quiet else .12*song.level,
                            rays=0 if quiet else .06*song.level,waves=.35,primary=primary,secondary=secondary,
                            corona=.3,brightness=.65 if quiet else .88,skyline=.5,prisms=.4,confetti=.12,
                            nebula=.6,aurora=.45,stardust=.3,accretion=.4,debris=.2,jets=.25))
    cues.append(Section(song.end_beat//4,"RESOLVE",0,primary=primary,secondary=secondary,brightness=.2))
    return Show(.45+song.level*.14,.22+song.level*.08,.25+song.level*.10,tuple(cues),style=styles[(song.chapter,song.level)])


def refresh_scene():
    path = ROOT / "Assets/Scenes/StageSelect.unity"
    raw = path.read_bytes()
    newline = "\r\n" if b"\r\n" in raw else "\n"
    scene = raw.decode("utf-8").replace("\r\n","\n")
    level_ids = {guid(level.path):level for level in LEVELS}
    track_ids = {guid(content_relative(song.stem+".asset")):song for song in SONGS}
    counts = [0,0]
    def update(match):
        block = match[0]
        binding = re.search(r"^  level: .*guid: ([0-9a-f]{32})",block,re.M)
        track = re.search(r"^  track: .*guid: ([0-9a-f]{32})",block,re.M)
        if binding and binding[1] in level_ids:
            block = re.sub(r"^  summary: .*",lambda _:"  summary: "+json.dumps(level_ids[binding[1]].description),block,flags=re.M)
            counts[0] += 1
        if track and track[1] in track_ids:
            block = re.sub(r"^  description: .*",lambda _:"  description: "+json.dumps(track_ids[track[1]].description),block,flags=re.M)
            counts[1] += 1
        return block
    updated = re.sub(r"^--- !u!\d+ &\d+\n(?:(?!^--- !u!).)*",update,scene,flags=re.M|re.S)
    if counts != [6,24]: raise ValueError(f"Missing static bindings: {counts}")
    path.write_bytes(updated.replace("\n",newline).encode("utf-8"))


def validate_audio(song, notes=None):
    path = content_path(song.stem+".wav")
    with wave.open(str(path),"rb") as stream:
        assert (stream.getnchannels(),stream.getsampwidth(),stream.getframerate()) == (2,2,RATE)
        assert abs(stream.getnframes()/RATE-song.duration) < 1/RATE
        pcm = np.frombuffer(stream.readframes(stream.getnframes()),dtype="<i2").reshape(-1,2).astype(np.float32)
    assert 1000 < np.abs(pcm).max() < 32767 and np.any(pcm[:,0] != pcm[:,1]), song.stem
    assert np.abs(pcm[-256:]).max() < 10, song.stem
    for note in score(song) if notes is None else notes:
        start = round(note.beat*60/song.bpm*RATE)
        assert np.sqrt(np.mean(pcm[start:start+round(.04*RATE)]**2)) > 100, (song.stem,note.beat)
    return hashlib.sha256(path.read_bytes()).hexdigest()


def validate_assets(songs=SONGS):
    validate_score(songs)
    hashes = []
    for song in songs:
        text = content_path(song.stem+".asset").read_text(encoding="utf-8")
        matches = re.findall(r"  - beat: ([\d.]+)\n    lane: (\d+)\n((?:    [^\n]+\n)*)",text)
        assert [(float(b),int(l)) for b,l,_ in matches] == chart(song), song.stem
        assert f"  bpm: {song.bpm}\n" in text and song.description in text
        assert "  progressId: "+guid(content_relative(song.stem+".asset")) in text
        for (_,_,fields),note in zip(matches,score(song)):
            data = dict(re.findall(r"^    (\w+): ([\d.]+)$",fields,re.M))
            assert int(data.get("kind",0)) == bool(note.duration)
            assert float(data.get("durationBeats",0)) == note.duration
            assert int(data.get("keyRole",0)) == (note.key == "I")
        for field,suffix in (("music",".wav"),("stageShow","Show.asset")):
            relative = content_relative(song.stem+suffix)
            assert metadata_guid(relative) == guid(relative)
            assert re.search(rf"^  {field}: .*guid: {guid(relative)},",text,re.M)
        assert metadata_guid(content_relative(song.stem+".asset")) == guid(content_relative(song.stem+".asset"))
        show = content_path(song.stem+"Show.asset").read_text(encoding="utf-8")
        assert [float(n) for n in re.findall(r"^  - beat: ([\d.]+)",show,re.M)] == [s.bar*4 for s in show_for(song).sections]
        hashes.append(validate_audio(song))
        print(f"verified {song.chapter}-{song.level}-{song.index}: {song.title}",flush=True)
    assert len(hashes) == len(set(hashes)), "Duplicate audio"
    for level in LEVELS:
        text = (ROOT/level.path).read_text(encoding="utf-8")
        assert level.description in text
        assert re.findall(r"^  - .*guid: ([0-9a-f]{32})",text,re.M) == [guid(content_relative(s.stem+".asset")) for s in level.stages]


def build(chapter=None, level_number=None):
    songs = tuple(s for s in SONGS if (chapter is None or s.chapter == chapter) and (level_number is None or s.level == level_number))
    validate_score(songs)
    for song in songs:
        for suffix in (".asset",".wav","Show.asset"):
            relative = content_relative(song.stem+suffix)
            if metadata_guid(relative) != guid(relative): raise ValueError(f"Changed identity: {relative}")
    for song in songs:
        print(f"arranging {song.chapter}-{song.level}-{song.index}: {song.title} / {song.bpm} BPM / {song.groove}",flush=True)
        render_audio(song,content_path(song.stem+".wav"))
        show = write_stage_show(song.stem,show_for(song))
        write_track(chart(song),stem=song.stem,display_name=song.title,bpm=song.bpm,stage_show=show,
                    description=song.description,secondary_notes=secondary_notes(song),hold_notes=hold_notes(song),key_roles=key_roles(song))
    for level in LEVELS:
        tracks = "".join(f"  - {{fileID: 11400000, guid: {guid(content_relative(s.stem+'.asset'))}, type: 2}}\n" for s in level.stages)
        write_data_asset(level.path,f"  number: {level.number}\n  displayName: {level.title}\n  description: {json.dumps(level.description)}\n  tracks:\n"+tracks)
    descriptions = {2:"Learn I accents, then build into energetic relays, chord hits and two-drop finales. F/J stay in the lead.",
                    3:"Grow from short holds into driving choruses with J sustains, I answers and main-key chord resolutions."}
    for number,description in descriptions.items():
        path = ROOT/f"Assets/GameData/Chapters/Chapter{number}Galaxy.asset"
        text = path.read_text(encoding="utf-8")
        path.write_text(re.sub(r"^  description: .*",lambda _:"  description: "+json.dumps(description),text,flags=re.M),encoding="utf-8")
    refresh_scene()
    REPORT.write_text(json.dumps([metrics(s) for s in SONGS],indent=2)+"\n",encoding="utf-8")
    validate_assets(songs)


def main(chapter=None,level_number=None):
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--validate-only",action="store_true")
    args = parser.parse_args()
    if args.validate_only:
        validate_assets(tuple(s for s in SONGS if (chapter is None or s.chapter == chapter) and (level_number is None or s.level == level_number)))
    else: build(chapter,level_number)


if __name__ == "__main__": main()
