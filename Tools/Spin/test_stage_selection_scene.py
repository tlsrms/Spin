"""Checks the authored selection scene without launching Unity or reading generated folders."""
from asset_paths import CHAPTER_DATA, CHAPTER_IDENTITIES, content_path, script_path, content_relative, guid_identity
from pathlib import Path
import math
import json
import re
import unittest

ROOT = Path(__file__).resolve().parents[2]


def field(text, name):
    match = re.search(rf'^ +{re.escape(name)}: (.+)$', text, re.M)
    if not match:
        raise AssertionError(f'Missing {name}')
    return match[1]


def reference(text, name):
    return int(re.search(r'fileID: (\d+)', field(text, name))[1])


def asset_guid(text, name):
    return re.search(r'guid: (\w+)', field(text, name))[1]


def references(text, name):
    match = re.search(rf'^  {re.escape(name)}:\n((?:  - .+\n)*)', text, re.M)
    if not match:
        raise AssertionError(f'Missing {name} array')
    return [int(value) for value in re.findall(r'fileID: (\d+)', match[1])]


def vector(text, name):
    return {key: float(value) for key, value in re.findall(r'(\w+): ([-+.\deE]+)', field(text, name))}


def meta_guid(path):
    return re.search(r'^guid: (\w+)', Path(str(path) + '.meta').read_text(encoding='utf-8'), re.M)[1]


