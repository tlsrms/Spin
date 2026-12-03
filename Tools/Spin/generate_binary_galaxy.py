"""Build the five authored levels of Chapter 3 and their original audio."""

import argparse
from dataclasses import dataclass
from hashlib import sha256
import json
from pathlib import Path
import re
from tempfile import TemporaryDirectory
import wave

import numpy as np

from asset_paths import ROOT, MUSIC_FILENAMES, content_path, content_relative
from binary_galaxy_audio import render, validate_arrangements
from chapter_five_selection import SCENE, array, component, documents, reference, scalar, set_array
from fixed_orbit_content import CHORD, read_notes
from galaxy_five_selection import subtree
from generate_demo_content import RATE, guid, write_audio_meta, write_track
from generate_galaxy_four import references, write_data_asset
from generate_stage_shows import BackdropStyle, Section, Show, write_stage_show
from rework_chapters_two_three import metadata_guid


CHAPTER = "Assets/GameData/Chapters/Chapter3BinaryGalaxy.asset"
TEMPLATE = "Assets/GameData/Levels/Chapter3Level1.asset"


@dataclass(frozen=True)
class Level:
    title: str
    lesson: str
    patterns: tuple
    warmup: str
    style: BackdropStyle
    primary: tuple
    secondary: tuple
    songs: tuple


# One character per eighth note. A double tap occupies one orbit, not two chart entries.
# f/j: tap, x/y: chord, c: two-orbit tap, h/k: two-beat hold, u/v: chord plus opposite tap.
LEVELS = (
    Level("FIRST PAIR", "Press E + F together on the blue double ring.",
          ("x.j.f.j.", "f.j.x.j.", "f..j.xj.", "x..j.f.j", "j.f.x..j", "x.f.j.fx"),
          "f.j.f.j.", BackdropStyle.DAWN_NEBULA, (.26, .64, 1), (.64, .89, 1), (
              ("PrismEcho", 104), ("SplitLumen", 108), ("PhasePair", 110), ("GlassBloom", 114))),
    Level("SOLAR PAIR", "Press J + I together on the orange double ring.",
          ("y.f.j.f.", "j.f.y.f.", "f..j.y.f", "y..f.j.f", "j.f..yf.", "y.j.f.jy"),
          "j.f.j.f.", BackdropStyle.LUNAR_CURRENT, (.88, .38, .22), (1, .78, .39), (
              ("DuetWake", 108), ("AmberLock", 112), ("SolarTwins", 116), ("TwinHorizon", 118))),
    Level("BINARY RELAY", "Alternate E + F and J + I, and read ordinary two-orbit taps separately.",
          ("x.j.y.f.", "y.f.x.j.", "f.x..jy.", "c..xj.y.", "y.fjx.j.", "x.jy..cf"),
          "x.j.f.j.", BackdropStyle.ORBIT, (.27, .9, .71), (.71, .58, 1), (
              ("RelayLines", 114), ("OppositeEnds", 118), ("TwinRelay", 120), ("Crossfire", 124))),
    Level("COUNTERSPIN", "Hold one orbit while striking both keys on the other orbit.",
          ("h.y..fjy", "k.x..jfx", "hjy..f.j", "kfx..j.f", "x.j.yf.j", "kjx..jfx"),
          "x.j.y.f.", BackdropStyle.PRISM_CITY, (.73, .39, 1), (1, .58, .8), (
              ("AnchoredEcho", 118), ("SustainDoubles", 122), ("CounterWeight", 124), ("LatticeDrive", 128))),
    Level("BINARY BLOOM", "Combine a double ring with an opposite tap and carry the rhythm through holds.",
          ("u.j.v.f.", "v.f.u.j.", "h.y..fvj", "k.x..juf", "xj.vf.u.", "u.jfy.vf"),
          "x.j.y.f.", BackdropStyle.PULSAR_RIFT, (.59, .62, 1), (1, .63, .35), (
              ("TripleCurrent", 122), ("FusionPulse", 126), ("TwinEngine", 130), ("BinaryBloom", 134))),
)

EVENTS = {".": (), "f": ((0, 0, 0),), "j": ((1, 0, 0),),
          "x": ((0, CHORD, 0),), "y": ((1, CHORD, 0),), "c": ((0, 0, 0), (1, 0, 0)),
          "h": ((0, 1, 2),), "k": ((1, 1, 2),),
          "u": ((0, CHORD, 0), (1, 0, 0)), "v": ((0, 0, 0), (1, CHORD, 0))}


