"""Role-based asset locations shared by content generators and checks."""

from pathlib import Path


ROOT = Path(__file__).resolve().parents[2]
CHAPTER_DATA = ROOT / "Assets/GameData/Chapters"
CONTENT_DIRECTORIES = (
    "Assets/Audio/Music",
    "Assets/Audio/SFX",
    "Assets/GameData/Tracks",
    "Assets/GameData/Chapters",
    "Assets/GameData/Levels",
    "Assets/GameData/StageShows",
    "Assets/GameData/Catalogs",
)
FEEDBACK_SOUNDS = frozenset(("CountIn", "HitF", "HitJ", "Miss", "PerfectAccent"))

# Logical stems stay stable for generated charts; audio filenames match the
# stage number and title shown in stage selection.
MUSIC_FILENAMES = {
    "PrismEcho": "3-1-1 PRISM ECHO",
    "SplitLumen": "3-1-2 SPLIT LUMEN",
    "PhasePair": "3-1-3 PHASE PAIR",
    "GlassBloom": "3-1-4 GLASS BLOOM",
    "DuetWake": "3-2-1 DUET WAKE",
    "AmberLock": "3-2-2 AMBER LOCK",
    "SolarTwins": "3-2-3 SOLAR TWINS",
    "TwinHorizon": "3-2-4 TWIN HORIZON",
    "RelayLines": "3-3-1 RELAY LINES",
    "OppositeEnds": "3-3-2 OPPOSITE ENDS",
    "TwinRelay": "3-3-3 TWIN RELAY",
    "Crossfire": "3-3-4 CROSSFIRE",
    "AnchoredEcho": "3-4-1 ANCHORED ECHO",
    "SustainDoubles": "3-4-2 SUSTAIN DOUBLES",
    "CounterWeight": "3-4-3 COUNTERWEIGHT",
    "LatticeDrive": "3-4-4 LATTICE DRIVE",
    "TripleCurrent": "3-5-1 TRIPLE CURRENT",
    "FusionPulse": "3-5-2 FUSION PULSE",
    "TwinEngine": "3-5-3 TWIN ENGINE",
    "BinaryBloom": "3-5-4 BINARY BLOOM",
    "EmeraldSignal": "5-1-1 EMERALD SIGNAL",
    "MintReply": "5-1-2 MINT REPLY",
    "VerdantSteps": "5-1-3 VERDANT STEPS",
    "EmeraldHorizon": "5-1-4 EMERALD HORIZON",
    "JadeAnchor": "5-2-1 JADE ANCHOR",
    "CompanionGlow": "5-2-2 COMPANION GLOW",
    "ScarletOrbit": "5-2-3 SCARLET ORBIT",
    "FourfoldBloom": "5-2-4 FOURFOLD BLOOM",
    "InnerSwitch": "5-3-1 INNER SWITCH",
    "ViridianArc": "5-3-2 VIRIDIAN ARC",
    "MirroredCurrent": "5-3-3 MIRRORED CURRENT",
    "AuroraRelay": "5-3-4 AURORA RELAY",
    "LuminousRelay": "5-4-1 LUMINOUS RELAY",
    "PrismaticReturn": "5-4-2 PRISMATIC RETURN",
    "EventideDrive": "5-4-3 EVENTIDE DRIVE",
    "ConvergentLight": "5-4-4 CONVERGENT LIGHT",
    "RiftAwakening": "5-5-1 RIFT AWAKENING",
    "VioletCascade": "5-5-2 VIOLET CASCADE",
    "PulsarReunion": "5-5-3 PULSAR REUNION",
    "SpinTogether": "5-5-4 SPIN TOGETHER",
    "FirstReversal": "4-1-1 FIRST REVERSAL",
    "AmberTurn": "4-1-2 AMBER TURN",
    "MirrorStep": "4-1-3 MIRROR STEP",
    "ReversalSpark": "4-1-4 REVERSAL SPARK",
    "SwappedAnchor": "2-4-1 SWAPPED ANCHOR",
    "RedlineRelay": "2-4-2 REDLINE RELAY",
    "TwinCompass": "2-4-3 TWIN COMPASS",
    "ShiftedCurrent": "2-4-4 SHIFTED CURRENT",
    "OrbitCrossover": "2-5-1 ORBIT CROSSOVER",
    "ScarletAcceleration": "2-5-2 SCARLET ACCELERATION",
    "StarboardSurge": "2-5-3 STARBOARD SURGE",
    "PolarisRally": "2-5-4 POLARIS RALLY",
    "CyanEcho": "2-1-1 CYAN ECHO",
    "CrimsonAnswer": "2-1-2 CRIMSON ANSWER",
    "ParallelSteps": "2-1-3 PARALLEL STEPS",
    "DualHorizon": "2-1-4 DUAL HORIZON",
    "RedThread": "2-2-1 RED THREAD",
    "AmberRelay": "2-2-2 AMBER RELAY",
    "SignalWeave": "2-2-3 SIGNAL WEAVE",
    "CrimsonCurrent": "2-2-4 CRIMSON CURRENT",
    "RubySteps": "2-3-1 RUBY STEPS",
    "ScarletFlow": "2-3-2 SCARLET FLOW",
    "SignalBloom": "2-3-3 SIGNAL BLOOM",
    "TwinSignalFinale": "2-3-4 TWIN SIGNAL FINALE",
    "FirstSustain": "2-1-1 FIRST SUSTAIN",
    "AmberSustain": "2-1-2 AMBER SUSTAIN",
    "AlternatingArcs": "2-1-3 ALTERNATING ARCS",
    "HeldHorizon": "2-1-4 HELD HORIZON",
    "LongerLight": "2-2-1 LONGER LIGHT",
    "AmberAnchor": "2-2-2 AMBER ANCHOR",
    "OrbitCompanion": "2-2-3 ORBIT COMPANION",
    "LinkedOrbits": "2-2-4 LINKED ORBITS",
    "WideArc": "2-3-1 WIDE ARC",
    "FullRevolution": "2-3-2 FULL REVOLUTION",
    "BalancedOrbit": "2-3-3 BALANCED ORBIT",
    "SustainedDawn": "2-3-4 SUSTAINED DAWN",
    "FirstSignal": "1-1-1 FIRST SIGNAL",
    "SmallLeap": "1-1-2 SMALL LEAP",
    "SharedLight": "1-1-3 SHARED LIGHT",
    "DawnOrbit": "1-1-4 DAWN ORBIT",
    "MoonlitSteps": "1-2-1 MOONLIT STEPS",
    "TidalPairs": "1-2-2 TIDAL PAIRS",
    "SilverStream": "1-2-3 SILVER STREAM",
    "LunarHarmony": "1-2-4 LUNAR HARMONY",
    "LunarCurrent": "1-2-5 LUNAR CURRENT",
    "FirstContact": "1-3-1 FIRST CONTACT",
    "BackAndForth": "1-3-2 BACK AND FORTH",
    "DoubleStep": "1-3-3 DOUBLE STEP",
    "Offbeat": "1-3-4 OFFBEAT",
    "Together": "1-3-5 TOGETHER",
    "NeonOrbit": "1-3-6 NEON ORBIT",
    "SidewalkSkip": "1-4-1 SIDEWALK SKIP",
    "DoubleBounce": "1-4-2 DOUBLE BOUNCE",
    "PrismChase": "1-4-3 PRISM CHASE",
    "PocketSpark": "1-4-4 POCKET SPARK",
    "TogetherWeGlow": "1-4-5 TOGETHER WE GLOW",
    "PrismParade": "1-4-6 PRISM PARADE",
    "GravityWake": "1-5-1 GRAVITY WAKE",
    "IonSwitch": "1-5-2 ION SWITCH",
    "PulseRelay": "1-5-3 PULSE RELAY",
    "CoreResonance": "1-5-4 CORE RESONANCE",
    "GravityDrive": "1-5-5 GRAVITY DRIVE",
    "RiftSignal": "1-6-1 RIFT SIGNAL",
    "PhaseShift": "1-6-2 PHASE SHIFT",
    "FlareRun": "1-6-3 FLARE RUN",
    "ShatteredPulse": "1-6-4 SHATTERED PULSE",
    "PulsarRift": "1-6-5 PULSAR RIFT",
    # Authored tracks that are not registered in the current chapter catalog.
    "SteadyPulse": "STEADY PULSE",
    "TwinLights": "TWIN LIGHTS",
}
MUSIC_IDENTITIES = {filename: stem for stem, filename in MUSIC_FILENAMES.items()}

