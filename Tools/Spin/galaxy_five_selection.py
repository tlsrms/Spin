"""Author five final-galaxy systems, moving the retired 1-6 illustration to 5-5."""

import json
from pathlib import Path
import re
from tempfile import TemporaryDirectory

from asset_paths import content_relative
from chapter_five_selection import SCENE, array, component, documents, reference, scalar
from galaxy_five_score import LEVELS, stages
from generate_demo_content import guid


def level_path(number):
    return f"Assets/GameData/Levels/Chapter5Level{number}.asset"


def subtree(blocks, owner, excluded=()):
    copied = set()

    def collect(game_object):
        if game_object in excluded:
            return
        if game_object in copied:
            raise ValueError("Cycle in authored selection hierarchy")
        copied.add(game_object)
        components = [int(value) for value in re.findall(
            r"^  - component: \{fileID: (\d+)\}", blocks[game_object][1], re.M)]
        copied.update(components)
        for identity in components:
            if blocks[identity][0] in (4, 224):
                for child in array(blocks[identity][1], "m_Children"):
                    collect(reference(blocks[child][1], "m_GameObject"))

    collect(owner)
    return copied


def validate_selection(path=SCENE):
    blocks = documents(path.read_text(encoding="utf-8"))
    map_id = component(blocks, "SolarSystemMapGraphic")
    views = array(blocks[map_id][1], "systemViews")
    retired = guid("Assets/GameData/Levels/Level6.asset")
    assert not any(f"  level: {{fileID: 11400000, guid: {retired}," in block for _, block in blocks.values())
    for level in LEVELS:
        identity = component(blocks, "SelectionSystemGraphic", guid(level_path(level.number)))
        assert views.count(identity) == 1
        view = blocks[identity][1]
        assert level.description in view
        songs = stages(level)
        assert f"guid: {guid(content_relative(songs[-1].stem + '.asset'))}," in view
        stars = array(view, "stars")
        assert len(stars) == len(songs)
        for star, song in zip(stars, songs):
            assert f"guid: {guid(content_relative(song.stem + '.asset'))}," in blocks[star][1]
            assert song.description in blocks[star][1]
        if level.number == 5:
            plane = blocks[reference(view, "orbitPlane")][1]
            assert "m_LocalScale: {x: 1, y: 0.53, z: 1}" in plane


