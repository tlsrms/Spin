# Exercise production playback methods and native dialog layout without Unity or opening a file dialog.
$ErrorActionPreference = 'Stop'
$spinProject = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$spinController = Get-Content -Raw -Encoding UTF8 -LiteralPath (Join-Path $spinProject 'Assets/Scripts/MapEditor/MapEditorController.cs')
$spinStart = $spinController.IndexOf('        public void Seek(float beat)')
$spinEnd = $spinController.IndexOf('        public void Zoom(float factor, float beat)')
if ($spinStart -lt 0 -or $spinEnd -le $spinStart) { throw 'Production playback methods were not found.' }
$spinPlayback = $spinController.Substring($spinStart, $spinEnd - $spinStart)
$spinFullStart = $spinController.IndexOf('        private void Playtest()')
$spinFullEnd = $spinController.IndexOf('        private void Close()', $spinFullStart)
$spinPlayback += $spinController.Substring($spinFullStart, $spinFullEnd - $spinFullStart)
$spinHarness = @'
using System;
namespace Spin.Rhythm
{
    public sealed class MapPlaybackChecks
    {
        private sealed class Preview
        {
            public readonly SessionStub Session = new SessionStub();
            public bool Interactive;
            public void SetInteractive(bool enabled) => Interactive = enabled;
        }
        private sealed class SessionStub
        {
            public bool IsRunning;
            public double RawSongTime;
            public void Pause() => IsRunning = false;
            public void Resume() => IsRunning = true;
            public void SetEditorPreviewPosition(double time, bool automatic)
            {
                RawSongTime = time;
                IsRunning = false;
            }
            public void StartRun() => Resume();
        }
        private sealed class Text { public string text; }
        private sealed class Button
        {
            public readonly Text Label = new Text();
            public T GetComponentInChildren<T>() where T : class => Label as T;
        }
        private sealed class Document
        {
            public double TimeAtBeat(float beat) => beat * .5;
            public float BeatAtTime(double time) => (float)(time * 2);
        }
        private sealed class EditHistory { public Document Document = new Document(); }
        private static class Mathf
        {
            public static float Max(float a, float b) => Math.Max(a, b);
            public static float Clamp(float value, float min, float max) => Math.Max(min, Math.Min(max, value));
        }
        private readonly Preview gameplayPreview = new Preview();
        private object clip = new object();
        private readonly EditHistory History = new EditHistory();
        private readonly Button playButton = new Button();
        private readonly Timeline timeline = new Timeline();
        private sealed class Timeline { public void Refresh() { } }
        private bool previewing, followPreview;
        private float CursorBeat, FirstVisibleBeat;
        private float fullscreenStartBeat;
        private bool testing;
        private sealed class Ui
        {
            public bool Visible;
            public Ui gameObject => this;
            public void SetActive(bool enabled) => Visible = enabled;
        }
        private readonly Ui design = new Ui { Visible = true }, fullPreview = new Ui();
        private void RevealCursor() { }
        private void SetStatus(string message) { }
        private const float FirstBeat = 0, LastBeat = 64;
        private bool SyncPreviewTrack() => clip != null;
        private bool PreviewReady() => clip != null;
        private static int checks;
        private static void Check(bool condition, string message)
        { checks++; if (!condition) throw new Exception(message); }

