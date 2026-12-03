"""Build 4-1-1 against the supplied Flower Rocket recording without transcoding it."""

import argparse
from hashlib import sha256
import json
from pathlib import Path
import re

from asset_paths import ROOT, content_path, content_relative
from chapter_five_selection import SCENE, array, component, documents, reference, scalar, set_array
from fixed_orbit_content import CHORD, read_notes
from galaxy_five_selection import subtree
from generate_demo_content import guid, write_audio_meta, write_track
from generate_galaxy_four import references, write_data_asset
from generate_stage_shows import BackdropStyle, Section, Show, write_stage_show
from rework_chapters_two_three import metadata_guid


MUSIC = "Assets/Audio/Music/Flower Rocket by Plum.mp3"
SOURCE_SHA256 = "681c4292b7eda277939b375a6654ee7177d6de7cd431e22dab3b00b4391f4b8c"
CHAPTER = "Assets/GameData/Chapters/Chapter4FlowerGalaxy.asset"
LEVEL = "Assets/GameData/Levels/Chapter4FlowerLevel1.asset"
TEMPLATE = "Assets/GameData/Levels/Chapter3Level1.asset"
STEM = "FlowerRocketPlum"
TRACK = content_relative(STEM + ".asset")
TITLE = "FLOWER ROCKET"
SUMMARY = "230 BPM. Read the piano attacks, follow the kick answers, and alternate through the rocket's final run."
DESCRIPTION = "Flower Rocket by Plum. Piano-led breaks open into fast alternating runs, two-orbit hits and double rings."
BPM = 230
OFFSET = .938
DURATION = 205.023129
TOKENS = {".": (), "f": ((0, 0),), "j": ((1, 0),), "x": ((0, CHORD),),
          "y": ((1, CHORD),), "c": ((0, 0), (1, 0))}


def score():
    source = Path(__file__).with_name("FlowerRocketScore.txt").read_text(encoding="utf-8-sig")
    bars = [bar for line in source.splitlines() if not line.startswith("#") for bar in line.split()]
    if len(bars) != 193 or any(len(bar) != 16 or not set(bar) <= TOKENS.keys() for bar in bars):
        raise ValueError("The score needs 193 bars on the sixteenth-note grid")
    return [(bar * 4 + step / 4, lane, 0, kind, 0)
            for bar, pattern in enumerate(bars) for step, token in enumerate(pattern)
            for lane, kind in TOKENS[token]]


def verify_score(notes):
    assert notes and notes[0][0] == 0 and notes[-1][0] == 192 * 4
    assert OFFSET + notes[-1][0] * 60 / BPM < DURATION
    assert len({(beat, lane) for beat, lane, *_ in notes}) == len(notes)
    assert {lane for _, lane, _, kind, _ in notes if kind == CHORD} == {0, 1}
    for lane in (0, 1):
        beats = [beat for beat, orbit, *_ in notes if orbit == lane]
        assert all(right - left >= .5 for left, right in zip(beats, beats[1:])), lane
    assert any(beat % .5 != 0 for beat, *_ in notes)
    intro = sum(beat < 15 * 4 for beat, *_ in notes) / 15
    bridge = sum(87 * 4 <= beat < 103 * 4 for beat, *_ in notes) / 16
    finale = sum(163 * 4 <= beat < 185 * 4 for beat, *_ in notes) / 22
    assert finale > intro + 1.5 and finale > bridge + 2


def show():
    rose, peach = (1., .40, .62), (1., .70, .34)
    blue, violet = (.42, .66, 1.), (.79, .48, 1.)
    cues = (
        (0, "Petals", .25, rose, peach), (15, "Liftoff", .65, rose, blue),
        (23, "Piano and drums", .86, rose, peach), (39, "Piano break", .38, blue, violet),
        (55, "First drive", .88, violet, peach), (87, "Glide", .32, blue, rose),
        (103, "Build", .62, violet, blue), (119, "Second drive", .91, rose, peach),
        (161, "Breath", .43, blue, rose), (163, "Final launch", 1., rose, peach),
        (185, "Return to piano", .36, blue, violet), (192, "Last chord", .13, peach, rose),
    )
    return Show(.78, .74, .83, tuple(Section(bar, title, energy, primary=primary, secondary=secondary,
                brightness=.4 + energy * .54, prisms=.25 + energy * .58, skyline=energy * .6,
                confetti=max(0, energy - .32), blend_beats=1) for bar, title, energy, primary, secondary in cues),
                style=BackdropStyle.PRISM_CITY)


