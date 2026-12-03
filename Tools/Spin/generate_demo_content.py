"""Shared content helpers and the legacy entry point for the Neon Orbit finale.

Running this file delegates to generate_neon_finale (Python 3 + numpy).
It overwrites NeonOrbit.wav, NeonOrbit.asset and NeonOrbitShow.asset;
duplicate these assets before making custom edits.
No Unity process is launched. No third-party samples or music are used.
"""

from asset_paths import content_path, content_relative, guid_identity
from array import array
import math
import json
from pathlib import Path
import sys
import uuid
import wave


ROOT = Path(__file__).resolve().parents[2]
RATE = 44100
BPM = 120
BEAT = 60 / BPM
NAMESPACE = uuid.UUID("4e0b017c-6aef-4684-8ad2-4b37da761cab")


def guid(relative_path):
    return uuid.uuid5(NAMESPACE, guid_identity(relative_path)).hex


def add_tone(buffer, start, frequency, duration, gain, flavor="lead"):
    offset = round(start * RATE)
    count = min(round(duration * RATE), len(buffer) - offset)
    attack = 0.008 if flavor != "pad" else 0.07
    for i in range(count):
        t = i / RATE
        envelope = min(1, t / attack) * max(0, 1 - t / duration) ** (1.7 if flavor != "pad" else 0.8)
        phase = 2 * math.pi * frequency * t
        signal = math.sin(phase)
        if flavor == "lead":
            signal += 0.23 * math.sin(phase * 2) + 0.08 * math.sin(phase * 3)
        elif flavor == "bass":
            signal += 0.2 * math.sin(phase * 2)
        buffer[offset + i] += gain * envelope * signal


def add_drum(buffer, start, kind, rng):
    offset = round(start * RATE)
    duration = {"kick": 0.24, "snare": 0.14, "hat": 0.055}[kind]
    for i in range(min(round(duration * RATE), len(buffer) - offset)):
        t = i / RATE
        if kind == "kick":
            phase = 2 * math.pi * (48 * t + 80 * 0.025 * (1 - math.exp(-t / 0.025)))
            signal = 0.29 * math.sin(phase) * math.exp(-t * 19)
        elif kind == "snare":
            signal = (rng.uniform(-1, 1) * 0.11 + math.sin(2 * math.pi * 175 * t) * 0.045) * math.exp(-t * 30)
        else:
            signal = rng.uniform(-1, 1) * 0.034 * math.exp(-t * 90)
        buffer[offset + i] += signal * min(1, t / 0.001)


def write_wav(path, samples, peak=0.85):
    maximum = max(abs(value) for value in samples) or 1
    pcm = array("h", (round(max(-1, min(1, value / maximum * peak)) * 32767) for value in samples))
    if sys.byteorder != "little":
        pcm.byteswap()
    with wave.open(str(path), "wb") as stream:
        stream.setnchannels(1)
        stream.setsampwidth(2)
        stream.setframerate(RATE)
        stream.writeframes(pcm.tobytes())


def write_audio_meta(relative_path):
    path = ROOT / (relative_path + ".meta")
    if path.exists():
        return
    path.write_text(f"""fileFormatVersion: 2
guid: {guid(relative_path)}
AudioImporter:
  externalObjects: {{}}
  serializedVersion: 7
  defaultSettings:
    serializedVersion: 2
    loadType: 0
    sampleRateSetting: 0
    sampleRateOverride: 44100
    compressionFormat: 0
    quality: 1
    conversionMode: 0
    preloadAudioData: 1
  platformSettingOverrides: {{}}
  forceToMono: 0
  normalize: 1
  loadInBackground: 0
  ambisonic: 0
  3D: 0
  userData:
  assetBundleName:
  assetBundleVariant:
""", encoding="utf-8")


