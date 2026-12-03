"""Five-level hold campaign on fixed F/E inner and J/I outer orbits.

Reuse the former Chapter 3 and rebuild the last eight songs as lighter dance charts.
Keep stage-show references and progress IDs. Historical generators remain archive tools.
"""

from dataclasses import replace
from functools import lru_cache
from pathlib import Path
import json
import re

from asset_paths import content_path, content_relative
from chapter_arrangements import Note, SONGS as ARRANGEMENTS, score as arrangement_score, peak_rate, pitch
from galaxy_four_score import SONGS as FOUR, score as four_score
from generate_demo_content import ROOT, guid, write_track
from fixed_orbit_content import migrate_tracks, normalize_orbits, read_notes, rewrite_notes

CHAPTER = ROOT / "Assets/GameData/Chapters/Chapter3Galaxy.asset"
REPORT = ROOT / "Tools/Spin/ChapterTwoCampaignMetrics.json"
AUTHORED = tuple((s, arrangement_score) for s in ARRANGEMENTS if s.chapter == 3) + tuple((s, four_score) for s in FOUR[4:])
LATE_MUSIC = (
    dict(bpm=132, root=60, mode="major", chords=(0,4,5,3), motif=(0,2,4,2,1,2,4,0), groove="drive_disco", voice="clav"),
    dict(bpm=136, root=62, mode="major", chords=(0,3,4,0), motif=(4,4,2,0,1,2,1,0), groove="drive_funk", voice="guitar"),
    dict(bpm=140, root=65, mode="major", chords=(5,3,0,4), motif=(0,0,2,4,5,4,2,1), groove="drive_disco", voice="rhodes"),
    dict(bpm=142, root=67, mode="major", chords=(0,4,3,4), motif=(2,4,5,4,2,1,2,0), groove="drive_funk", voice="clav"),
    dict(bpm=144, root=57, mode="major", chords=(0,3,1,4), motif=(0,2,1,0,4,2,1,2), groove="drive_disco", voice="guitar"),
    dict(bpm=148, root=59, mode="major", chords=(0,5,3,4), motif=(0,4,2,4,5,4,1,0), groove="drive_funk", voice="piano"),
    dict(bpm=150, root=62, mode="major", chords=(0,3,5,4), motif=(4,2,0,2,3,2,1,0), groove="drive_disco", voice="clav"),
    dict(bpm=152, root=60, mode="major", chords=(0,4,5,3,0,3,1,4), motif=(0,2,4,5,4,2,1,0), groove="drive_funk", voice="rhodes"),
)
SONGS = tuple(replace(s, chapter=2, level=i // 4 + 1, index=i % 4 + 1,
                      focus=(s.focus if i < 12 else "Ride a fast disco-funk hook with short alternating pickups, isolated holds and two-orbit chorus accents."),
                      **(LATE_MUSIC[i - 12] if i >= 12 else {}))
              for i, (s, _) in enumerate(AUTHORED))
LEVELS = (
    ("Assets/GameData/Levels/Chapter3Level1.asset", "FIRST SUSTAIN", "98-110 BPM. Learn short holds on both orbits, then follow the first chorus."),
    ("Assets/GameData/Levels/Chapter3Level2.asset", "LINKED ORBITS", "116-122 BPM. Sustain F/E or J/I while ordinary tap rings answer the melody."),
    ("Assets/GameData/Levels/Chapter3Level3.asset", "SUSTAINED DAWN", "126-134 BPM. Combine longer holds, two-orbit chords and held-orbit tap answers."),
    ("Assets/GameData/Levels/Chapter4Level2.asset", "SHIFTED CURRENT", "132-142 BPM. Disco-funk hooks, alternating pickups and spaced two-orbit chorus accents."),
    ("Assets/GameData/Levels/Chapter4Level3.asset", "POLARIS RALLY", "144-152 BPM. Fast disco-funk, short eighth-note bursts and clear recovery around holds."),
)


@lru_cache(maxsize=None)
def score(song):
    index = next(i for i, s in enumerate(SONGS) if s.stem == song.stem)
    if index >= 12:
        return late_score(song)
    original, source = AUTHORED[index]
    notes = [Note(n.beat, n.key, n.midi, n.duration) for n in source(original)]
    return tuple(sorted(notes, key=lambda n: (n.beat, int(n.key in "JI"), int(n.key in "EI"))))


