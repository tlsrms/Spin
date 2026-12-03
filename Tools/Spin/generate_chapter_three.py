"""Generate Chapter 3's six tracks, original WAVs, shows and chapter/catalog links.

Usage: python -B Tools/Spin/generate_chapter_three.py [--validate-only | --shows-only]
Requires NumPy. Does not launch Unity. Only Chapter 3's named generated assets
are overwritten; the catalog receives one idempotent chapter reference.
"""

from asset_paths import content_path, content_relative, ensure_content_directories, script_relative
import argparse
from collections import Counter
import re
import wave

import numpy as np

from chapter_three_audio import render_audio
from chapter_three_score import FINALE, LESSONS, PHRASES, STAGES, chart, score
from generate_demo_content import ROOT, RATE, guid, write_audio_meta, write_track
from generate_stage_shows import write_stage_show
from chapter_catalog import CHAPTERS, register_catalog, verify_guid, write_chapter as write_numbered_chapter, validate_chapter

CHAPTER_PATH = CHAPTERS[3].path
CHAPTER_GUID = CHAPTERS[3].asset_guid
CATALOG = content_path("StageCatalog.asset")


def require(condition, message):
    if not condition:
        raise ValueError(message)


def validate_score():
    practiced = {passage.phrase for stage in LESSONS for passage in stage.passages}
    performed = {passage.phrase for passage in FINALE.passages}
    require(practiced <= performed, "Every practiced phrase must occur in the finale")
    require(performed - practiced == {"breathe", "resolve"}, "Unpracticed finale patterns")
    for name, bars in PHRASES.items():
        require(len(bars) == 4, f"{name}: phrases must span four bars")
        for notes in bars:
            require(all(0 <= note.tick < 16 and note.lane in (0, 1) and 0 < note.midi < 128
                        for note in notes), f"{name}: invalid local note")
    for stage in STAGES:
        notes = list(score(stage))
        events = chart(stage)
        require(events == sorted(events), f"{stage.stem}: unsorted chart")
        require(len(events) == len(set(events)), f"{stage.stem}: duplicate lane/beat")
        require(notes[-1].tick / 4 * 60 / stage.bpm + .05 < stage.duration,
                f"{stage.stem}: final judgement extends past the audio")
        unique_beats = sorted({beat for beat, _ in events})
        require(min(b - a for a, b in zip(unique_beats, unique_beats[1:])) >= .25,
                f"{stage.stem}: rhythm exceeds sixteenths")
        for lane in (0, 1):
            beats = [beat for beat, hand in events if hand == lane]
            require(min(b - a for a, b in zip(beats, beats[1:])) >= .5,
                    f"{stage.stem}: repeated-hand sixteenths")
        cues = stage.show.sections
        require(cues[0].bar == 0 and all(a.bar < b.bar for a, b in zip(cues, cues[1:])),
                f"{stage.stem}: unordered show")
        require(cues[-1].bar < stage.bars, f"{stage.stem}: show ends after the audio")
        for cue in cues:
            require(all(0 <= getattr(cue, field) <= 1
                        for field in ("energy", "tunnel", "rays", "waves", "corona", "brightness",
                                      "skyline", "prisms", "confetti")),
                    f"{stage.stem}: show value out of range")


def registered_catalog(text):
    return register_catalog(text, 3)


def preflight():
    for script in ("SpinTrack", "SpinChapter", "SpinStageShow"):
        verify_guid(script_relative(script))
    if (ROOT / (CHAPTER_PATH + ".meta")).exists():
        verify_guid(CHAPTER_PATH, CHAPTER_GUID)
    relatives = []
    for stage in STAGES:
        relatives.extend(content_relative(f"{stage.stem}{suffix}")
                         for suffix in (".asset", ".wav", "Show.asset"))
    for relative in relatives:
        if (ROOT / (relative + ".meta")).exists():
            verify_guid(relative)
    registered_catalog(CATALOG.read_bytes().decode("utf-8"))


def write_chapter():
    write_numbered_chapter(3, [stage.stem for stage in STAGES])