# These are UUID seeds, not load paths. Preserve them across folder changes so
# regenerating content keeps scene references and saved progress identities.
CHAPTER_IDENTITIES = (
    "DawnOrbitChapter", "LunarCurrentChapter", "Chapter0", "Chapter1",
    "GravityDriveChapter", "PulsarRiftChapter",
)
SCRIPT_GROUPS = {
    "Data": ("Data", ("SpinChapter", "SpinStageCatalog", "SpinStageShow", "SpinTrack")),
    "Gameplay": ("Gameplay", ("GameplayStageFlow", "RhythmSession", "RhythmTypes", "SweepGeometry")),
    "Progress": ("Gameplay", ("StageProgressRecord", "StageProgressStore")),
    "StageSelection": ("Gameplay", ("StageSelectionModel", "StageSelectionNavigator", "StageSelectionState")),
    "Input": ("Input", ("RhythmKeyboardInput",)),
    "Audio": ("Presentation", ("RhythmHitAudio",)),
    "UI/Gameplay": ("Presentation", (
        "GameplayStatsHud", "JudgementPalette", "RhythmGameView", "StageProgressBar",
        "TimingHistoryPanel", "TimingOffsetControl",
    )),
    "UI/StageSelection": ("Presentation", (
        "SelectionOrbitGraphic", "SelectionSpaceArt", "SelectionStarGraphic", "SelectionSystemArt",
        "SelectionSystemGraphic", "SolarSystemMapGraphic", "StageRecordGraphic",
        "StageSelectionFlashGraphic", "StageSelectionRevealGraphic", "StageSelectView",
        "StarSystemSelectionScreen",
    )),
    "Rendering/Orbit": ("Presentation", (
        "NoteJudgementPool", "OrbitBoardEffects", "OrbitBoardGraphic", "OrbitMesh",
    )),
    "Rendering/Backgrounds": ("Presentation", (
        "DawnNebulaBackdrop", "GravityDriveBackdrop", "LunarCurrentBackdrop", "PrismCityBackdrop",
        "PulsarRiftBackdrop", "StageBackdropGraphic", "StageShowController",
    )),
}
SCRIPT_LOCATIONS = {
    stem: (group, previous)
    for group, (previous, stems) in SCRIPT_GROUPS.items()
    for stem in stems
}