def verify_selection(text):
    blocks = documents(text)
    system = component(blocks, "SelectionSystemGraphic", guid(LEVEL))
    view = blocks[system][1]
    map_view = blocks[component(blocks, "SolarSystemMapGraphic")][1]
    stars = array(view, "stars")
    assert len(stars) == 1 and array(map_view, "systemViews").count(system) == 1
    star = blocks[stars[0]][1]
    track_guid = guid(TRACK)
    assert f"guid: {track_guid}," in view and f"guid: {track_guid}," in star
    assert "  mainStage: 1\n" in star and reference(star, "orbit") == 0
    plane = reference(view, "orbitPlane")
    rect = array(blocks[reference(star, "m_GameObject")][1], "m_Component")[0]
    system_rect = reference(blocks[plane][1], "m_Father")
    parent = reference(map_view, "systemSpace")
    assert array(blocks[plane][1], "m_Children") == [rect] and reference(blocks[rect][1], "m_Father") == plane
    assert reference(blocks[system_rect][1], "m_Father") == parent
    assert array(blocks[parent][1], "m_Children").count(system_rect) == 1


def install_selection():
    original = SCENE.read_bytes()
    newline = "\r\n" if b"\r\n" in original else "\n"
    text = original.decode("utf-8").replace("\r\n", "\n")
    if f"guid: {guid(LEVEL)}," in text:
        verify_selection(text)
        return
    blocks = documents(text)
    template_id = component(blocks, "SelectionSystemGraphic", guid(TEMPLATE))
    template = blocks[template_id][1]
    stars = array(template, "stars")
    main, = [star for star in stars if "  mainStage: 1\n" in blocks[star][1]]
    omitted = []
    for star in (star for star in stars if star != main):
        visual = blocks[star][1]
        omitted.extend((reference(visual, "m_GameObject"), reference(blocks[reference(visual, "orbit")][1], "m_GameObject")))
    system_owner = reference(template, "m_GameObject")
    other_owner = reference(blocks[main][1], "m_GameObject")
    child_rect = array(blocks[other_owner][1], "m_Component")[0]
    plane = reference(template, "orbitPlane")
    system_rect = reference(blocks[plane][1], "m_Father")
    visibility = reference(template, "visibility")
    parent = reference(blocks[system_rect][1], "m_Father")
    map_id = component(blocks, "SolarSystemMapGraphic")
    map_view = blocks[map_id][1]
    if parent != reference(map_view, "systemSpace"):
        raise ValueError("Unexpected level template hierarchy")
    views = array(map_view, "systemViews")
    spacing = float(re.search(r"^  systemSpacing: ([\d.]+)", map_view, re.M)[1])
    position = -len(views) * spacing
    track_before = re.search(r"^  track: .*guid: ([0-9a-f]{32})", blocks[main][1], re.M)[1]
    local_ids = {old: 81000 + index for index, old in enumerate(sorted(subtree(blocks, system_owner, omitted)))}
    if set(local_ids.values()) & blocks.keys():
        raise ValueError("Flower Rocket selection file IDs are already in use")
    additions = []
    for old, new in local_ids.items():
        block = re.sub(r"^(--- !u!\d+ &)\d+", lambda match: match[1] + str(new), blocks[old][1])
        block = re.sub(r"\{fileID: (\d+)\}", lambda match: "{fileID: " + str(local_ids.get(int(match[1]), int(match[1]))) + "}", block)
        block = block.replace(guid(TEMPLATE), guid(LEVEL)).replace(track_before, guid(TRACK))
        if old == system_owner:
            block = scalar(scalar(block, "m_Name", f"04-01 {TITLE}"), "m_IsActive", "0")
        if old == system_rect:
            block = scalar(block, "m_AnchoredPosition", f"{{x: 0, y: {position:g}}}")
            block = scalar(block, "m_LocalPosition", f"{{x: 0, y: {position:g}, z: 0}}")
        if old == plane:
            block = set_array(block, "m_Children", [local_ids[child_rect]])
        if old == template_id:
            block = set_array(scalar(block, "summary", json.dumps(SUMMARY)), "stars", [local_ids[main]])
        if old == visibility:
            block = scalar(block, "m_Alpha", "0")
        if old == main:
            block = scalar(block, "description", json.dumps(DESCRIPTION))
        if old == other_owner:
            block = scalar(scalar(block, "m_Name", f"Stage 4-1-1 {TITLE}"), "m_IsActive", "1")
        additions.append(block)
    parent_block = blocks[parent][1]
    text = text.replace(map_view, set_array(map_view, "systemViews", views + [local_ids[template_id]]), 1)
    text = text.replace(parent_block, set_array(parent_block, "m_Children",
                        array(parent_block, "m_Children") + [local_ids[system_rect]]), 1)
    end = re.search(r"^--- !u!1660057539 &", text, re.M).start()
    text = text[:end] + "".join(additions) + text[end:]
    verify_selection(text)
    if SCENE.read_bytes() != original:
        raise ValueError("StageSelect changed during Flower Rocket authoring")
    SCENE.write_bytes(text.replace("\n", newline).encode("utf-8"))