        public static string Execute()
        {
            var c = new MapPlaybackChecks();
            var session = c.gameplayPreview.Session;
            c.RefreshPlaybackButtons();
            Check(c.playButton.Label.text == "PLAY", "Initial label must offer play.");
            c.Seek(8);
            c.TogglePlayPause();
            Check(session.IsRunning && c.previewing && c.followPreview && session.RawSongTime == 4,
                "Inline play must use the gameplay session at the chosen beat.");
            Check(c.playButton.Label.text == "PAUSE", "Playing must update the label.");
            c.Scroll(4);
            Check(c.FirstVisibleBeat == 4 && !c.followPreview && session.IsRunning && session.RawSongTime == 4,
                "Manual panning must suspend auto-follow without pausing or seeking the audio.");
            session.RawSongTime = 6;
            c.TogglePlayPause();
            Check(!session.IsRunning && !c.previewing && c.CursorBeat == 12 && c.playButton.Label.text == "PLAY",
                "Pause must use the gameplay session's actual position.");
            c.TogglePlayPause();
            Check(session.IsRunning && session.RawSongTime == 6, "Resume must preserve the gameplay position.");
            c.TogglePlayPause();
            c.Seek(LastBeat); c.TogglePlayPause();
            Check(c.CursorBeat == FirstBeat && session.RawSongTime == 0, "Playing at the end must start at the first beat.");
            c.TogglePlayPause(); c.clip = null; c.TogglePlayPause();
            Check(!session.IsRunning && !c.previewing, "The editor must not start without a loaded track.");
            c.clip = new object();
            c.Seek(24);
            c.Playtest();
            Check(c.testing && !c.design.Visible && c.fullPreview.Visible && c.gameplayPreview.Interactive
                && session.IsRunning && session.RawSongTime == 12, "START must switch from the editor to the full gameplay view.");
            session.RawSongTime = 15;
            c.StopFullscreenPreview();
            Check(!c.testing && c.design.Visible && !c.fullPreview.Visible && !c.gameplayPreview.Interactive
                && !session.IsRunning && c.CursorBeat == 24 && session.RawSongTime == 12,
                "STOP must restore the complete editor and its starting playhead.");
            return "PASS: " + checks + " editor playback checks.";
        }
// Production playback methods follow.
'@
Add-Type -TypeDefinition ($spinHarness + "`n" + $spinPlayback + "`n    }`n}")
[Spin.Rhythm.MapPlaybackChecks]::Execute()

$spinPicker = Get-Content -Raw -Encoding UTF8 -LiteralPath (Join-Path $spinProject 'Assets/Scripts/MapEditor/MapAudioFilePicker.cs')
$spinPickerTypes = Add-Type -TypeDefinition ("#define UNITY_STANDALONE_WIN`n" + $spinPicker) -PassThru
$spinNativeType = $spinPickerTypes | Where-Object FullName -eq 'Spin.Rhythm.MapAudioFilePicker'
$spinNativeLayout = $spinNativeType.GetNestedType('OpenFileName', [Reflection.BindingFlags]::NonPublic)
$spinSizeMethod = [Runtime.InteropServices.Marshal].GetMethod('SizeOf', [type[]]@([type]))
$spinNativeSize = $spinSizeMethod.Invoke($null, @($spinNativeLayout))
$spinExpectedSize = if ([IntPtr]::Size -eq 8) { 152 } else { 88 }
if ($spinNativeSize -ne $spinExpectedSize) { throw "Invalid OPENFILENAMEW layout: $spinNativeSize bytes." }
$spinFileOffset = [Runtime.InteropServices.Marshal]::OffsetOf($spinNativeLayout, 'file').ToInt32()
$spinExpectedOffset = if ([IntPtr]::Size -eq 8) { 48 } else { 28 }
if ($spinFileOffset -ne $spinExpectedOffset) { throw 'Invalid native filename buffer offset.' }

$spinStartButton = [regex]::Match($spinController, 'Button\(design, "START", (\d+), \d+, (\d+),')
$spinPlayButton = [regex]::Match($spinController, 'Button\(design, "PLAY", (\d+), \d+, (\d+),')
if (-not $spinStartButton.Success -or -not $spinPlayButton.Success) { throw 'Both playback buttons must exist.' }
$spinLeft = [int]$spinStartButton.Groups[1].Value
$spinRight = [int]$spinPlayButton.Groups[1].Value + [int]$spinPlayButton.Groups[2].Value
if (($spinLeft + $spinRight) / 2 -ne 720) { throw 'The playback button group is not centered.' }
if ([int]$spinPlayButton.Groups[1].Value -lt ($spinLeft + [int]$spinStartButton.Groups[2].Value)) { throw 'Playback buttons overlap.' }
Write-Output 'PASS: native Unicode dialog layout and centered playback controls; no native dialog was opened.'