class SelectionSceneChecks(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.scene = (ROOT / 'Assets/Scenes/StageSelect.unity').read_text(encoding='utf-8')
        cls.documents = list(re.finditer(r'^--- !u!(\d+) &(\d+)\n(?:(?!^--- !u!).)*', cls.scene, re.M | re.S))
        cls.blocks = {int(match[2]): match[0] for match in cls.documents}
        cls.types = {int(match[2]): int(match[1]) for match in cls.documents}

    def components(self, script):
        guid = meta_guid(script if isinstance(script, Path) else script_path(script))
        return {id: text for id, text in self.blocks.items() if f'guid: {guid},' in text}

    def rect(self, component):
        go = self.blocks[reference(component, 'm_GameObject')]
        return self.blocks[references(go, 'm_Component')[0]]

    def test_local_references_and_hierarchy(self):
        self.assertEqual(len(self.blocks), len(self.documents), 'Duplicate serialized file IDs')
        for block in self.blocks.values():
            for guid in re.findall(r'guid: (\w+)', block):
                self.assertEqual(len(guid), 32, 'Invalid serialized asset GUID')
            for match in re.finditer(r'\{fileID: (\d+)\}', block):
                if int(match[1]):
                    self.assertIn(int(match[1]), self.blocks, 'Dangling scene reference')
        for id, block in self.blocks.items():
            if self.types[id] == 1:
                for component in references(block, 'm_Component'):
                    self.assertEqual(reference(self.blocks[component], 'm_GameObject'), id)
            if self.types[id] not in (4, 224):
                continue
            children = [] if re.search(r'^  m_Children: \[\]$', block, re.M) else references(block, 'm_Children')
            self.assertEqual(len(children), len(set(children)))
            for child in children:
                self.assertEqual(reference(self.blocks[child], 'm_Father'), id)
            parent = reference(block, 'm_Father')
            if parent:
                self.assertIn(id, references(self.blocks[parent], 'm_Children'))

    def test_catalog_stages_are_authored_once(self):
        catalog = content_path('StageCatalog.asset').read_text(encoding='utf-8')
        chapters = re.findall(r'^  - .*guid: (\w+)', catalog, re.M)
        levels = []
        for chapter_guid in chapters:
            chapter, = [path for path in CHAPTER_DATA.glob('*.asset') if meta_guid(path) == chapter_guid]
            levels.extend(re.findall(r'^  - .*guid: (\w+)', chapter.read_text(encoding='utf-8'), re.M))
        systems = self.components('SelectionSystemGraphic')
        stars = self.components('SelectionStarGraphic')
        orbits = self.components('SelectionOrbitGraphic')
        self.assertEqual(len(systems), len(levels))
        self.assertEqual({asset_guid(system, 'level') for system in systems.values()}, set(levels))
        bound_stars, bound_orbits = [], []
        for level_guid in levels:
            level, = [path for path in (ROOT / 'Assets/GameData/Levels').glob('*.asset') if meta_guid(path) == level_guid]
            tracks = re.findall(r'^  - .*guid: (\w+)', level.read_text(encoding='utf-8'), re.M)
            system = next(system for system in systems.values() if asset_guid(system, 'level') == level_guid)
            stage_ids = references(system, 'stars')
            bound_stars += stage_ids
            self.assertEqual(len(stage_ids), len(tracks))
            self.assertEqual({asset_guid(stars[id], 'track') for id in stage_ids}, set(tracks))
            self.assertEqual(asset_guid(system, 'mainStage'), tracks[-1])
            plane_id = reference(system, 'orbitPlane')
            plane = self.blocks[plane_id]
            squash = vector(plane, 'm_LocalScale')['y']
            self.assertGreater(squash, .3)
            self.assertLess(squash, .8, 'Orbits must be oblique ellipses')
            self.assertNotEqual(vector(plane, 'm_LocalRotation')['z'], 0, 'Orbit plane should also tilt diagonally')
            mains = []
            for stage_id in stage_ids:
                star = stars[stage_id]
                rect = self.rect(star)
                self.assertEqual(reference(rect, 'm_Father'), plane_id)
                # Projection compensation keeps selectable bodies circular.
                scale = vector(rect, 'm_LocalScale')
                self.assertAlmostEqual(scale['x'], scale['y'] * squash, places=5)
                orbit_id = reference(star, 'orbit')
                if field(star, 'mainStage') == '1':
                    mains.append(asset_guid(star, 'track'))
                    self.assertEqual(orbit_id, 0)
                    position = vector(rect, 'm_AnchoredPosition')
                    self.assertEqual((position['x'], position['y']), (0, 0))
                else:
                    self.assertIn(orbit_id, orbits)
                    self.assertGreater(float(field(star, 'orbitalSpeed')), 0, 'Practice stars must orbit')
                    bound_orbits.append(orbit_id)
                    orbit_rect = self.rect(orbits[orbit_id])
                    self.assertEqual(reference(orbit_rect, 'm_Father'), plane_id)
                    radius = vector(orbit_rect, 'm_SizeDelta')['x'] / 2
                    position = vector(rect, 'm_AnchoredPosition')
                    self.assertAlmostEqual(math.hypot(position['x'], position['y']), radius, places=3)
            self.assertEqual(mains, tracks[-1:])
        self.assertCountEqual(bound_stars, list(stars))
        self.assertCountEqual(bound_orbits, list(orbits))

    def test_level_numbers_start_at_one(self):
        chapter = (CHAPTER_DATA / 'Chapter1Galaxy.asset').read_text(encoding='utf-8')
        expected = re.findall(r'^  - .*guid: (\w+)', chapter, re.M)
        self.assertFalse((ROOT / 'Assets/GameData/Levels/Level0.asset').exists())
        for number, (identity, seed) in enumerate(zip(expected, CHAPTER_IDENTITIES), start=1):
            relative = content_relative(f'Level{number}.asset')
            level = ROOT / relative
            self.assertEqual(meta_guid(level), identity, 'Renumbering must preserve chapter references')
            self.assertEqual(field(level.read_text(encoding='utf-8'), 'number'), str(number))
            self.assertEqual(guid_identity(relative), f'Assets/Spin/Content/{seed}.asset')
        second = (ROOT / 'Assets/GameData/Levels/Chapter2Level1.asset').read_text(encoding='utf-8')
        self.assertEqual(field(second, 'number'), '1', 'The second chapter keeps its own first level')

    def test_authored_title_and_independent_galaxy_information(self):
        journey, = self.components(ROOT / 'Assets/Scripts/UI/StageSelection/SelectionJourney.cs').values()
        title = self.blocks[reference(journey, 'title')]
        title_group = self.blocks[reference(title, 'content')]
        info = self.blocks[reference(journey, 'chapterInfo')]
        title_rect, info_rect = self.rect(title_group), self.rect(info)
        design = reference(title, 'design')
        self.assertEqual(reference(title_rect, 'm_Father'), design)
        self.assertEqual(reference(info_rect, 'm_Father'), reference(title, 'host'))
        self.assertNotEqual(reference(title_group, 'm_GameObject'), reference(info, 'm_GameObject'))
        self.assertEqual(vector(info_rect, 'm_AnchorMin'), {'x': 0, 'y': 0})
        self.assertEqual(vector(info_rect, 'm_AnchorMax'), {'x': 1, 'y': 1})
        self.assertEqual(vector(info_rect, 'm_SizeDelta'), {'x': 0, 'y': 0})
        self.assertEqual(vector(info_rect, 'm_AnchoredPosition'), {'x': 0, 'y': 0})

        # No hidden title/stage CanvasGroup may suppress the galaxy labels.
        groups = {reference(block, 'm_GameObject'): identity for identity, block in self.blocks.items()
                  if self.types[identity] == 225}
        ancestor = reference(info_rect, 'm_Father')
        while ancestor:
            self.assertNotIn(reference(self.blocks[ancestor], 'm_GameObject'), groups)
            ancestor = reference(self.blocks[ancestor], 'm_Father')
        root_children = references(self.blocks[reference(title, 'host')], 'm_Children')
        space = self.rect(self.blocks[reference(journey, 'space')])
        space_rect_id = references(self.blocks[reference(space, 'm_GameObject')], 'm_Component')[0]
        info_rect_id = references(self.blocks[reference(info, 'm_GameObject')], 'm_Component')[0]
        self.assertEqual(root_children[-1], info_rect_id)
        self.assertGreater(root_children.index(info_rect_id), root_children.index(space_rect_id))
        info_canvas, = [self.blocks[c] for c in references(self.blocks[reference(info, 'm_GameObject')], 'm_Component')
                       if self.types[c] == 223]
        self.assertEqual(field(info_canvas, 'm_OverrideSorting'), '1')
        root_canvas, = [block for i, block in self.blocks.items() if self.types[i] == 223
                        and reference(block, 'm_GameObject') == reference(title, 'm_GameObject')]
        self.assertGreater(int(field(info_canvas, 'm_SortingOrder')), int(field(root_canvas, 'm_SortingOrder')))
        for binding, font_size in (('chapterNumber', 16), ('chapterName', 32), ('chapterDescription', 18)):
            label = self.blocks[reference(journey, binding)]
            self.assertEqual(field(label, 'm_Enabled'), '1')
            self.assertEqual(field(self.blocks[reference(label, 'm_GameObject')], 'm_IsActive'), '1')
            self.assertEqual(reference(self.rect(label), 'm_Father'), info_rect_id)
            self.assertEqual(field(label, 'm_FontSize'), str(font_size))
            self.assertEqual(reference(label, 'm_Font'), 12800000)
            self.assertEqual(field(label, 'm_VerticalOverflow'), '1')
            self.assertEqual(field(label, 'm_Alignment'), '4')
            self.assertEqual(vector(self.rect(label), 'm_AnchorMin'), {'x': .5, 'y': 0})

        # Verify the screenshot's aspect ratio as well as the reference game view.
        for screen_width, screen_height in ((1548, 848), (1440, 900), (1920, 1080)):
            scale = min(screen_width / 1440, screen_height / 900)
            width, height = screen_width / scale, screen_height / scale
            for binding in ('chapterNumber', 'chapterName', 'chapterDescription'):
                rect = self.rect(self.blocks[reference(journey, binding)])
                position, size = vector(rect, 'm_AnchoredPosition'), vector(rect, 'm_SizeDelta')
                self.assertGreaterEqual(width / 2 + position['x'] - size['x'] / 2, 0)
                self.assertLessEqual(width / 2 + position['x'] + size['x'] / 2, width)
                self.assertGreaterEqual(position['y'] - size['y'] / 2, 0)
                self.assertLessEqual(position['y'] + size['y'] / 2, height)

        title_rect_id = references(self.blocks[reference(title_group, 'm_GameObject')], 'm_Component')[0]
        title_children = references(title_rect, 'm_Children')
        self.assertEqual(len(title_children), 2, 'Only the title and start prompt belong in the title overlay')
        prompt = self.blocks[reference(title, 'prompt')]
        self.assertEqual(reference(self.rect(prompt), 'm_Father'), title_rect_id)
        self.assertEqual(field(prompt, 'm_Text'), '"PRESS ANY KEY OR CLICK"')
        self.assertEqual(field(prompt, 'm_FontSize'), '16')
        for child in title_children:
            owner = self.blocks[reference(self.blocks[child], 'm_GameObject')]
            labels = [self.blocks[c] for c in references(owner, 'm_Component')
                      if 'guid: 5f7201a12d95ffc409449d95f23cf332,' in self.blocks[c]]
            self.assertEqual(len(labels), 1)
            self.assertEqual(reference(labels[0], 'm_Font'), 12800000)

    def test_screen_bindings_and_main_stage_art(self):
        view, = self.components('StageSelectView').values()
        screen = self.blocks[reference(view, 'screen')]
        self.assertIn(reference(view, 'screen'), self.components('StarSystemSelectionScreen'))
        self.assertEqual(self.types[reference(view, 'content')], 225)
        self.assertEqual(self.types[reference(view, 'previewSource')], 82)
        for binding in ('host', 'design', 'stageDetails', 'stageReveal', 'selectionFlash', 'stageBadge', 'stageNumber', 'stageTitle',
                        'stageDescription', 'stageMetadata', 'stageRecord'):
            self.assertNotEqual(reference(screen, binding), 0)
        map = self.blocks[reference(screen, 'map')]
        self.assertCountEqual(references(map, 'systemViews'), list(self.components('SelectionSystemGraphic')))
        expected = [('DawnOrbit', 2), ('LunarCurrent', 4), ('NeonOrbit', 0), ('PrismParade', 1),
                    ('GravityDrive', 3), ('PolarisRally', 5)]
        for stem, style in expected:
            track = content_path(f'{stem}.asset').read_text(encoding='utf-8')
            show = content_path(f'{stem}Show.asset')
            self.assertEqual(asset_guid(track, 'stageShow'), meta_guid(show))
            match = re.search(r'^  style: (\d+)', show.read_text(encoding='utf-8'), re.M)
            self.assertEqual(int(match[1]) if match else 0, style)
            self.assertEqual(sum(asset_guid(system, 'mainStage') == meta_guid(content_path(f'{stem}.asset'))
                                 for system in self.components('SelectionSystemGraphic').values()), 1)

    def test_authored_vertical_orbit_selector(self):
        map, = self.components('SolarSystemMapGraphic').values()
        space = self.blocks[reference(map, 'systemSpace')]
        scale = vector(space, 'm_LocalScale')['x']
        system_ids = references(map, 'systemViews')
        alphas = [float(field(self.blocks[reference(self.blocks[id], 'visibility')], 'm_Alpha'))
                  for id in system_ids]
        self.assertEqual(alphas, [1] + [0] * (len(system_ids) - 1), 'Only the selected system should be visible')
        first = self.blocks[system_ids[0]]
        plane = self.blocks[reference(first, 'orbitPlane')]
        rotation = vector(plane, 'm_LocalRotation')
        tilt = 2 * math.atan2(rotation['z'], rotation['w'])
        squash = vector(plane, 'm_LocalScale')['y']
        radius = float(field(first, 'radius'))
        width = radius * 2 * math.hypot(math.cos(tilt), math.sin(tilt) * squash) * scale
        height = radius * 2 * math.hypot(math.sin(tilt), math.cos(tilt) * squash) * scale
        self.assertGreater(width / 1440, .65, 'The destination should remain large in the overview')
        self.assertLess(width / 1440, 1, 'The outer orbit should remain inside the screen')
        self.assertGreater(height / 900, .6)
        self.assertLess(height / 900, .88, 'Keep room for the edge titles')
        position = vector(space, 'm_AnchoredPosition')
        self.assertLess(position['x'], -250, 'The illustration belongs on the left')
        self.assertLess(position['y'], -80, 'The illustration sits below the page center')
        centers = [vector(self.rect(self.blocks[id]), 'm_AnchoredPosition') for id in system_ids]
        spacing = float(field(map, 'systemSpacing'))
        self.assertEqual({point['x'] for point in centers}, {0}, 'System movement stays vertical')
        self.assertEqual([point['y'] for point in centers], [-index * spacing for index in range(len(centers))])
        self.assertGreater(rotation['z'], 0, 'The long axis rises to the right, as in the sketch')
        screen, = self.components('StarSystemSelectionScreen').values()
        details = self.blocks[reference(screen, 'stageDetails')]
        details_rect = self.rect(details)
        details_rect_id = references(self.blocks[reference(details, 'm_GameObject')], 'm_Component')[0]
        self.assertEqual(reference(details_rect, 'm_Father'), reference(screen, 'design'))
        self.assertGreater(vector(details_rect, 'm_AnchoredPosition')['x'], 300)
        self.assertEqual(float(field(details, 'm_Alpha')), 1, 'The information sheet is visible in the authored scene')
        for label in ('stageNumber', 'stageTitle', 'stageDescription', 'stageMetadata', 'stageRecord'):
            self.assertEqual(reference(self.rect(self.blocks[reference(screen, label)]), 'm_Father'), details_rect_id)
        self.assertIn(reference(screen, 'stageReveal'), self.components('StageSelectionRevealGraphic'))
        self.assertEqual(reference(self.rect(self.blocks[reference(screen, 'stageReveal')]), 'm_Father'), details_rect_id)
        self.assertEqual(reference(self.rect(self.blocks[reference(screen, 'stageBadge')]), 'm_Father'), details_rect_id)
        flash_id = reference(screen, 'selectionFlash')
        self.assertIn(flash_id, self.components('StageSelectionFlashGraphic'))
        flash_rect = self.rect(self.blocks[flash_id])
        self.assertEqual(reference(flash_rect, 'm_Father'), reference(screen, 'host'))
        self.assertEqual(vector(flash_rect, 'm_AnchorMin'), {'x': 0, 'y': 0})
        self.assertEqual(vector(flash_rect, 'm_AnchorMax'), {'x': 1, 'y': 1})
        number = self.blocks[reference(screen, 'stageNumber')]
        self.assertEqual(field(number, 'm_FontSize'), '24')
        self.assertEqual(field(number, 'm_Text'), '"LEVEL 01"')
        self.assertIn('0:20  |  0%', field(self.blocks[reference(screen, 'stageMetadata')], 'm_Text'))
        host_owner = reference(self.blocks[reference(screen, 'host')], 'm_GameObject')
        backgrounds = [text for text in self.blocks.values() if 'guid: fe87c0e1cc204ed48ad3b37840f39efc,' in text
                       and reference(text, 'm_GameObject') == host_owner]
        self.assertEqual(len(backgrounds), 0, 'The stage overlay must leave the shared galaxy background visible')
        self.assertGreater(vector(number, 'm_Color')['r'], .8, 'The large number needs light text on the dark background')
        for star in self.components('SelectionStarGraphic').values():
            description = json.loads(field(star, 'description'))
            self.assertGreater(len(description), 20, 'Each stage needs an authored explanation')
        for system in self.components('SelectionSystemGraphic').values():
            self.assertGreater(len(json.loads(field(system, 'summary'))), 20, 'System selection needs a temporary blurb too')
            self.assertGreater(float(field(system, 'decorationStrength')), 0)
        json.loads(field(self.blocks[reference(screen, 'stageDescription')], 'm_Text'))

    def test_description_area_and_atmosphere_material(self):
        screen, = self.components('StarSystemSelectionScreen').values()
        description = self.blocks[reference(screen, 'stageDescription')]
        self.assertEqual(field(description, 'm_Enabled'), '1')
        self.assertEqual(field(description, 'm_VerticalOverflow'), '1', 'Wrapped lines must not be truncated')
        self.assertEqual(field(description, 'm_HorizontalOverflow'), '0')
        self.assertEqual(field(description, 'm_Alignment'), '0')
        self.assertGreaterEqual(int(field(description, 'm_FontSize')), 18)
        color = vector(description, 'm_Color')
        self.assertGreaterEqual(color['r'], .7, 'Body copy needs enough contrast against the dark background')
        self.assertEqual(color['a'], 1)
        rect = self.rect(description)
        size = vector(rect, 'm_SizeDelta')
        self.assertGreaterEqual(size['x'], 330)
        self.assertGreaterEqual(size['y'], 120)
        self.assertEqual(vector(rect, 'm_Pivot'), {'x': 0, 'y': 1})
        top = vector(rect, 'm_AnchoredPosition')['y']
        metadata = self.rect(self.blocks[reference(screen, 'stageMetadata')])
        metadata_bottom = vector(metadata, 'm_AnchoredPosition')['y'] - vector(metadata, 'm_SizeDelta')['y'] / 2
        self.assertLess(top, metadata_bottom - 20, 'Descriptions should sit clearly below the stats')
        self.assertGreater(top - size['y'], -350, 'Keep the description above the controls')

        material = content_path('StageSelectionAtmosphere.mat')
        material_guid = meta_guid(material)
        shader = ROOT / 'Assets/Shaders/SelectionAtmosphere.shader'
        self.assertEqual(asset_guid(material.read_text(encoding='utf-8'), 'm_Shader'), meta_guid(shader))
        for script in ('SolarSystemMapGraphic', 'SelectionSystemGraphic', 'SelectionStarGraphic',
                       'StageSelectionFlashGraphic', 'StageSelectionRevealGraphic'):
            for component in self.components(script).values():
                self.assertEqual(asset_guid(component, 'm_Material'), material_guid,
                                 f'{script} needs the material that renders smooth glow UVs')

    def test_fresh_systems_reveal_only_the_outer_orbit(self):
        stars = self.components('SelectionStarGraphic')
        orbits = self.components('SelectionOrbitGraphic')
        for system in self.components('SelectionSystemGraphic').values():
            radii = []
            for index, star_id in enumerate(references(system, 'stars')):
                star = stars[star_id]
                go = self.blocks[reference(star, 'm_GameObject')]
                self.assertEqual(field(go, 'm_IsActive'), str(int(index == 0)),
                                 'Only the first stage is initially open; saved progress reveals inner stars at runtime')
                orbit_id = reference(star, 'orbit')
                if not orbit_id:
                    continue
                orbit = orbits[orbit_id]
                orbit_go = self.blocks[reference(orbit, 'm_GameObject')]
                self.assertEqual(field(orbit_go, 'm_IsActive'), str(int(index == 0)))
                radii.append(vector(self.rect(orbit), 'm_SizeDelta')['x'] / 2)
            self.assertEqual(radii, sorted(radii, reverse=True), 'Progression must reveal orbits from outside to inside')

    def test_debug_controls_have_a_complete_pointer_path(self):
        screen, = self.components('StarSystemSelectionScreen').values()
        view, = self.components('StageSelectView').values()
        panel_ids = set()
        for binding in ('debugClearLess', 'debugClearMore', 'debugClearAll', 'debugRestoreSaved'):
            button = self.blocks[reference(screen, binding)]
            self.assertIn('guid: 4e29b1a8efbd4b44bb3f3716e73f07ff,', button)
            self.assertEqual(field(button, 'm_Mode'), '0', 'Debug buttons must not consume W/S navigation')
            image = self.blocks[reference(button, 'm_TargetGraphic')]
            self.assertEqual(field(image, 'm_RaycastTarget'), '1')
            panel_ids.add(reference(self.rect(button), 'm_Father'))
        self.assertEqual(len(panel_ids), 1)
        panel = self.blocks[panel_ids.pop()]
        self.assertEqual(field(self.blocks[reference(panel, 'm_GameObject')], 'm_IsActive'), '1')
        self.assertEqual(reference(panel, 'm_Father'), reference(screen, 'design'))
        self.assertEqual(vector(panel, 'm_AnchorMin'), {'x': 1, 'y': 1})
        self.assertEqual(vector(panel, 'm_Pivot'), {'x': 1, 'y': 1})
        label = self.blocks[reference(screen, 'debugProgress')]
        self.assertEqual(reference(self.rect(label), 'm_Father'), int(re.search(r'&(\d+)', panel)[1]))
        content = self.blocks[reference(view, 'content')]
        self.assertEqual(field(content, 'm_Interactable'), '1')
        self.assertEqual(field(content, 'm_BlocksRaycasts'), '1')
        raycasters = [block for block in self.blocks.values() if 'guid: dc42784cf147c0c48a680349fa168899,' in block]
        self.assertEqual(len(raycasters), 1)
        self.assertEqual(reference(raycasters[0], 'm_GameObject'), reference(view, 'm_GameObject'))
        self.assertEqual(field(raycasters[0], 'm_Enabled'), '1')
        events = [block for block in self.blocks.values() if 'guid: 76c392e42b5098c458856cdf6ecaaaa1,' in block]
        modules = [block for block in self.blocks.values() if 'guid: 01614664b831546d2ae94a42149d80ac,' in block]
        self.assertEqual(len(events), 1)
        self.assertEqual(len(modules), 1)
        self.assertEqual(field(modules[0], 'm_Enabled'), '1')
        menu_input, = self.components(ROOT / 'Assets/Scripts/Input/SelectionMenuInput.cs').values()
        self.assertEqual(self.blocks[reference(menu_input, 'pointerInput')], modules[0])
        self.assertEqual(reference(events[0], 'm_GameObject'), reference(modules[0], 'm_GameObject'))
        self.assertEqual(field(events[0], 'm_sendNavigationEvents'), '0')


if __name__ == '__main__':
    unittest.main(verbosity=2)
