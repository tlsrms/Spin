"""Build LUNAR CURRENT's four lessons, finale, music, shows and catalog entry.

Usage: python -B Tools/Spin/generate_chapter_one.py [--validate-only | --shows-only]
Requires NumPy. Only this chapter's named generated assets are overwritten.
Does not start Unity or touch scenes, prefabs or existing chapter content.
"""

from asset_paths import content_path, content_relative, script_relative
import argparse
from collections import Counter
import re
import wave

import numpy as np

from chapter_catalog import CHAPTERS, publish_chapter, register_catalog, validate_chapter, verify_guid, write_chapter
from chapter_one_audio import render_audio
from chapter_one_score import FINALE, LESSONS, PHRASES, STAGES, chart, score
from generate_demo_content import ROOT, RATE, guid, write_audio_meta, write_track
from generate_stage_shows import BackdropStyle, write_stage_show


def require(condition, message):
    if not condition:
        raise ValueError(message)


def validate_score():
    practiced = {passage.phrase for stage in LESSONS for passage in stage.passages}
    performed = {passage.phrase for passage in FINALE.passages}
    require(practiced == performed == set(PHRASES), "Every finale phrase must be practiced")
    for name, bars in PHRASES.items():
        require(len(bars) == 4, f"{name}: expected four bars")
        for notes in bars:
            require(all(0 <= note.tick < 16 and note.lane in (0, 1) and 0 < note.midi < 128
                        for note in notes), f"{name}: invalid note")
    for stage in STAGES:
        events = chart(stage)
        require(events == sorted(set(events)), f"{stage.stem}: duplicate or unordered notes")
        beats = sorted({beat for beat, _ in events})
        burst = 0
        for left, right in zip(beats, beats[1:]):
            require(right - left >= .5, f"{stage.stem}: faster than eighths")
            burst = burst + 1 if right - left == .5 else 0
            require(burst <= 3, f"{stage.stem}: eighth burst longer than four notes")
        for lane in (0, 1):
            times = [beat * 60 / stage.bpm for beat, hand in events if hand == lane]
            require(min(b - a for a, b in zip(times, times[1:])) >= .5 * 60 / stage.bpm - 1e-8,
                    f"{stage.stem}: inputs too close together")
            require(min(b - a for a, b in zip(times, times[1:])) > .1,
                    f"{stage.stem}: overlapping judgement windows")
        for beat in beats:
            if (beat, 0) in events and (beat, 1) in events:
                require(min(abs(other - beat) for other in beats if other != beat) >= 1,
                        f"{stage.stem}: chord too close to another input")
        require(beats[-1] * 60 / stage.bpm + .05 < stage.duration, f"{stage.stem}: missing tail")
        require(stage.show.style == BackdropStyle.LUNAR_CURRENT, f"{stage.stem}: wrong style")
        cues = stage.show.sections
        require(cues[0].bar == 0 and all(a.bar < b.bar for a, b in zip(cues, cues[1:])),
                f"{stage.stem}: unordered show")
        require(cues[-1].bar < stage.bars, f"{stage.stem}: show outside audio")
        for cue in cues:
            require(all(0 <= getattr(cue, field) <= 1
                        for field in ("energy", "brightness", "waves", "corona", "stardust")),
                    f"{stage.stem}: show value out of range")


def preflight():
    for script in ("SpinTrack", "SpinChapter", "SpinStageShow"):
        verify_guid(script_relative(script))
    chapter = CHAPTERS[1]
    if (ROOT / (chapter.path + ".meta")).exists():
        verify_guid(chapter.path, chapter.asset_guid)
    for stage in STAGES:
        for suffix in (".asset", ".wav", "Show.asset"):
            relative = content_relative(f"{stage.stem}{suffix}")
            if (ROOT / (relative + ".meta")).exists():
                verify_guid(relative)
    register_catalog(content_path("StageCatalog.asset").read_bytes().decode("utf-8"), 1)