def late_score(song):
    notes = []
    for part, section in enumerate(song.sections):
        calm = section in ("intro", "bridge", "outro")
        chorus = section in ("drop", "peak", "final")
        for bar in range(4):
            beats = (0, 2) if calm else (0, 1, 2, 3)
            if chorus and bar % 2 == 0:
                beats = (0, .5, 1, 2, 3) if song.level == 4 else (0, .5, 1, 2, 2.5, 3)
            elif not calm and not chorus and (song.level == 5 or song.index >= 3) and bar % 2 == 0:
                beats = (0, 1, 2, 2.5, 3)
            degree = song.chords[((part * 4 + bar) // 2 + int(section == "answer")) % len(song.chords)]
            for step, beat in enumerate(beats):
                lane = (step + bar + part) % 2
                key = ("FE", "JI")[lane][(bar + part) % 2]
                # Repeat a two-bar hook instead of changing its starting point every phrase.
                melody = song.motif[(bar % 2 * 4 + step) % 8]
                if bar == 3 and beat == beats[-1]:
                    melody = 0
                notes.append(Note(part * 16 + bar * 4 + beat, key,
                                  pitch(song, degree + melody + (7 if chorus else 0))))
        if not calm and part % 2:
            head = part * 16 + 4
            target = next(n for n in notes if n.beat == head)
            # A short hold has one opposite-orbit response and a clear release before the next tap.
            notes = [n for n in notes if not (head < n.beat < head + 2)]
            hold_key = ("F", "J")[(part // 2 + song.index) % 2]
            notes[notes.index(target)] = replace(target, key=hold_key, duration=1.5)
            other = "J" if hold_key == "F" else "F"
            notes.append(Note(head + 1, other, target.midi + 7))
        if chorus:
            for accent in (12, 14):
                time = part * 16 + accent
                target = next(n for n in notes if n.beat == time)
                other = "I" if target.key in "FE" else "E"
                notes.append(Note(time, other, target.midi - 12))
        if section == "build" or song.level == 5 and section in ("verse", "answer"):
            time = part * 16 + (15.5 if section == "build" else 14.5)
            target = max((n for n in notes if n.beat < time), key=lambda n: n.beat)
            other = "I" if target.key in "FE" else "E"
            notes.append(Note(time, other, target.midi))
    return tuple(sorted(notes, key=lambda n: (n.beat, int(n.key in "JI"), int(n.key in "EI"))))


def expected_notes(song):
    return normalize_orbits([(n.beat, int(n.key in "JI"), int(n.key in "EI"), int(bool(n.duration)), n.duration) for n in score(song)])


def metrics(song):
    notes = score(song)
    seconds = song.duration
    times = [n.beat * 60 / song.bpm for n in notes]
    load = sum(n.duration for n in notes) / song.end_beat
    # shortcut: reading difficulty is estimated from press/hold load, recalibrate after human playtests.
    return dict(stage=f"2-{song.level}-{song.index}", stem=song.stem, bpm=song.bpm, notes=len(notes),
                holds=sum(bool(n.duration) for n in notes), outer=sum(n[1] == 1 for n in expected_notes(song)),
                seconds=round(seconds, 2), presses_per_second=round(len(notes) / seconds, 3),
                peak_1s=peak_rate(times, 1), difficulty=round(len(notes) / seconds + load * song.bpm / 60, 3))


def replace_body(path, body):
    text = path.read_text(encoding="utf-8")
    head, separator, _ = text.partition("  m_EditorClassIdentifier:\n")
    if not separator:
        raise ValueError(f"Missing asset header: {path}")
    path.write_text(head + separator + body, encoding="utf-8")


def rebuild_late_levels():
    """Rebuild only 2-4/2-5 music and charts; keep authored selection/show bindings."""
    from chapter_arrangement_audio import render_audio
    from rework_chapters_two_three import validate_audio
    for song in SONGS[12:]:
        notes = score(song)
        render_audio(song, content_path(song.stem + ".wav"), notes)
        validate_audio(song, notes)
        path = content_path(song.stem + ".asset")
        raw = path.read_bytes()
        text = raw.decode("utf-8").replace("\r\n", "\n")
        updated = rewrite_notes(text, expected_notes(song))
        updated, count = re.subn(r"^  bpm: .*$", f"  bpm: {song.bpm}", updated, flags=re.M)
        if count != 1:
            raise ValueError(f"Missing song BPM: {path}")
        updated, count = re.subn(r"^  description: .*$", lambda _: "  description: " + json.dumps(song.description),
                                 updated, flags=re.M)
        if count != 1:
            raise ValueError(f"Missing song description: {path}")
        path.write_bytes(updated.replace("\n", "\r\n" if b"\r\n" in raw else "\n").encode("utf-8"))
        print(json.dumps(metrics(song)), flush=True)
    for relative, _, description in LEVELS[3:]:
        path = ROOT / relative
        text = path.read_text(encoding="utf-8")
        updated, count = re.subn(r"^  description: .*$", lambda _: "  description: " + json.dumps(description), text, flags=re.M)
        if count != 1:
            raise ValueError(f"Missing level description: {path}")
        path.write_text(updated, encoding="utf-8")
    REPORT.write_text(json.dumps([metrics(s) for s in SONGS], indent=2) + "\n", encoding="utf-8")
    validate()


def refresh_selection():
    # Only the catalog's active levels need authored systems; obsolete lessons leave the map.
    from chapter_five_selection import SCENE, documents, component, array, reference, scalar
    original = SCENE.read_bytes()
    newline = "\r\n" if b"\r\n" in original else "\n"
    text = original.decode("utf-8").replace("\r\n", "\n")
    blocks = documents(text)
    first = (ROOT / "Assets/GameData/Chapters/Chapter1Galaxy.asset").read_text(encoding="utf-8")
    active = set(re.findall(r"^  - .*guid: ([0-9a-f]{32})", first, re.M)) | {guid(path) for path, _, _ in LEVELS}
    map_id = component(blocks, "SolarSystemMapGraphic")
    parent = reference(blocks[map_id][1], "systemSpace")
    views = array(blocks[map_id][1], "systemViews")
    retired, roots, retained = set(), set(), []

    def collect(owner):
        retired.add(owner)
        components = [int(v) for v in re.findall(r"^  - component: \{fileID: (\d+)\}", blocks[owner][1], re.M)]
        retired.update(components)
        for identity in components:
            if blocks[identity][0] in (4, 224):
                for child in array(blocks[identity][1], "m_Children"):
                    collect(reference(blocks[child][1], "m_GameObject"))

    for identity in views:
        block = blocks[identity][1]
        level_guid = re.search(r"^  level: .*guid: ([0-9a-f]{32})", block, re.M)
        if level_guid is None:
            raise ValueError("System without a level")
        if level_guid[1] in active:
            retained.append(identity)
            continue
        plane = reference(block, "orbitPlane")
        root = reference(blocks[plane][1], "m_Father")
        roots.add(root)
        collect(reference(block, "m_GameObject"))
    if len(retained) != len(active):
        raise ValueError("An active campaign level is missing its authored system")
    changes = {}
    spacing = float(re.search(r"^  systemSpacing: ([\d.]+)", blocks[map_id][1], re.M)[1])
    for index, identity in enumerate(retained):
        plane = reference(blocks[identity][1], "orbitPlane")
        root = reference(blocks[plane][1], "m_Father")
        block = scalar(blocks[root][1], "m_AnchoredPosition", f"{{x: 0, y: {-index * spacing:g}}}")
        changes[root] = scalar(block, "m_LocalPosition", f"{{x: 0, y: {-index * spacing:g}, z: 0}}")
    for identity, field, values in ((map_id, "systemViews", retained),
                                     (parent, "m_Children", [v for v in array(blocks[parent][1], "m_Children") if v not in roots])):
        updated, count = re.subn(rf"^  {field}:\n(?:  - .*\n)*",
                                lambda _: f"  {field}:\n" + "".join(f"  - {{fileID: {v}}}\n" for v in values), blocks[identity][1], flags=re.M)
        if count != 1:
            raise ValueError(f"Missing {field}")
        changes[identity] = updated
    for number, (path, title, description) in enumerate(LEVELS, 1):
        identity = component(blocks, "SelectionSystemGraphic", guid(path))
        view = blocks[identity][1]
        changes[identity] = scalar(view, "summary", json.dumps(description))
        owner = reference(view, "m_GameObject")
        changes[owner] = scalar(blocks[owner][1], "m_Name", f"02-{number} {title}")
        stages = [s for s in SONGS if s.level == number]
        for star, song in zip(array(view, "stars"), stages):
            if guid(content_relative(song.stem + ".asset")) not in blocks[star][1]:
                raise ValueError("Unexpected reused stage binding")
            changes[star] = scalar(blocks[star][1], "description", json.dumps(song.description))
            owner = reference(blocks[star][1], "m_GameObject")
            changes[owner] = scalar(blocks[owner][1], "m_Name", f"Stage 2-{number}-{song.index} {song.title}")
    for identity, (_, block) in blocks.items():
        if identity in retired:
            text = text.replace(block, "", 1)
        elif identity in changes:
            text = text.replace(block, changes[identity], 1)
    if SCENE.read_bytes() != original:
        raise ValueError("Selection changed during update")
    SCENE.write_bytes(text.replace("\n", newline).encode("utf-8"))


def build():
    migrate_tracks()
    music = (ROOT / "Assets/Audio/Music").resolve()
    moves = []
    for index, song in enumerate(SONGS):
        source, _ = AUTHORED[index]
        old = music / f"{source.chapter}-{source.level}-{source.index} {source.title}.wav"
        destination = content_path(song.stem + ".wav").resolve()
        for before, after in ((old, destination), (Path(str(old) + ".meta"), Path(str(destination) + ".meta"))):
            if before.is_file() and before != after:
                if after.exists() or before.parent.resolve() != music or after.parent.resolve() != music:
                    raise ValueError("Unsafe or conflicting music rename")
                moves.append((before, after))
    for before, after in moves:
        before.rename(after)
    for index, song in enumerate(SONGS):
        # Legacy hands now match the fixed F/E and J/I orbits directly.
        notes = score(song)
        if index >= 12:
            from chapter_arrangement_audio import render_audio
            render_audio(song, content_path(song.stem + ".wav"), notes)
        if song.level == 5:
            from generate_galaxy_five import show_for
            from generate_stage_shows import write_stage_show
            write_stage_show(song.stem, show_for(replace(song, level=5)))
        old_lane = lambda n: int(n.key in "JI")
        write_track([(n.beat, old_lane(n)) for n in notes], stem=song.stem, display_name=song.title,
                    bpm=song.bpm, stage_show=song.stem + "Show", description=song.description,
                    key_roles=[int(n.key in "EI") for n in notes],
                    hold_notes=[(n.beat, old_lane(n), n.duration) for n in notes if n.duration])
    for number, (path, title, description) in enumerate(LEVELS, 1):
        tracks = [s for s in SONGS if s.level == number]
        refs = "".join(f"  - {{fileID: 11400000, guid: {guid(content_relative(s.stem + '.asset'))}, type: 2}}\n" for s in tracks)
        replace_body(ROOT / path, f"  number: {number}\n  displayName: {title}\n  description: {json.dumps(description)}\n  tracks:\n" + refs)
    refs = "".join(f"  - {{fileID: 11400000, guid: {guid(path)}, type: 2}}\n" for path, _, _ in LEVELS)
    replace_body(CHAPTER, '  number: 2\n  displayName: SUSTAINED LIGHT\n  description: "Grow from short holds on both orbits into a five-level journey of fixed-key chords and tap answers."\n'
                 '  primary: {r: 0.62, g: 0.52, b: 1, a: 1}\n  secondary: {r: 0.98, g: 0.72, b: 0.4, a: 1}\n  levels:\n' + refs)
    path = content_path("StageCatalog.asset")
    text = path.read_text(encoding="utf-8")
    from rework_chapters_two_three import metadata_guid
    refs = "".join(f"  - {{fileID: 11400000, guid: {metadata_guid(p)}, type: 2}}\n" for p in
                   ("Assets/GameData/Chapters/Chapter1Galaxy.asset", str(CHAPTER.relative_to(ROOT)).replace('\\', '/')))
    text, count = re.subn(r"^  chapters:\n(?:  - .*\n)*", lambda _: "  chapters:\n" + refs, text, flags=re.M)
    if count != 1:
        raise ValueError("Missing chapter catalog")
    path.write_text(text, encoding="utf-8")
    refresh_selection()
    REPORT.write_text(json.dumps([metrics(s) for s in SONGS], indent=2) + "\n", encoding="utf-8")
    validate()


def validate():
    values = []
    for song in SONGS:
        text = content_path(song.stem + ".asset").read_text(encoding="utf-8")
        assert read_notes(text) == expected_notes(song), song.stem
        assert f"  bpm: {song.bpm}\n" in text, song.stem
        assert "keyRole:" not in text and "kind: 2" not in text
        values.append(metrics(song))
    assert len(values) == 20
    averages = [sum(v["difficulty"] for v in values[i:i+4]) / 4 for i in range(0,20,4)]
    assert averages[0] < averages[1] < averages[2] and averages[3] < averages[4], averages
    late = values[12:]
    assert all(a["difficulty"] < b["difficulty"] for a,b in zip(late, late[1:])), late
    assert all(v["peak_1s"] <= 5 for v in late), late
    assert all(any(n.key == "E" for n in score(s)) for s in SONGS[12:])
    for v in values:
        print(json.dumps(v), flush=True)


if __name__ == "__main__":
    import argparse
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--validate-only", action="store_true")
    args = parser.parse_args()
    validate() if args.validate_only else build()
