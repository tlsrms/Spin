"""Append an authored Chapter 5 system without rebuilding existing scene objects."""

from asset_paths import content_relative, script_relative
import json
import math
import re

from chapter_catalog import CHAPTERS
from generate_demo_content import ROOT, guid

SCENE = ROOT / "Assets/Scenes/StageSelect.unity"
DESCRIPTIONS = (
    "A violet pulse reaches the edge of the rift.",
    "Two signals slip between the same heartbeat.",
    "Eight sparks race across the fractured shell.",
    "Broken light gathers into a shared pulse.",
    "A dying star opens into a field of violet fire.",
)


def documents(text):
    return {int(match[2]): (int(match[1]), match[0]) for match in re.finditer(
        r"^--- !u!(\d+) &(\d+)\n(?:(?!^--- !u!).)*", text, re.M | re.S)}


def reference(block, field):
    match = re.search(rf"^  {field}: \{{fileID: (\d+)", block, re.M)
    if match is None:
        raise ValueError(f"Missing authored {field} binding")
    return int(match[1])


def array(block, field):
    match = re.search(rf"^  {field}:\n((?:  - .*\n)*)", block, re.M)
    return [] if match is None else [int(value) for value in re.findall(r"fileID: (\d+)", match[1])]


def set_array(block, field, values):
    value = f"  {field}:\n" + "".join(f"  - {{fileID: {item}}}\n" for item in values)
    updated, count = re.subn(rf"^  {field}:\n(?:  - .*\n)*", lambda _: value, block, flags=re.M)
    if count != 1:
        raise ValueError(f"Missing authored {field} array")
    return updated


def scalar(block, field, value):
    updated, count = re.subn(rf"^(  {field}: )[^\n]*", lambda match: match[1] + value, block, flags=re.M)
    if count != 1:
        raise ValueError(f"Expected one authored {field}, found {count}")
    return updated


def component(blocks, script, chapter=None):
    script_guid = guid(script_relative(script))
    found = [identity for identity, (_, block) in blocks.items() if f"guid: {script_guid}," in block
             and (chapter is None or f"guid: {chapter}," in block)]
    if len(found) != 1:
        raise ValueError(f"Expected one {script} binding, found {len(found)}")
    return found[0]


def validate_selection(stages, path=SCENE):
    blocks = documents(path.read_text(encoding="utf-8"))
    identity = component(blocks, "SelectionSystemGraphic", CHAPTERS[5].asset_guid)
    view = blocks[identity][1]
    stars = array(view, "stars")
    if len(stars) != len(stages):
        raise ValueError("Chapter 5 selection star count does not match the score")
    for star_id, stage in zip(stars, stages):
        if f"guid: {guid(content_relative(f'{stage.stem}.asset'))}," not in blocks[star_id][1]:
            raise ValueError(f"Wrong selection binding for {stage.stem}")
    map_id = component(blocks, "SolarSystemMapGraphic")
    if array(blocks[map_id][1], "systemViews").count(identity) != 1:
        raise ValueError("Chapter 5 must be registered once in the authored map")


