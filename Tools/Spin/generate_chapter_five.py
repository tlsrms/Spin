"""Build Chapter 5 music, charts, shows and its authored selection system.

Usage: python -B Tools/Spin/generate_chapter_five.py [--validate-only | --shows-only]
Requires NumPy. Existing chapter content is preserved; Unity is never started.
"""

from asset_paths import content_path, content_relative, script_relative
import argparse
from collections import Counter
import re
import wave

import numpy as np

from chapter_catalog import CHAPTERS, publish_chapter, register_catalog, validate_chapter, verify_guid, write_chapter
from chapter_five_audio import render_audio
from chapter_five_score import FINALE, LESSONS, PHRASES, STAGES, chart
from chapter_five_selection import install_selection, validate_selection
from generate_demo_content import ROOT, RATE, guid, write_audio_meta, write_track
from generate_stage_shows import BackdropStyle, write_stage_show


def require(condition, message):
    if not condition:
        raise ValueError(message)


def validate_score():
    from chapter_four_score import FINALE as previous_finale, chart as previous_chart
    practiced = {passage.phrase for stage in LESSONS for passage in stage.passages}
    require(practiced == {passage.phrase for passage in FINALE.passages} == set(PHRASES),
            "Every finale phrase must be practiced")
    density_ratio = (len(chart(FINALE)) / FINALE.duration) / (len(previous_chart(previous_finale)) / previous_finale.duration)
    require(1.2 < density_ratio < 1.45, "Finale density must step up from Chapter 4 without doubling its demands")
    for name, bars in PHRASES.items():
        require(len(bars) == 4, f"{name}: expected four bars")
        require(all(0 <= note.tick < 16 and note.lane in (0, 1) and 0 < note.midi < 128
                    for notes in bars for note in notes), f"{name}: invalid score note")
    for stage in STAGES:
        events = chart(stage)
        require(events == sorted(set(events)), f"{stage.stem}: duplicate or unordered notes")
        beats = sorted({beat for beat, _ in events})
        run = 1
        for left, right in zip(beats, beats[1:]):
            require(right - left >= .25, f"{stage.stem}: faster than sixteenths")
            run = run + 1 if right - left == .25 else 1
            require(run <= 8, f"{stage.stem}: roll longer than eight notes")
        for lane in (0, 1):
            times = [beat * 60 / stage.bpm for beat, hand in events if hand == lane]
            require(min(b - a for a, b in zip(times, times[1:])) >= .5 * 60 / stage.bpm - 1e-8,
                    f"{stage.stem}: repeated-hand sixteenths")
            require(min(b - a for a, b in zip(times, times[1:])) > .1,
                    f"{stage.stem}: overlapping judgement windows")
        for beat, count in Counter(beat for beat, _ in events).items():
            if count == 2:
                require(min(abs(other - beat) for other in beats if other != beat) >= .5,
                        f"{stage.stem}: chord without recovery space")
        require(beats[-1] * 60 / stage.bpm + .05 < stage.duration, f"{stage.stem}: missing tail")
        require(stage.show.style == BackdropStyle.PULSAR_RIFT, f"{stage.stem}: wrong backdrop")
        cues = stage.show.sections
        require(cues[0].bar == 0 and all(a.bar < b.bar for a, b in zip(cues, cues[1:]))
                and cues[-1].bar < stage.bars, f"{stage.stem}: invalid show timing")
        require(all(0 <= getattr(cue, field) <= 1 for cue in cues
                    for field in ("energy", "brightness", "waves", "rays", "corona")),
                f"{stage.stem}: show value out of range")


def preflight():
    for script in ("SpinTrack", "SpinChapter", "SpinStageShow"):
        verify_guid(script_relative(script))
    if (ROOT / (CHAPTERS[5].path + ".meta")).exists():
        verify_guid(CHAPTERS[5].path, CHAPTERS[5].asset_guid)
    for stage in STAGES:
        for suffix in (".asset", ".wav", "Show.asset"):
            relative = content_relative(f"{stage.stem}{suffix}")
            if (ROOT / (relative + ".meta")).exists():
                verify_guid(relative)
            else:
                require(not (ROOT / relative).exists(), f"Refusing to overwrite an unrecognized asset: {relative}")
    register_catalog(content_path("StageCatalog.asset").read_bytes().decode("utf-8"), 5)


