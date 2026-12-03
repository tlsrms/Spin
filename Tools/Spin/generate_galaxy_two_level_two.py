"""Rebuild the authored chapter arrangements; preserve all existing asset IDs."""

from chapter_arrangements import (KEY_LANES, LEVELS as ALL_LEVELS, SONGS, Note as Tap,
                                  chart, hold_notes, score, secondary_notes, validate_score)
from chapter_arrangement_audio import render_audio
from rework_chapters_two_three import metadata_guid, show_for, validate_assets, main
from generate_demo_content import ROOT, guid
from asset_paths import content_path, content_relative

LEVELS = tuple(l for l in ALL_LEVELS if l.chapter == 2 and l.number == 2)
STAGES = tuple(s for l in LEVELS for s in l.stages)
CHAPTER_PATH = "Assets/GameData/Chapters/Chapter2Galaxy.asset"
LEVEL_PATH = LEVELS[0].path
LEVEL_TITLE = LEVELS[0].title
LEVEL_DESCRIPTION = LEVELS[0].description

if __name__ == "__main__":
    main(2, 2)