def validate_assets(check_catalog=True):
    validate_score()
    for stage in STAGES:
        for suffix in (".asset", ".wav", "Show.asset"):
            verify_guid(content_relative(f"{stage.stem}{suffix}"))
        track = content_path(f"{stage.stem}.asset").read_text(encoding="utf-8")
        events = [(float(beat), int(lane)) for beat, lane in re.findall(r"  - beat: ([\d.]+)\n    lane: (\d+)", track)]
        require(events == chart(stage), f"{stage.stem}: serialized chart differs from score")
        for field, value in (("bpm", stage.bpm), ("firstBeatOffset", 0), ("beatsPerRevolution", 4),
                             ("countInBeats", 4)):
            require(f"  {field}: {value}\n" in track, f"{stage.stem}: incorrect {field}")
        require(f"  progressId: {guid(content_relative(f'{stage.stem}.asset'))}\n" in track,
                f"{stage.stem}: missing progress identity")
        for field, suffix in (("music", ".wav"), ("stageShow", "Show.asset")):
            reference = re.search(rf"^  {field}: .*guid: ([0-9a-f]{{32}})", track, re.M)
            require(reference is not None and reference[1] == guid(content_relative(f"{stage.stem}{suffix}")),
                    f"{stage.stem}: broken {field} reference")
        show = content_path(f"{stage.stem}Show.asset").read_text(encoding="utf-8")
        require(f"  style: {int(stage.show.style)}\n" in show, f"{stage.stem}: unexpected backdrop")
        require([float(value) for value in re.findall(r"  - beat: ([\d.]+)", show)] ==
                [cue.bar * 4 for cue in stage.show.sections], f"{stage.stem}: incorrect show timing")
        for layer in ("waves", "corona", "stardust"):
            values = [float(value) for value in re.findall(rf"^    {layer}: ([\d.]+)$", show, re.M)]
            require(values == [getattr(cue, layer) for cue in stage.show.sections],
                    f"{stage.stem}: incorrect {layer} cues")
        with wave.open(str(content_path(f"{stage.stem}.wav")), "rb") as stream:
            require((stream.getnchannels(), stream.getsampwidth(), stream.getframerate()) == (2, 2, RATE),
                    f"{stage.stem}: incorrect audio format")
            require(abs(stream.getnframes() / RATE - stage.duration) <= 1 / RATE, f"{stage.stem}: wrong duration")
            pcm = np.frombuffer(stream.readframes(stream.getnframes()), dtype="<i2").reshape(-1, 2)
        require(1000 < np.abs(pcm.astype(np.int32)).max() < 32767, f"{stage.stem}: silent or clipped audio")
        require(np.any(pcm[:, 0] != pcm[:, 1]), f"{stage.stem}: missing stereo")
        require(np.abs(pcm[-256:].astype(np.int32)).max() < 10, f"{stage.stem}: tail not silent")
        for beat, _ in events:
            start = round(beat * 60 / stage.bpm * RATE)
            window = pcm[start:start + round(.04 * RATE)].astype(np.float32)
            require(float(np.sqrt(np.mean(window ** 2))) > 100, f"{stage.stem}: inaudible note at {beat}")
        chords = sum(count == 2 for count in Counter(beat for beat, _ in events).values())
        print(f"  verified {stage.stem}: {len(events)} notes / {chords} chords / {stage.duration:.3f}s", flush=True)
    validate_chapter(1, [stage.stem for stage in STAGES], check_catalog)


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
        print(f"1-{index + 1} {stage.title} / {stage.bpm} BPM", flush=True)
        render_audio(stage, content_path(f"{stage.stem}.wav"))
        write_audio_meta(content_relative(f"{stage.stem}.wav"))
        show = write_stage_show(stage.stem, stage.show)
        write_track(chart(stage), stem=stage.stem, display_name=stage.title, bpm=stage.bpm, stage_show=show)
    write_chapter(1, [stage.stem for stage in STAGES])
    validate_assets(check_catalog=False)
    publish_chapter(1)
    validate_chapter(1, [stage.stem for stage in STAGES])
    print("Chapter 1 generated and registered between DAWN ORBIT and FIRST ORBIT.")


if __name__ == "__main__":
    main()