def level_path(number):
    return f"Assets/GameData/Levels/Chapter3BinaryLevel{number}.asset"


def track_path(song):
    return content_relative(song[0] + ".asset")


def stage_name(song):
    return MUSIC_FILENAMES[song[0]].split(" ", 1)[1]


def description(level, index):
    phrasing = ("Listen for the first answer.", "Keep the answer on the beat.",
                "Follow the changing accents.", "Carry both hooks into the last chorus.")
    return level.lesson + " " + phrasing[index]


def score(level, index):
    bars = 16 + index * 2
    notes = []
    for bar in range(bars):
        if bar == 0 or bar in (8, 9) and index < 3:
            pattern = level.warmup
        elif bar < 4:
            pattern = level.patterns[(bar + index) % 2]
        else:
            pattern = level.patterns[(bar * 3 + index + bar // 2) % (4 + min(index, 2))]
        if len(pattern) != 8:
            raise ValueError(f"Expected one bar of eighth notes: {pattern}")
        notes.extend((bar * 4 + step / 2, lane, 0, kind, duration)
                     for step, token in enumerate(pattern) for lane, kind, duration in EVENTS[token])
    return bars, notes


def verify_audio(path, bpm, bars):
    with wave.open(str(path), "rb") as stream:
        assert (stream.getnchannels(), stream.getsampwidth(), stream.getframerate()) == (2, 2, RATE), path
        assert stream.getnframes() == round((bars * 4 + 3) * 60 / bpm * RATE), path
        frames = stream.readframes(stream.getnframes())
    samples = np.frombuffer(frames, dtype="<i2").astype(np.float32) / 32768
    assert .86 <= np.abs(samples).max() <= .92, path
    assert np.sqrt(np.mean(samples[:RATE * 4] ** 2)) > .08, path
    return sha256(frames).digest()


def rebuild_audio():
    validate_arrangements([stem for level in LEVELS for stem, _ in level.songs])
    with TemporaryDirectory(dir=Path(__file__).parent) as temporary:
        replacements = []
        digests = set()
        for level in LEVELS:
            for index, song in enumerate(level.songs):
                stem, bpm = song
                bars, expected = score(level, index)
                chart = (ROOT / track_path(song)).read_text(encoding="utf-8")
                if f"  bpm: {bpm}\n" not in chart or "  firstBeatOffset: 0\n" not in chart or read_notes(chart) != expected:
                    raise ValueError(f"The live chart differs from the arrangement grid: {stem}")
                destination = content_path(stem + ".wav")
                staged = Path(temporary) / destination.name
                render(stem, bpm, bars, expected, staged)
                digests.add(verify_audio(staged, bpm, bars))
                replacements.append((staged, destination))
                print(f"Rendered {destination.stem}", flush=True)
        assert len(digests) == len(replacements) == 20
        for staged, destination in replacements:
            staged.replace(destination)
    print("PASS: 20 arrangements, 20 grooves, existing BPMs and chart onsets verified")


def install_selection(path=SCENE):
    original = path.read_bytes()
    newline = "\r\n" if b"\r\n" in original else "\n"
    text = original.decode("utf-8").replace("\r\n", "\n")
    if f"guid: {guid(level_path(1))}," in text:
        verify_selection(text)
        return
    blocks = documents(text)
    map_id = component(blocks, "SolarSystemMapGraphic")
    map_view = blocks[map_id][1]
    parent = reference(map_view, "systemSpace")
    spacing = float(re.search(r"^  systemSpacing: ([\d.]+)", map_view, re.M)[1])
    template_id = component(blocks, "SelectionSystemGraphic", guid(TEMPLATE))
    template = blocks[template_id][1]
    owner = reference(template, "m_GameObject")
    copied = subtree(blocks, owner)
    plane = reference(template, "orbitPlane")
    root_rect = reference(blocks[plane][1], "m_Father")
    if reference(blocks[root_rect][1], "m_Father") != parent:
        raise ValueError("Unexpected authored level hierarchy")
    stages = array(template, "stars")
    stars = [identity for identity in stages if "  mainStage: 1\n" not in blocks[identity][1]]
    main = [identity for identity in stages if "  mainStage: 1\n" in blocks[identity][1]]
    if len(stars) != 3 or len(main) != 1:
        raise ValueError("Template needs three orbiting stages and one finale")
    stars += main
    old_tracks = [re.search(r"^  track: .*guid: ([0-9a-f]{32})", blocks[star][1], re.M)[1] for star in stars]
    visibility = reference(template, "visibility")
    roots = array(blocks[parent][1], "m_Children")
    used = set(blocks)
    additions, views = [], array(map_view, "systemViews")
    for number, level in enumerate(LEVELS, 1):
        first = 70000 + number * 1000
        ids = {old: first + index for index, old in enumerate(sorted(copied))}
        if set(ids.values()) & used:
            raise ValueError("Chapter 3 selection file IDs are already in use")
        used.update(ids.values())
        updates = {guid(TEMPLATE): guid(level_path(number)),
                   **dict(zip(old_tracks, (guid(track_path(song)) for song in level.songs)))}
        names = {reference(blocks[star][1], "m_GameObject"): f"Stage 3-{number}-{index + 1} {stage_name(song)}"
                 for index, (star, song) in enumerate(zip(stars, level.songs))}
        position = -spacing * len(views)
        for old, new in ids.items():
            block = re.sub(r"^(--- !u!\d+ &)\d+", lambda match: match[1] + str(new), blocks[old][1])
            block = re.sub(r"\{fileID: (\d+)\}", lambda match:
                           "{fileID: " + str(ids.get(int(match[1]), int(match[1]))) + "}", block)
            for prior, replacement in updates.items():
                block = block.replace(prior, replacement)
            if old == owner:
                block = scalar(scalar(block, "m_Name", f"03-{number:02} {level.title}"), "m_IsActive", "0")
            if old == root_rect:
                block = scalar(block, "m_AnchoredPosition", f"{{x: 0, y: {position:g}}}")
                block = scalar(block, "m_LocalPosition", f"{{x: 0, y: {position:g}, z: 0}}")
            if old == template_id:
                block = scalar(block, "summary", json.dumps(level.lesson))
                block = set_array(block, "stars", [ids[star] for star in stars])
            if old == visibility:
                block = scalar(block, "m_Alpha", "0")
            if old in stars:
                block = scalar(block, "description", json.dumps(description(level, stars.index(old))))
            if old in names:
                block = scalar(block, "m_Name", names[old])
            additions.append(block)
        roots.append(ids[root_rect])
        views.append(ids[template_id])
    parent_block = blocks[parent][1]
    updated = text.replace(map_view, set_array(map_view, "systemViews", views), 1)
    updated = updated.replace(parent_block, set_array(parent_block, "m_Children", roots), 1)
    scene_roots = re.search(r"^--- !u!1660057539 &", updated, re.M)
    updated = updated[:scene_roots.start()] + "".join(additions) + updated[scene_roots.start():]
    verify_selection(updated)
    if path.read_bytes() != original:
        raise ValueError("StageSelect changed during chapter authoring")
    path.write_bytes(updated.replace("\n", newline).encode("utf-8"))


def verify_selection(text):
    blocks = documents(text)
    map_view = blocks[component(blocks, "SolarSystemMapGraphic")][1]
    for number, level in enumerate(LEVELS, 1):
        system = component(blocks, "SelectionSystemGraphic", guid(level_path(number)))
        view = blocks[system][1]
        stars = array(view, "stars")
        assert len(stars) == 4 and array(map_view, "systemViews").count(system) == 1
        for index, (star, song) in enumerate(zip(stars, level.songs)):
            block = blocks[star][1]
            assert guid(track_path(song)) in block
            assert (reference(block, "orbit") == 0) == (index == 3)


def verify():
    validate_arrangements([stem for level in LEVELS for stem, _ in level.songs])
    catalog = content_path("StageCatalog.asset").read_text(encoding="utf-8")
    assert catalog.count(metadata_guid(CHAPTER)) == 1
    assert (ROOT / CHAPTER).read_text(encoding="utf-8").split("  levels:\n")[-1] == references(
        level_path(number) for number in range(1, 6))
    audio_digests = set()
    for number, level in enumerate(LEVELS, 1):
        assert metadata_guid(level_path(number)) == guid(level_path(number))
        assert (ROOT / level_path(number)).read_text(encoding="utf-8").split("  tracks:\n")[-1] == references(
            track_path(song) for song in level.songs)
        for index, song in enumerate(level.songs):
            bars, expected = score(level, index)
            path = ROOT / track_path(song)
            text = path.read_text(encoding="utf-8")
            notes = read_notes(text)
            assert notes == expected and len({(beat, lane) for beat, lane, *_ in notes}) == len(notes)
            assert {lane for _, lane, _, kind, _ in notes if kind == CHORD} == ({0} if number == 1 else {1} if number == 2 else {0, 1})
            holds = [(beat, lane, duration) for beat, lane, _, kind, duration in notes if kind == 1]
            chords = [(beat, lane) for beat, lane, _, kind, _ in notes if kind == CHORD]
            assert all(not any(orbit == lane and start <= beat <= start + duration + .12 for start, orbit, duration in holds)
                       for beat, lane in chords)
            if number >= 4:
                assert any(orbit != lane and start <= beat < start + duration for beat, lane in chords for start, orbit, duration in holds)
            if number == 5:
                assert any(kind == 0 and (beat, 1 - lane) in chords for beat, lane, _, kind, _ in notes)
            audio = content_path(song[0] + ".wav")
            assert metadata_guid(track_path(song)) == guid(track_path(song))
            assert metadata_guid(content_relative(song[0] + ".wav")) in text
            assert metadata_guid(content_relative(song[0] + "Show.asset")) in text
            audio_digests.add(verify_audio(audio, song[1], bars))
    assert len(audio_digests) == 20
    verify_selection(SCENE.read_text(encoding="utf-8"))
    print("PASS: 5 levels, 20 charts and distinct stereo mixes, chord progression, authored selection bindings")


def build():
    validate_arrangements([stem for level in LEVELS for stem, _ in level.songs])
    catalog = content_path("StageCatalog.asset").read_text(encoding="utf-8")
    if catalog.count(guid(CHAPTER)) != 1:
        raise ValueError("Expected one Chapter 3 entry in the stage catalog")
    for number, level in enumerate(LEVELS, 1):
        for index, song in enumerate(level.songs):
            stem, bpm = song
            bars, notes = score(level, index)
            render(stem, bpm, bars, notes, content_path(stem + ".wav"))
            write_audio_meta(content_relative(stem + ".wav"))
            show = Show(.78 + index * .06, .65 + index * .1, .55 + index * .12, (
                Section(0, "Signal", .32, .12, .28, .25, level.primary, level.secondary, .38, aurora=.55, nebula=.65),
                Section(4, "Answer", .72, .48, .6, .58, level.secondary, level.primary, .72, prisms=.7, skyline=.65),
                Section(bars - 4, "Bloom", .96, .82, .82, .84, level.primary, level.secondary, .95,
                        aurora=.82, stardust=.68, confetti=.8, accretion=.72, jets=.65),
                Section(bars, "Release", .12, 0, .18, .22, level.primary, level.secondary, .18, brightness=.42),
            ), style=level.style)
            show_name = write_stage_show(stem, show)
            write_track([(beat, lane) for beat, lane, *_ in notes], stem=stem, display_name=stage_name(song),
                        bpm=bpm, stage_show=show_name, description=description(level, index),
                        hold_notes=[(beat, lane, duration) for beat, lane, _, kind, duration in notes if kind == 1],
                        chord_notes=[(beat, lane) for beat, lane, _, kind, _ in notes if kind == CHORD])
            print(f"3-{number}-{index + 1} {stage_name(song)} / {len(notes)} notes", flush=True)
        write_data_asset(level_path(number), "Assets/Scripts/Data/SpinLevel.cs",
                         f"  number: {number}\n  displayName: {level.title}\n"
                         f"  description: {json.dumps(level.lesson)}\n  tracks:\n" + references(track_path(song) for song in level.songs))
    write_data_asset(CHAPTER, "Assets/Scripts/Data/SpinChapter.cs", "  number: 3\n  displayName: BINARY BLOOM\n"
                     '  description: "Two keys, one beat. Learn both orbital chords, then weave them through holds and cross-orbit accents."\n'
                     "  primary: {r: 0.47, g: 0.64, b: 1, a: 1}\n  secondary: {r: 1, g: 0.54, b: 0.63, a: 1}\n  levels:\n" +
                     references(level_path(number) for number in range(1, 6)))
    install_selection()


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    mode = parser.add_mutually_exclusive_group()
    mode.add_argument("--verify", action="store_true", help="Check existing assets without rebuilding them")
    mode.add_argument("--audio-only", action="store_true", help="Replace the WAVs using the current chart grid")
    options = parser.parse_args()
    if options.audio_only:
        rebuild_audio()
    else:
        if not options.verify:
            build()
        verify()