def write_track(events, *, stem="NeonOrbit", display_name="NEON ORBIT", bpm=BPM, stage_show=None,
                description="", secondary_notes=(), hold_notes=(), key_roles=None, flick_notes=(), chord_notes=()):
    from fixed_orbit_content import CHORD, format_notes, normalize_orbits
    events = list(events)
    secondary_notes = set(secondary_notes)
    if not secondary_notes.issubset(set(events)):
        raise ValueError("Secondary note roles must refer to chart events")
    roles = list(key_roles) if key_roles is not None else [int(event in secondary_notes) for event in events]
    if len(roles) != len(events) or any(role not in (0, 1) for role in roles):
        raise ValueError("Each chart event needs a primary or secondary key role")
    if len(set((beat, lane, role) for (beat, lane), role in zip(events, roles))) != len(events):
        raise ValueError("Duplicate note on the same key and beat")
    primary_events = {event for event, role in zip(events, roles) if role == 0}
    holds = {}
    for beat, lane, duration in hold_notes:
        key = (beat, lane)
        if key not in primary_events or key in holds:
            raise ValueError("Each hold must refer to a unique primary chart event")
        if not math.isfinite(duration) or duration <= 0:
            raise ValueError("Hold duration must be finite and positive")
        holds[key] = duration
    flicks = list(flick_notes)
    if len(flicks) != len(set(flicks)) or not set(flicks).issubset(primary_events):
        raise ValueError("Each flick must refer to a unique primary chart event")
    flicks = set(flicks)
    if flicks & holds.keys():
        raise ValueError("A note cannot be both a hold and a flick")
    chords = set(chord_notes)
    if not chords.issubset(primary_events) or chords & (holds.keys() | flicks):
        raise ValueError("Each chord needs an event of its own on the orbit")
    script = guid("Assets/Scripts/Data/SpinTrack.cs")
    music = guid(content_relative(f"{stem}.wav"))
    colors = [(0.38, 0.68, 1.0), (0.95, 0.73, 0.38)]
    description_field = "  description: " + json.dumps(description) + "\n" if description else ""
    show_reference = ("  stageShow: {fileID: 11400000, guid: " +
                      guid(content_relative(f"{stage_show}.asset")) + ", type: 2}\n") if stage_show else ""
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
  m_Script: {{fileID: 11500000, guid: {script}, type: 3}}
  m_Name: {stem}
  m_EditorClassIdentifier:
  displayName: {display_name}
{description_field}  progressId: {guid(content_relative(f'{stem}.asset'))}
  artist: SPIN / Original prototype audio
  music: {{fileID: 8300000, guid: {music}, type: 3}}
{show_reference}  bpm: {bpm}
  firstBeatOffset: 0
  beatsPerRevolution: 4
  countInBeats: 4
  lanes:
"""
    for i, (keys, radius, color) in enumerate(zip(("FE", "JI"), (0.48, 0.80), colors)):
        text += f"  - id: ring-{i + 1}\n    firstKey: {keys[0]}\n    secondKey: {keys[1]}\n    radius: {radius}\n"
        text += f"    color: {{r: {color[0]}, g: {color[1]}, b: {color[2]}, a: 1}}\n"
    text += "  notes:\n"
    notes = []
    for (beat, lane), role in zip(events, roles):
        # Legacy lanes already group F/E and J/I; roles select each orbit's key slot.
        duration = holds.get((beat, lane), 0) if role == 0 else 0
        kind = 1 if duration else CHORD if role == 0 and (beat, lane) in chords else 0
        notes.append((beat, lane, role, kind, duration))
    text += format_notes(normalize_orbits(notes))
    content_path(f"{stem}.asset").write_text(text, encoding="utf-8")
    asset_meta = content_path(f"{stem}.asset.meta")
    if not asset_meta.exists():
        asset_meta.write_text(f"""fileFormatVersion: 2
guid: {guid(content_relative(f'{stem}.asset'))}
NativeFormatImporter:
  externalObjects: {{}}
  mainObjectFileID: 11400000
  userData:
  assetBundleName:
  assetBundleVariant:
""", encoding="utf-8")


def main():
    from generate_neon_finale import main as rebuild_finale
    rebuild_finale()


if __name__ == "__main__":
    main()
