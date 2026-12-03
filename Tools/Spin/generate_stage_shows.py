"""Rebuild FIRST ORBIT (Chapter 2) shows and references, without changing music or notes.

Shared by the lesson/finale generators. Uses only Python's standard library;
running this file never starts Unity. Custom show edits will be overwritten.
"""

from asset_paths import content_path, content_relative, ensure_content_directories
from dataclasses import dataclass
from enum import IntEnum
import re
from typing import NamedTuple

from generate_demo_content import guid


# Match the two note lanes; saturated orange is reserved for stronger accents.
IVORY = (.90, .89, .85)
AMBER = (.95, .73, .38)
ORANGE = (1.0, .50, .16)
WHITE = (.98, .96, .91)
EMBER = (.65, .36, .16)

# Shared boundaries keep the finale's chart, arrangement and show on the same bar grid.
FINALE_EXTENSION_BAR = 60
FINALE_SURGE_BAR = 64
FINALE_PEAK_BAR = 68
FINALE_RELEASE_BAR = 72
FINALE_RESOLVE_BAR = 78
FINALE_END_BAR = 80


class Section(NamedTuple):
    bar: int
    name: str
    energy: float
    tunnel: float = 0
    rays: float = 0
    waves: float = 0
    primary: tuple = IVORY
    secondary: tuple = AMBER
    corona: float = 0
    brightness: float = 1
    blend_beats: float = -1  # Negative uses the show's default transition duration.
    skyline: float = 0
    prisms: float = 0
    confetti: float = 0
    nebula: float = 0
    aurora: float = 0
    stardust: float = 0
    accretion: float = 0
    debris: float = 0
    jets: float = 0


class BackdropStyle(IntEnum):
    ORBIT = 0
    PRISM_CITY = 1
    DAWN_NEBULA = 2
    GRAVITY_DRIVE = 3
    LUNAR_CURRENT = 4
    PULSAR_RIFT = 5


# Bar positions and energy also drive the existing finale's music arrangement.
FINALE_SECTIONS = (
    Section(0, "Ignition", .25, .15, 0, .6, IVORY, AMBER, .35),
    Section(8, "Lift", .55, .45, .35, .45, AMBER, IVORY, .65),
    Section(16, "First drop", .85, 1, .7, .2, ORANGE, WHITE, 1),
    Section(32, "Weightless", .18, .05, 0, 1, IVORY, EMBER, .2),
    Section(40, "Second lift", .65, .55, .55, .4, AMBER, ORANGE, .75),
    Section(48, "Supernova", 1, 1, 1, .3, ORANGE, WHITE, 1, brightness=.82),
    Section(FINALE_EXTENSION_BAR, "Afterburner", 1, 1, .85, .5, AMBER, WHITE, 1, brightness=.9),
    Section(FINALE_SURGE_BAR, "Overdrive", 1, 1, 1, .65, ORANGE, WHITE, 1, brightness=.95),
    Section(FINALE_PEAK_BAR, "Zenith", 1, 1, 1, .85, WHITE, ORANGE, 1),
    Section(FINALE_RELEASE_BAR, "Release", .08, 0, 0, .3, IVORY, EMBER, 0,
            brightness=.32, blend_beats=.25),
    Section(76, "Drift", .06, 0, 0, .2, IVORY, EMBER, 0, brightness=.25),
    Section(FINALE_RESOLVE_BAR, "Home", 0, 0, 0, .1, EMBER, IVORY, 0, brightness=.18),
)


@dataclass(frozen=True)
class Show:
    intensity: float
    density: float
    motion: float
    sections: tuple
    fade_out_seconds: float = 2
    style: BackdropStyle = BackdropStyle.ORBIT