def build(notes):
    write_audio_meta(MUSIC)
    stage_show = write_stage_show(STEM, show())
    write_track([(beat, lane) for beat, lane, *_ in notes], stem=STEM, display_name=TITLE,
                bpm=BPM, description=DESCRIPTION, stage_show=stage_show,
                chord_notes=[(beat, lane) for beat, lane, _, kind, _ in notes if kind == CHORD])
    track = ROOT / TRACK
    data = track.read_text(encoding="utf-8")
    for field, value in {"music": f"{{fileID: 8300000, guid: {metadata_guid(MUSIC)}, type: 3}}", "artist": "Plum",
                         "firstBeatOffset": str(OFFSET)}.items():
        data = scalar(data, field, value)
    track.write_text(data, encoding="utf-8")
    write_data_asset(LEVEL, "Assets/Scripts/Data/SpinLevel.cs", f"  number: 1\n  displayName: {TITLE}\n"
                     f"  description: {json.dumps(SUMMARY)}\n  tracks:\n" + references((TRACK,)))
    write_data_asset(CHAPTER, "Assets/Scripts/Data/SpinChapter.cs", '  number: 4\n  displayName: PETAL DRIVE\n'
                     '  description: "A rush of luminous piano and engine drums. Follow the keys through the launch."\n'
                     '  primary: {r: 0.94, g: 0.40, b: 0.67, a: 1}\n  secondary: {r: 1, g: 0.70, b: 0.34, a: 1}\n'
                     '  levels:\n' + references((LEVEL,)))
    install_selection()
    catalog = content_path("StageCatalog.asset")
    original = catalog.read_bytes()
    if guid(CHAPTER).encode() not in original:
        newline = "\r\n" if b"\r\n" in original else "\n"
        text = original.decode("utf-8")
        match = re.search(r"^  chapters:\r?\n(?:  - [^\r\n]+\r?\n)*", text, re.M)
        if match is None:
            raise ValueError("Missing catalog chapter list")
        updated = text[:match.end()] + references((CHAPTER,)).replace("\n", newline) + text[match.end():]
        if catalog.read_bytes() != original:
            raise ValueError("Stage catalog changed during Flower Rocket authoring")
        catalog.write_bytes(updated.encode("utf-8"))


def verify(notes):
    chart = (ROOT / TRACK).read_text(encoding="utf-8")
    assert read_notes(chart) == notes
    assert f"  bpm: {BPM}\n" in chart and f"  firstBeatOffset: {OFFSET}\n" in chart
    assert f"  artist: Plum\n" in chart and metadata_guid(MUSIC) in chart
    assert metadata_guid(content_relative(STEM + "Show.asset")) in chart
    assert (ROOT / LEVEL).read_text(encoding="utf-8").endswith(references((TRACK,)))
    assert (ROOT / CHAPTER).read_text(encoding="utf-8").endswith(references((LEVEL,)))
    assert content_path("StageCatalog.asset").read_text(encoding="utf-8").count(metadata_guid(CHAPTER)) == 1
    verify_selection(SCENE.read_text(encoding="utf-8"))
    print(f"PASS: {len(notes)} notes, {sum(kind == CHORD for _, _, _, kind, _ in notes)} same-orbit chords, {BPM} BPM, authored 4-1-1")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--verify", action="store_true", help="Check the installed chart and selection without writing assets")
    options = parser.parse_args()
    if sha256((ROOT / MUSIC).read_bytes()).hexdigest() != SOURCE_SHA256:
        raise ValueError("The supplied MP3 has changed; recheck the beat grid before installing the chart")
    notes = score()
    verify_score(notes)
    if not options.verify:
        build(notes)
    verify(notes)