def script_relative(stem):
    group, _ = SCRIPT_LOCATIONS[stem]
    return f"Assets/Scripts/{group}/{stem}.cs"


def script_path(stem):
    return ROOT / script_relative(stem)


def content_relative(filename):
    """Resolve a generated asset name, including an optional .meta suffix."""
    if Path(filename).name != filename:
        raise ValueError(f"Expected an asset filename: {filename}")
    name = filename.removesuffix(".meta")
    if name.endswith(".wav"):
        folder = "Audio/SFX" if Path(name).stem in FEEDBACK_SOUNDS else "Audio/Music"
        if folder == "Audio/Music":
            stem = MUSIC_FILENAMES.get(Path(name).stem, Path(name).stem)
            filename = stem + ".wav" + (".meta" if filename.endswith(".meta") else "")
    elif name.endswith(".mat"):
        folder = "Materials"
    elif name.endswith(".asset"):
        if name == "StageCatalog.asset":
            folder = "GameData/Catalogs"
        elif name.endswith("Show.asset"):
            folder = "GameData/StageShows"
        elif name.startswith("Level"):
            folder = "GameData/Levels"
        elif name.startswith("Chapter") or name.endswith("Chapter.asset"):
            folder = "GameData/Chapters"
        else:
            folder = "GameData/Tracks"
    else:
        raise ValueError(f"Unsupported generated asset: {filename}")
    return f"Assets/{folder}/{filename}"


def content_path(filename):
    return ROOT / content_relative(filename)


def ensure_content_directories():
    for relative in CONTENT_DIRECTORIES:
        (ROOT / relative).mkdir(parents=True, exist_ok=True)


def guid_identity(relative_path):
    """Map current asset paths to their original, stable UUID seeds."""
    relative = str(relative_path).replace("\\", "/")
    path = Path(relative)
    if relative.startswith("Assets/Scripts/") and path.suffix == ".cs":
        _, previous = SCRIPT_LOCATIONS[path.stem]
        if relative != script_relative(path.stem):
            raise ValueError(f"Unexpected script location: {relative}")
        return f"Assets/Spin/Runtime/{previous}/{path.name}"
    if relative.startswith("Assets/GameData/Chapters/"):
        for number, identity in enumerate(CHAPTER_IDENTITIES):
            if path.name == f"Chapter{number}.asset":
                return f"Assets/Spin/Content/{identity}.asset"
    if relative.startswith("Assets/GameData/Levels/"):
        for number, identity in enumerate(CHAPTER_IDENTITIES, start=1):
            if path.name == f"Level{number}.asset":
                return f"Assets/Spin/Content/{identity}.asset"
    if relative.startswith("Assets/Audio/Music/") and path.suffix == ".wav":
        stem = MUSIC_IDENTITIES.get(path.stem, path.stem)
        return f"Assets/Spin/Content/{stem}.wav"
    if relative.startswith(("Assets/Audio/", "Assets/GameData/", "Assets/Materials/")):
        return f"Assets/Spin/Content/{path.name}"
    if relative == "Assets/Shaders/SelectionAtmosphere.shader":
        return "Assets/Spin/Runtime/Presentation/SelectionAtmosphere.shader"
    return relative