def validate_assets(check_catalog=True, check_selection=True):
    validate_score()
    for stage in STAGES:
        for suffix in (".asset", ".wav", "Show.asset"):
            verify_guid(content_relative(f"{stage.stem}{suffix}"))
        track = content_path(f"{stage.stem}.asset").read_text(encoding="utf-8")
        events = [(float(beat), int(lane)) for beat, lane in re.findall(r"  - beat: ([\d.]+)\n    lane: (\d+)", track)]
        require(events == chart(stage), f"{stage.stem}: serialized notes differ from the score")
        for field, value in (("bpm", stage.bpm), ("firstBeatOffset", 0), ("beatsPerRevolution", 4),
                             ("countInBeats", 4)):
            require(f"  {field}: {value}\n" in track, f"{stage.stem}: incorrect {field}")
        require(f"  progressId: {guid(content_relative(f'{stage.stem}.asset'))}\n" in track,
                f"{stage.stem}: missing progress identity")
        require("defaultKey: F\n    radius: 0.48\n    color: {r: 0.38, g: 0.68, b: 1.0, a: 1}" in track,
                f"{stage.stem}: F lane must retain the blue palette")
        for field, suffix in (("music", ".wav"), ("stageShow", "Show.asset")):
            match = re.search(rf"^  {field}: .*guid: (\w+)", track, re.M)
            require(match is not None and match[1] == guid(content_relative(f"{stage.stem}{suffix}")),
                    f"{stage.stem}: broken {field} binding")
        show = content_path(f"{stage.stem}Show.asset").read_text(encoding="utf-8")
        require(f"  style: {int(BackdropStyle.PULSAR_RIFT)}\n" in show, f"{stage.stem}: incorrect backdrop")
        require([float(value) for value in re.findall(r"  - beat: ([\d.]+)", show)] ==
                [cue.bar * 4 for cue in stage.show.sections], f"{stage.stem}: incorrect show cues")
        with wave.open(str(content_path(f"{stage.stem}.wav")), "rb") as stream:
            require((stream.getnchannels(), stream.getsampwidth(), stream.getframerate()) == (2, 2, RATE),
                    f"{stage.stem}: incorrect audio format")
            require(abs(stream.getnframes() / RATE - stage.duration) <= 1 / RATE, f"{stage.stem}: wrong audio duration")
            pcm = np.frombuffer(stream.readframes(stream.getnframes()), dtype="<i2").reshape(-1, 2)
        require(1000 < np.abs(pcm.astype(np.int32)).max() < 32767, f"{stage.stem}: silent or clipped audio")
        require(np.any(pcm[:, 0] != pcm[:, 1]), f"{stage.stem}: missing stereo")
        require(np.abs(pcm[-256:].astype(np.int32)).max() < 10, f"{stage.stem}: ending click")
        for beat, _ in events:
            start = round(beat * 60 / stage.bpm * RATE)
            window = pcm[start:start + round(.04 * RATE)].astype(np.float32)
            require(float(np.sqrt(np.mean(window ** 2))) > 100, f"{stage.stem}: inaudible note at {beat}")
        chords = sum(count == 2 for count in Counter(beat for beat, _ in events).values())
        print(f"  verified {stage.stem}: {len(events)} notes / {chords} chords / {stage.duration:.3f}s", flush=True)
    validate_chapter(5, [stage.stem for stage in STAGES], check_catalog)
    if check_selection:
        validate_selection(STAGES)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    mode = parser.add_mutually_exclusive_group()
    mode.add_argument("--validate-only", action="store_true")
    mode.add_argument("--shows-only", action="store_true")
    args = parser.parse_args()
    if args.validate_only:
        validate_assets()
        return
    validate_score()
    preflight()
    if args.shows_only:
        require(all(content_path(f"{stage.stem}.asset").is_file() for stage in STAGES), "Generate tracks first")
        for stage in STAGES:
            write_stage_show(stage.stem, stage.show)
        validate_assets()
        return
    for index, stage in enumerate(STAGES):
        print(f"5-{index + 1} {stage.title} / {stage.bpm} BPM", flush=True)
        render_audio(stage, content_path(f"{stage.stem}.wav"))
        write_audio_meta(content_relative(f"{stage.stem}.wav"))
        show = write_stage_show(stage.stem, stage.show)
        write_track(chart(stage), stem=stage.stem, display_name=stage.title, bpm=stage.bpm, stage_show=show)
    write_chapter(5, [stage.stem for stage in STAGES])
    validate_assets(check_catalog=False, check_selection=False)
    install_selection(STAGES)
    publish_chapter(5)
    validate_chapter(5, [stage.stem for stage in STAGES])
    print("Chapter 5 generated and registered after GRAVITY DRIVE.")


if __name__ == "__main__":
    main()