def validate_assets(check_catalog=True):
    validate_score()
    for stage in STAGES:
        for suffix in (".asset", ".wav", "Show.asset"):
            verify_guid(content_relative(f"{stage.stem}{suffix}"))
        track = content_path(f"{stage.stem}.asset").read_text(encoding="utf-8")
        serialized = [(float(beat), int(lane)) for beat, lane in
                      re.findall(r"  - beat: ([\d.]+)\n    lane: (\d+)", track)]
        require(serialized == chart(stage), f"{stage.stem}: serialized chart differs from score")
        for field, value in (("bpm", stage.bpm), ("firstBeatOffset", 0), ("beatsPerRevolution", 4),
                             ("countInBeats", 4)):
            require(f"  {field}: {value}\n" in track, f"{stage.stem}: unexpected {field}")
        for field, suffix in (("music", ".wav"), ("stageShow", "Show.asset")):
            ref = re.search(rf"^  {field}: .*guid: ([0-9a-f]{{32}})", track, re.M)
            require(ref is not None and ref[1] == guid(content_relative(f"{stage.stem}{suffix}")),
                    f"{stage.stem}: broken {field} reference")
        show = content_path(f"{stage.stem}Show.asset").read_text(encoding="utf-8")
        require(f"  style: {int(stage.show.style)}\n" in show, f"{stage.stem}: incorrect backdrop style")
        require([float(value) for value in re.findall(r"  - beat: ([\d.]+)", show)] ==
                [cue.bar * 4 for cue in stage.show.sections], f"{stage.stem}: show timing mismatch")
        with wave.open(str(content_path(f"{stage.stem}.wav")), "rb") as stream:
            require((stream.getnchannels(), stream.getsampwidth(), stream.getframerate()) ==
                    (2, 2, RATE), f"{stage.stem}: expected 44.1 kHz stereo PCM16")
            require(abs(stream.getnframes() / RATE - stage.duration) <= 1 / RATE,
                    f"{stage.stem}: audio duration mismatch")
            pcm = np.frombuffer(stream.readframes(stream.getnframes()), dtype="<i2").reshape(-1, 2)
        require(1000 < np.max(np.abs(pcm.astype(np.int32))) < 32767,
                f"{stage.stem}: silent or clipped audio")
        require(np.max(np.abs(pcm[-256:].astype(np.int32))) < 10,
                f"{stage.stem}: audio tail does not reach silence")
        require(np.any(pcm[:, 0] != pcm[:, 1]), f"{stage.stem}: missing stereo image")
        # Every playable onset must have audible audio shortly after its beat.
        for beat, _ in serialized:
            offset = round(beat * 60 / stage.bpm * RATE)
            window = pcm[offset:offset + round(.04 * RATE)].astype(np.float32)
            require(float(np.sqrt(np.mean(window ** 2))) > 100,
                    f"{stage.stem}: silent note at beat {beat}")
        chords = sum(count == 2 for count in Counter(beat for beat, _ in serialized).values())
        print(f"  verified {stage.stem}: {len(serialized)} notes, {chords} chords", flush=True)
    validate_chapter(3, [stage.stem for stage in STAGES], check_catalog)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    mode = parser.add_mutually_exclusive_group()
    mode.add_argument("--validate-only", action="store_true", help="Check existing assets without writing")
    mode.add_argument("--shows-only", action="store_true", help="Rebuild only Chapter 3 background shows")
    args = parser.parse_args()
    if args.validate_only:
        validate_assets()
        return
    validate_score()
    preflight()
    if args.shows_only:
        for stage in STAGES:
            require(content_path(f"{stage.stem}.asset").is_file(), f"Generate {stage.stem} first")
        for stage in STAGES:
            write_stage_show(stage.stem, stage.show)
        validate_assets()
        print("Chapter 3 background shows rebuilt. Audio and charts preserved.")
        return
    ensure_content_directories()
    for index, stage in enumerate(STAGES):
        print(f"3-{index + 1} {stage.title} / {stage.bpm} BPM", flush=True)
        render_audio(stage, content_path(f"{stage.stem}.wav"))
        write_audio_meta(content_relative(f"{stage.stem}.wav"))
        show_stem = write_stage_show(stage.stem, stage.show)
        write_track(chart(stage), stem=stage.stem, display_name=stage.title,
                    bpm=stage.bpm, stage_show=show_stem)
    write_chapter()
    validate_assets(check_catalog=False)
    # Publish only after all six complete stages pass validation.
    current_catalog = CATALOG.read_bytes()
    catalog = registered_catalog(current_catalog.decode("utf-8"))
    if current_catalog != catalog.encode("utf-8"):
        CATALOG.write_bytes(catalog.encode("utf-8"))
    print("Chapter 3 generated and registered after Chapter 2. Unity was not started.")


if __name__ == "__main__":
    main()