SHOWS = {
    "FirstContact": Show(.50, .16, .30, (
        Section(0, "First light - F", .35, waves=.25),
        Section(4, "Amber response - J", .42, waves=.35, primary=AMBER, secondary=IVORY),
        Section(8, "Settle", .10, waves=.15),
    )),
    "BackAndForth": Show(.60, .26, .40, (
        Section(0, "Exchange", .38, waves=.40),
        Section(4, "Crossing ribbons", .46, waves=.55, primary=AMBER, secondary=IVORY),
        Section(8, "Return", .50, waves=.65),
        Section(12, "Settle", .10, waves=.20),
    )),
    "DoubleStep": Show(.70, .38, .50, (
        Section(0, "Alternating pulse", .42, tunnel=.08, waves=.35, corona=.15),
        Section(4, "Double F", .48, tunnel=.16, waves=.35, corona=.25),
        Section(8, "Double J", .54, tunnel=.22, waves=.40, primary=AMBER, secondary=IVORY, corona=.32),
        Section(12, "Join the pulse", .58, tunnel=.25, waves=.45, corona=.40),
        Section(16, "Settle", .10, waves=.20),
    )),
    "Offbeat": Show(.78, .50, .60, (
        Section(0, "Offbeat flow", .46, tunnel=.12, waves=.55, corona=.20),
        Section(4, "Ribbon lift", .52, tunnel=.18, rays=.12, waves=.70, corona=.30),
        Section(8, "Shift", .58, tunnel=.22, rays=.18, waves=.65, primary=AMBER, secondary=IVORY, corona=.40),
        Section(12, "Warm current", .64, tunnel=.28, rays=.24, waves=.75, primary=AMBER, secondary=ORANGE, corona=.48),
        Section(16, "Settle", .12, waves=.25),
    )),
    "Together": Show(.85, .65, .70, (
        Section(0, "Meet", .50, tunnel=.20, rays=.10, waves=.45, corona=.30),
        Section(4, "Weave", .56, tunnel=.30, rays=.20, waves=.50, corona=.40),
        Section(8, "Gather", .62, tunnel=.38, rays=.28, waves=.50, primary=AMBER, secondary=IVORY, corona=.50),
        Section(12, "Short burst", .70, tunnel=.45, rays=.38, waves=.40, primary=ORANGE, secondary=IVORY, corona=.60),
        Section(16, "Together", .74, tunnel=.50, rays=.45, waves=.55, primary=AMBER, secondary=WHITE, corona=.65),
        Section(20, "Settle", .14, waves=.25),
    )),
    "NeonOrbit": Show(1, 1, 1, FINALE_SECTIONS, fade_out_seconds=3.75),
}


def write_stage_show(stem, show=None):
    """Write a named FIRST ORBIT show or an explicitly supplied chapter arrangement."""
    show = SHOWS[stem] if show is None else show
    show_stem = f"{stem}Show"
    relative = content_relative(f"{show_stem}.asset")
    text = f"""%YAML 1.1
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
  m_Script: {{fileID: 11500000, guid: {guid('Assets/Scripts/Data/SpinStageShow.cs')}, type: 3}}
  m_Name: {show_stem}
  m_EditorClassIdentifier:
  style: {int(show.style)}
  intensity: {show.intensity}
  density: {show.density}
  motion: {show.motion}
  fadeOutSeconds: {show.fade_out_seconds}
  blendBeats: 2
  cues:
"""
    for section in show.sections:
        text += f"  - beat: {section.bar * 4}\n    section: {section.name}\n"
        for key in ("primary", "secondary"):
            rgb = getattr(section, key)
            text += f"    {key}: {{r: {rgb[0]}, g: {rgb[1]}, b: {rgb[2]}, a: 1}}\n"
        for key in ("energy", "tunnel", "rays", "waves", "corona", "brightness", "skyline", "prisms", "confetti",
                    "nebula", "aurora", "stardust", "accretion", "debris", "jets"):
            text += f"    {key}: {getattr(section, key)}\n"
        text += f"    blendBeats: {section.blend_beats}\n"
    ensure_content_directories()
    content_path(f"{show_stem}.asset").write_text(text, encoding="utf-8")
    meta = content_path(f"{show_stem}.asset.meta")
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
    return show_stem


def connect_existing_track(stem, show_stem):
    path = content_path(f"{stem}.asset")
    # Preserve the existing file's line endings and all fields except Stage Show.
    text = path.read_bytes().decode("utf-8")
    newline = "\r\n" if "\r\n" in text else "\n"
    reference = ("  stageShow: {fileID: 11400000, guid: " +
                 guid(content_relative(f"{show_stem}.asset")) + ", type: 2}")
    if re.search(r"^  stageShow:", text, re.M):
        text = re.sub(r"^  stageShow:[^\r\n]*", lambda _: reference, text, count=1, flags=re.M)
    else:
        text, count = re.subn(r"^  bpm:", lambda _: reference + newline + "  bpm:", text, count=1, flags=re.M)
        if count != 1:
            raise ValueError(f"Missing BPM field in {path}")
    path.write_bytes(text.encode("utf-8"))


def main():
    for stem in SHOWS:
        if not content_path(f"{stem}.asset").is_file():
            raise FileNotFoundError(f"Generate the track first: {stem}")
    for stem in SHOWS:
        connect_existing_track(stem, write_stage_show(stem))
        print(f"{stem}: show generated and connected")
    print("Music, chart notes and timing settings preserved. Unity was not started.")


if __name__ == "__main__":
    main()
