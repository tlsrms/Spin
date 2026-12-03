"""Append Chapter 4's authored systems while preserving every existing scene object."""

import json
import re

from chapter_five_selection import SCENE, array, component, documents, reference, scalar
from generate_demo_content import guid
from asset_paths import content_relative
from galaxy_four_score import LEVELS, SONGS


def level_path(number):
    return f"Assets/GameData/Levels/Chapter4Level{number}.asset"


def validate_selection(path=SCENE):
    blocks = documents(path.read_text(encoding="utf-8"))
    views = array(blocks[component(blocks, "SolarSystemMapGraphic")][1], "systemViews")
    for number, _, description in LEVELS:
        identity = component(blocks, "SelectionSystemGraphic", guid(level_path(number)))
        assert views.count(identity) == 1
        view = blocks[identity][1]
        stages = [s for s in SONGS if s.level == number]
        assert description in view
        assert f"guid: {guid(content_relative(stages[-1].stem + '.asset'))}," in view
        stars = array(view, "stars")
        assert len(stars) == len(stages)
        for star, song in zip(stars, stages):
            block = blocks[star][1]
            assert f"guid: {guid(content_relative(song.stem + '.asset'))}," in block
            assert song.description in block


def install_selection(path=SCENE):
    original = path.read_bytes()
    newline = "\r\n" if b"\r\n" in original else "\n"
    text = original.decode("utf-8").replace("\r\n", "\n")
    blocks = documents(text)
    existing = [f"guid: {guid(level_path(number))}," in text for number, _, _ in LEVELS]
    if any(existing):
        if not all(existing):
            raise ValueError("Chapter 4 has incomplete selection bindings")
        validate_selection(path)
        return
    map_id = component(blocks, "SolarSystemMapGraphic")
    parent = reference(blocks[map_id][1], "systemSpace")
    added_roots, added_views, additions = [], [], []
    for number, title, description in LEVELS:
        template_guid = guid(f"Assets/GameData/Levels/Chapter3Level{number}.asset")
        template_id = component(blocks, "SelectionSystemGraphic", template_guid)
        template = blocks[template_id][1]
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
        identities = {old: 40000 + number * 1000 + index for index, old in enumerate(sorted(copied))}
        if set(identities.values()) & blocks.keys():
            raise ValueError("Chapter 4 selection IDs are already in use")
        stages = [song for song in SONGS if song.level == number]
        stars = array(template, "stars")
        if len(stars) != len(stages):
            raise ValueError("Chapter 4 needs a three-orbit and finale template")
        replacements = {template_guid: guid(level_path(number))}
        for star, song in zip(stars, stages):
            old_guid = re.search(r"^  track: .*guid: ([0-9a-f]{32})", blocks[star][1], re.M)[1]
            replacements[old_guid] = guid(content_relative(song.stem + ".asset"))
        plane = reference(template, "orbitPlane")
        root_rect = reference(blocks[plane][1], "m_Father")
        if reference(blocks[root_rect][1], "m_Father") != parent:
            raise ValueError("Selection template has a different system parent")
        for old in sorted(copied):
            block = re.sub(r"^(--- !u!\d+ &)\d+", lambda m: m[1] + str(identities[old]), blocks[old][1])
            block = re.sub(r"\{fileID: (\d+)\}", lambda m: "{fileID: " + str(identities.get(int(m[1]), int(m[1]))) + "}", block)
            for before, after in replacements.items():
                block = block.replace(before, after)
            if old == root_go:
                block = scalar(block, "m_Name", f"04-{number} {title}")
                block = scalar(block, "m_IsActive", "0")
            if old == root_rect:
                block = scalar(block, "m_AnchoredPosition", f"{{x: 0, y: {-360 * (11 + number)}}}")
                block = scalar(block, "m_LocalPosition", f"{{x: 0, y: {-360 * (11 + number)}, z: 0}}")
            if old == template_id:
                block = scalar(block, "summary", json.dumps(description))
            if old == reference(template, "visibility"):
                block = scalar(block, "m_Alpha", "0")
            for star, song in zip(stars, stages):
                if old == star:
                    block = scalar(block, "description", json.dumps(song.description))
                if old == reference(blocks[star][1], "m_GameObject"):
                    block = scalar(block, "m_Name", f"Stage 4-{number}-{song.index} {song.title}")
            additions.append(block)
        added_roots.append(identities[root_rect])
        added_views.append(identities[template_id])
    for identity, field, added in ((parent, "m_Children", added_roots), (map_id, "systemViews", added_views)):
        before = blocks[identity][1]
        after, count = re.subn(rf"(^  {field}:\n(?:  - .*\n)*)",
                              lambda m: m[1] + "".join(f"  - {{fileID: {item}}}\n" for item in added), before, flags=re.M)
        if count != 1:
            raise ValueError(f"Missing authored {field}")
        text = text.replace(before, after, 1)
    text += "".join(additions)
    # Validate the complete candidate before touching the authored scene.
    from tempfile import TemporaryDirectory
    from pathlib import Path
    with TemporaryDirectory() as temporary:
        candidate = Path(temporary) / "StageSelect.unity"
        candidate.write_text(text, encoding="utf-8")
        validate_selection(candidate)
    path.write_bytes(text.replace("\n", newline).encode("utf-8"))