def install_selection(path=SCENE):
    original = path.read_bytes()
    newline = "\r\n" if b"\r\n" in original else "\n"
    text = original.decode("utf-8").replace("\r\n", "\n")
    blocks = documents(text)
    existing = [f"guid: {guid(level_path(level.number))}," in text for level in LEVELS]
    if any(existing):
        if not all(existing):
            raise ValueError("Chapter 5 has incomplete selection bindings")
        validate_selection(path)
        return
    map_id = component(blocks, "SolarSystemMapGraphic")
    parent = reference(blocks[map_id][1], "systemSpace")
    spacing = float(re.search(r"^  systemSpacing: ([\d.]+)", blocks[map_id][1], re.M)[1])
    retired_id = component(blocks, "SelectionSystemGraphic", guid("Assets/GameData/Levels/Level6.asset"))
    retired_root = reference(blocks[retired_id][1], "m_GameObject")
    retired_blocks = subtree(blocks, retired_root)
    retired_plane = reference(blocks[retired_id][1], "orbitPlane")
    retired_rect = reference(blocks[retired_plane][1], "m_Father")
    retained_views = [view for view in array(blocks[map_id][1], "systemViews") if view != retired_id]
    additions, added_roots, added_views = [], [], []
    for level in LEVELS:
        number = level.number
        template_id = retired_id if number == 5 else component(blocks, "SelectionSystemGraphic",
            guid(f"Assets/GameData/Levels/Chapter3Level{min(number, 3)}.asset"))
        template = blocks[template_id][1]
        root_go = reference(template, "m_GameObject")
        all_stars = array(template, "stars")
        songs = stages(level)
        stars = all_stars if len(all_stars) == len(songs) else all_stars[:3] + all_stars[-1:]
        if len(stars) != len(songs):
            raise ValueError("Chapter 5 needs three orbiting stages and a finale")
        excluded = set()
        for star in set(all_stars) - set(stars):
            excluded.add(reference(blocks[star][1], "m_GameObject"))
            orbit = reference(blocks[star][1], "orbit")
            if orbit:
                excluded.add(reference(blocks[orbit][1], "m_GameObject"))
        omitted = set().union(*(subtree(blocks, owner) for owner in excluded)) if excluded else set()
        copied = subtree(blocks, root_go, excluded)
        identities = {old: 50000 + number * 1000 + index for index, old in enumerate(sorted(copied))}
        if set(identities.values()) & blocks.keys():
            raise ValueError("Chapter 5 selection IDs are already in use")
        old_level = re.search(r"^  level: .*guid: ([0-9a-f]{32})", template, re.M)[1]
        replacements = {old_level: guid(level_path(number))}
        for star, song in zip(stars, songs):
            old_guid = re.search(r"^  track: .*guid: ([0-9a-f]{32})", blocks[star][1], re.M)[1]
            replacements[old_guid] = guid(content_relative(song.stem + '.asset'))
        plane = reference(template, "orbitPlane")
        root_rect = reference(blocks[plane][1], "m_Father")
        if reference(blocks[root_rect][1], "m_Father") != parent:
            raise ValueError("Selection template has a different parent")
        for old in sorted(copied):
            block = re.sub(r"^(--- !u!\d+ &)\d+", lambda m: m[1] + str(identities[old]), blocks[old][1])
            for removed in omitted:
                block = block.replace(f"  - {{fileID: {removed}}}\n", "")
            block = re.sub(r"\{fileID: (\d+)\}", lambda m:
                "{fileID: " + str(identities.get(int(m[1]), int(m[1]))) + "}", block)
            for before, after in replacements.items():
                block = block.replace(before, after)
            if old == root_go:
                block = scalar(block, "m_Name", f"05-{number} {level.title}")
                block = scalar(block, "m_IsActive", "0")
            if old == root_rect:
                position = -spacing * (len(retained_views) + number - 1)
                block = scalar(block, "m_AnchoredPosition", f"{{x: 0, y: {position:g}}}")
                block = scalar(block, "m_LocalPosition", f"{{x: 0, y: {position:g}, z: 0}}")
            if old == template_id:
                block = scalar(block, "summary", json.dumps(level.description))
                block = re.sub(r"^  stars:\n(?:  - .*\n)*", lambda _: "  stars:\n" + "".join(
                    f"  - {{fileID: {identities[star]}}}\n" for star in stars), block, flags=re.M)
            if old == reference(template, "visibility"):
                block = scalar(block, "m_Alpha", "0")
            for star, song in zip(stars, songs):
                if old == star:
                    block = scalar(block, "description", json.dumps(song.description))
                if old == reference(blocks[star][1], "m_GameObject"):
                    block = scalar(block, "m_Name", f"Stage 5-{number}-{song.index} {song.title}")
            additions.append(block)
        added_roots.append(identities[root_rect])
        added_views.append(identities[template_id])
    for identity, field, removed, added in ((parent, "m_Children", retired_rect, added_roots),
                                          (map_id, "systemViews", retired_id, added_views)):
        before = blocks[identity][1]
        after = before.replace(f"  - {{fileID: {removed}}}\n", "")
        after, count = re.subn(rf"(^  {field}:\n(?:  - .*\n)*)", lambda m: m[1] + "".join(
            f"  - {{fileID: {item}}}\n" for item in added), after, flags=re.M)
        if count != 1:
            raise ValueError(f"Missing authored {field}")
        text = text.replace(before, after, 1)
    for identity in retired_blocks:
        text = text.replace(blocks[identity][1], "", 1)
    for index, view in enumerate(retained_views):
        plane = reference(blocks[view][1], "orbitPlane")
        rect = reference(blocks[plane][1], "m_Father")
        before = blocks[rect][1]
        after = scalar(before, "m_AnchoredPosition", f"{{x: 0, y: {-spacing * index:g}}}")
        after = scalar(after, "m_LocalPosition", f"{{x: 0, y: {-spacing * index:g}, z: 0}}")
        text = text.replace(before, after, 1)
    text += "".join(additions)
    with TemporaryDirectory() as temporary:
        candidate = Path(temporary) / "StageSelect.unity"
        candidate.write_text(text, encoding="utf-8")
        validate_selection(candidate)
    if path.read_bytes() != original:
        raise ValueError("StageSelect changed during authoring; no scene changes were written")
    path.write_bytes(text.replace("\n", newline).encode("utf-8"))