def install_selection(stages, path=SCENE):
    original = path.read_bytes()
    newline = "\r\n" if b"\r\n" in original else "\n"
    text = original.decode("utf-8").replace("\r\n", "\n")
    blocks = documents(text)
    if any(f"guid: {CHAPTERS[5].asset_guid}," in block for _, block in blocks.values()):
        validate_selection(stages, path)
        return
    template_id = component(blocks, "SelectionSystemGraphic", CHAPTERS[4].asset_guid)
    template = blocks[template_id][1]
    star_ids = array(template, "stars")
    if len(star_ids) != len(stages):
        raise ValueError("Chapter 5 authoring template needs four orbits and a finale")
    root_go = reference(template, "m_GameObject")
    copied = set()

    def collect(owner):
        copied.add(owner)
        components = [int(value) for value in re.findall(r"^  - component: \{fileID: (\d+)\}", blocks[owner][1], re.M)]
        copied.update(components)
        for identity in components:
            if blocks[identity][0] in (4, 224):
                for child in array(blocks[identity][1], "m_Children"):
                    collect(reference(blocks[child][1], "m_GameObject"))

    collect(root_go)
    identities = {old: 8000 + index for index, old in enumerate(sorted(copied))}
    if set(identities.values()) & blocks.keys():
        raise ValueError("Chapter 5 authoring IDs are already in use")
    cloned = {}
    for old in sorted(copied):
        block = blocks[old][1]
        block = re.sub(r"^(--- !u!\d+ &)(\d+)", lambda match: match[1] + str(identities[old]), block)
        block = re.sub(r"\{fileID: (\d+)\}", lambda match:
                       "{fileID: " + str(identities.get(int(match[1]), int(match[1]))) + "}", block)
        cloned[old] = block

    map_id = component(blocks, "SolarSystemMapGraphic")
    spacing = float(re.search(r"^  systemSpacing: ([\d.]+)", blocks[map_id][1], re.M)[1])
    plane_id = reference(template, "orbitPlane")
    root_rect = reference(blocks[plane_id][1], "m_Father")
    space_id = reference(blocks[root_rect][1], "m_Father")
    cloned[root_go] = scalar(cloned[root_go], "m_Name", "05 PULSAR RIFT")
    cloned[root_rect] = scalar(cloned[root_rect], "m_AnchoredPosition", f"{{x: 0, y: {-5 * spacing:g}}}")
    cloned[root_rect] = scalar(cloned[root_rect], "m_LocalPosition", f"{{x: 0, y: {-5 * spacing:g}, z: 0}}")
    cloned[template_id] = re.sub(r"^(  chapter: .*guid: )\w+", lambda match: match[1] + CHAPTERS[5].asset_guid,
                                 cloned[template_id], flags=re.M)
    cloned[template_id] = re.sub(r"^(  mainStage: .*guid: )\w+", lambda match:
                                 match[1] + guid(content_relative(f"{stages[-1].stem}.asset")),
                                 cloned[template_id], flags=re.M)
    cloned[template_id] = scalar(cloned[template_id], "summary", json.dumps("Fractured stellar shells surround a violet pulsar."))
    visibility = reference(template, "visibility")
    cloned[visibility] = scalar(cloned[visibility], "m_Alpha", "0")
    squash = .53
    angle = math.radians(26 / 2)
    cloned[plane_id] = scalar(cloned[plane_id], "m_LocalScale", f"{{x: 1, y: {squash}, z: 1}}")
    cloned[plane_id] = scalar(cloned[plane_id], "m_LocalRotation",
                              f"{{x: 0, y: 0, z: {math.sin(angle):.9f}, w: {math.cos(angle):.9f}}}")
    cloned[plane_id] = scalar(cloned[plane_id], "m_LocalEulerAnglesHint", "{x: 0, y: 0, z: 26}")
    for index, (star_id, stage) in enumerate(zip(star_ids, stages)):
        star = blocks[star_id][1]
        owner = reference(star, "m_GameObject")
        rect_id = int(re.search(r"^  - component: \{fileID: (\d+)\}", blocks[owner][1], re.M)[1])
        cloned[owner] = scalar(cloned[owner], "m_Name", f"Stage 5-{index + 1} {stage.title}")
        cloned[owner] = scalar(cloned[owner], "m_IsActive", str(int(index == 0)))
        cloned[rect_id] = scalar(cloned[rect_id], "m_LocalScale", f"{{x: 1, y: {1 / squash:.9f}, z: 1}}")
        cloned[star_id] = re.sub(r"^(  track: .*guid: )\w+", lambda match:
                                 match[1] + guid(content_relative(f"{stage.stem}.asset")), cloned[star_id], flags=re.M)
        cloned[star_id] = scalar(cloned[star_id], "description", json.dumps(DESCRIPTIONS[index]))
        cloned[star_id] = scalar(cloned[star_id], "selected", str(int(index == 0)))
        orbit_id = reference(star, "orbit")
        if orbit_id:
            owner = reference(blocks[orbit_id][1], "m_GameObject")
            cloned[owner] = scalar(cloned[owner], "m_Name", f"Orbit 5-{index + 1}")
            cloned[owner] = scalar(cloned[owner], "m_IsActive", str(int(index == 0)))

    for parent_id, field, child in ((space_id, "m_Children", identities[root_rect]),
                                    (map_id, "systemViews", identities[template_id])):
        block = blocks[parent_id][1]
        updated, count = re.subn(rf"(^  {field}:\n(?:  - .*\n)*)", lambda match:
                                 match[1] + f"  - {{fileID: {child}}}\n", block, flags=re.M)
        if count != 1:
            raise ValueError(f"Missing authored {field} array")
        text = text.replace(block, updated)
    root_match = re.search(r"^--- !u!1660057539 &", text, re.M)
    if root_match is None:
        raise ValueError("Missing scene root document")
    text = text[:root_match.start()] + "".join(cloned.values()) + text[root_match.start():]
    if path.read_bytes() != original:
        raise ValueError("StageSelect changed while preparing Chapter 5; no scene changes were written")
    path.write_bytes(text.replace("\n", newline).encode("utf-8"))
    validate_selection(stages, path)
