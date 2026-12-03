# Production preview playback with in-memory audio; never starts Unity or plays sound.
$ErrorActionPreference = 'Stop'
$spinProject = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$spinSource = (Get-Content -Raw -LiteralPath (Join-Path $spinProject 'Assets/Scripts/Audio/StageMusicPreview.cs')) -replace '(?m)^using [^;]+;\r?\n', ''
$spinHarness = @'
using System;
using UnityEngine;
namespace UnityEngine
{
    public sealed class AudioClip { public float length; }
    public sealed class AudioSource
    {
        public AudioClip clip;
        public bool playOnAwake = true, loop = true, isPlaying;
        public float spatialBlend = 1f, volume, time;
        public int Plays, Stops, Pauses;
        public void Play() { Plays++; isPlaying = true; }
        public void Stop() { Stops++; isPlaying = false; time = 0f; }
        public void Pause() { Pauses++; isPlaying = false; }
    }
    public static class Mathf
    {
        public static float Max(float a, float b) => Math.Max(a, b);
        public static float Min(float a, float b) => Math.Min(a, b);
        public static float Clamp(float value, float min, float max) => Max(min, Min(max, value));
        public static float Clamp01(float value) => Clamp(value, 0f, 1f);
    }
}
namespace Spin.Rhythm
{
    public sealed class SpinTrack
    {
        public AudioClip Music;
        public float FirstBeatOffset = 1f, SecondsPerBeat = .5f;
    }
    public static class StageMusicPreviewChecks
    {
        private static int checks;
        private static void Check(bool condition, string message)
        { checks++; if (!condition) throw new Exception(message); }
        private static void Near(float actual, float expected, string message)
            => Check(Math.Abs(actual - expected) < .0001f, message + ": " + actual);
        public static string Execute()
        {
            var source = new AudioSource();
            var preview = new StageMusicPreview(source);
            var track = new SpinTrack { Music = new AudioClip { length = 30f } };
            Check(!source.playOnAwake && !source.loop && source.spatialBlend == 0f, "Preview source configuration changed.");
            preview.SetFocused(true, false);
            preview.Select(track, 12f, 0f);
            Check(source.clip == track.Music && source.Plays == 0, "Hidden selection started playback.");
            preview.Update(.5f, .25f);
            Check(source.isPlaying && source.Plays == 1, "Visible selection did not start playback.");
            Near(source.time, 3f, "Preview did not begin four beats after the first beat offset");
            source.time = 3.15f;
            preview.Update(.5f, .25f);
            Near(source.volume, .0625f, "Preview fade did not include page opacity and volume");
            int stops = source.Stops;
            preview.Select(track, 12f, 1f);
            Check(source.Stops == stops && source.Plays == 1, "Unchanged selection restarted the preview.");
            source.time = 14.75f;
            preview.Update(1f, .25f);
            Near(source.volume, .125f, "Preview end fade changed");
            source.time = 15f;
            preview.Update(1f, .25f);
            Check(source.Plays == 2 && source.time == 3f, "Preview did not loop within its selected excerpt.");
            preview.SetFocused(false, true);
            int plays = source.Plays;
            preview.Update(1f, .25f);
            Check(!source.isPlaying && source.Plays == plays && source.Pauses == 1, "Unfocused menu restarted audio.");
            preview.SetFocused(true, false);
            Check(source.Plays == plays, "Focus resumed audio while the caller disallowed playback.");
            preview.SetFocused(true, true);
            Check(source.Plays == plays + 1 && source.time == 3f, "Focus did not restart the excerpt.");
            preview.Stop();
            preview.Update(0f, .25f);
            Check(!source.isPlaying, "Invisible menu restarted a stopped preview.");
            var shortTrack = new SpinTrack { Music = new AudioClip { length = .5f }, FirstBeatOffset = 10f };
            preview.Select(shortTrack, 12f, 1f);
            Near(source.time, 0f, "A short clip started beyond its end");
            source.time = .5f;
            preview.Update(1f, .25f);
            Near(source.time, 0f, "A short clip did not repeat safely");
            preview.Select(null, 12f, 1f);
            plays = source.Plays;
            preview.Update(1f, .25f);
            preview.SetFocused(true, true);
            Check(!source.isPlaying && source.Plays == plays, "Empty selection replayed the previous song.");
            var next = new SpinTrack { Music = new AudioClip { length = 5f } };
            preview.Select(next, 0f, 1f);
            source.time = 4f;
            preview.Update(1f, .25f);
            Near(source.time, 3f, "Minimum preview duration changed");
            return "PASS: " + checks + " preview checks for excerpts, fades, focus, looping, empty selections and short clips.";
        }
    }
}
'@
Add-Type -TypeDefinition ($spinHarness + "`n" + $spinSource)
[Spin.Rhythm.StageMusicPreviewChecks]::Execute()
