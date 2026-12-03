using System;
using System.IO;
using UnityEngine;

namespace Spin.Rhythm
{
    public static class MapEditorChecks
    {
        private static int checks;
        private static void Check(bool condition, string message)
        { checks++; if (!condition) throw new Exception(message); }
        private static void Reject(Action action, string message)
        {
            bool rejected = false;
            try { action(); } catch (IOException) { rejected = true; }
            Check(rejected, message);
        }
        private static SpinMapDocument Map()
        {
            var map = new SpinMapDocument { title = "TEST MAP", bpm = 120, firstBeatOffset = .5f };
            map.notes.Add(new SpinTrack.Note(1, 0));
            map.notes.Add(new SpinTrack.Note(2, 1, NoteKind.Hold, LaneKey.Second, 2));
            return map;
        }

        public static string Execute()
        {
            Editing(); TimelineEdits(); Sections(); Validation(); Persistence();
            return "PASS: " + checks + " map checks for atomic editing, undo/redo, clipboard, playable tracks, portable files and save recovery.";
        }
        private static void Editing()
        {
            var source = Map();
            var history = new MapEditHistory(source, true);
            Check(!history.IsDirty && !history.CanUndo && !history.CanRedo, "Loaded maps must start clean.");
            source.notes.Clear();
            Check(history.Document.notes.Count == 2, "The editor must own its document copy.");
            Check(history.Add(1, 1, 0, out _) && history.IsDirty, "Cross-orbit simultaneous notes must be accepted.");
            SpinMapDocument before = history.Document;
            Check(!history.Add(1, 1, 0, out _) && ReferenceEquals(before, history.Document), "Duplicate edits must fail atomically.");
            history.Undo(); Check(!history.IsDirty && history.Document.notes.Count == 2, "Undo to the saved revision must be clean.");
            history.Redo(); history.MarkSaved();
            history.Selection.Clear(); history.Selection.Add(0); history.Selection.Add(1);
            history.CopySelection();
            Check(history.Paste(8, out _) && history.Selection.Count == 2, "Paste must preserve a multi-note selection.");
            Check(history.Document.notes[3].Beat == 8 && history.Document.notes[4].Beat == 9
                && history.Document.notes[4].DurationBeats == 2 && history.Document.notes[4].Key == LaneKey.Second,
                "Clipboard must retain relative timing, hold duration and metadata.");
            before = history.Document;
            Check(!history.Move(-100, 0, out _) && ReferenceEquals(before, history.Document), "Moves before beat zero must not change the map.");
            Check(!history.Move(0, 1, out _), "Moving a batch outside an orbit must reject the entire batch.");
            Check(history.Move(1, 0, out _) && history.Document.notes[3].Beat == 9, "Selected notes must move together.");
            Check(history.Delete(out _) && history.Document.notes.Count == 3, "Batch deletion must only remove selected notes.");
            history.Undo(); Check(history.Document.notes.Count == 5, "Undo must restore deleted holds.");
            Check(history.Add(20, 0, 0, out _) && !history.CanRedo, "A new edit after undo must truncate redo.");
            Check(MapEditHistory.Snap(.125f, 4) == .25f && MapEditHistory.Snap(-1, 4) == 0, "Grid midpoint and lower bound must be stable.");
            Check(Math.Abs(MapEditHistory.Snap(.34f, 3) - 1f / 3) < .00001f, "Triplet grids must remain available.");
            Check(MapEditHistory.Snap(float.NaN, 4) == 0 && MapEditHistory.Snap(1, 0) == 0, "Invalid snap inputs must be safe.");
            Check(!float.IsInfinity(MapEditHistory.Snap(float.MaxValue, 16)), "Snapping finite values must not overflow.");
            for (int i = 0; i < 100; i++) Check(history.Add(30 + i, 0, 0, out _), "History overflow must not block new edits.");
            for (int i = 0; i < 100; i++) history.Undo();
            Check(!history.CanUndo && history.CanRedo, "History must have a bounded, reachable oldest revision.");
        }
        private static void TimelineEdits()
        {
            var source = Map();
            source.notes.Add(new SpinTrack.Note(3, 0));
            var history = new MapEditHistory(source, true);
            history.SelectBeatRange(3.5f, 2.5f);
            Check(history.Selection.SetEquals(new[] { 1, 2 }), "A reverse drag must select both orbits, including an overlapping hold.");
            history.CopySelection();
            Check(history.Paste(8, out _) && history.Selection.SetEquals(new[] { 3, 4 }), "Range copies must paste together as a new selection.");
            Check(history.Delete(out _) && history.Document.notes.Count == 3, "Deleting the pasted range must leave the originals intact.");
            Check(history.ResizeHold(1, 5.5f, out _) && history.Document.notes[1].DurationBeats == 3.5f
                && history.Document.notes[1].Beat == 2 && history.Document.notes[1].Lane == 1
                && history.Document.notes[1].Key == LaneKey.Second && history.Selection.SetEquals(new[] { 1 }),
                "Moving a hold end must preserve its start, lane, key and selection.");
            Check(!history.ResizeHold(1, 2, out _) && history.Document.notes[1].DurationBeats == 3.5f,
                "End beats at or before the hold start must be rejected.");
            history.Undo();
            Check(history.Document.notes[1].DurationBeats == 2, "Undo must restore the previous hold duration.");
            Check(history.Add(6, 0, 0, out _, chord: true) && history.Document.notes[3].Kind == NoteKind.Chord,
                "The chord tool must add one double tap to the selected orbit.");
            history.CopySelection();
            Check(history.Paste(8, out _) && history.Move(.5f, 1, out _) && history.Document.notes[4].Lane == 1
                && history.Document.notes[4].Kind == NoteKind.Chord, "Clipboard and movement must preserve chord notes.");
        }

        private static void Sections()
        {
            var source = Map();
            source.sections = null;
            var history = new MapEditHistory(source, true);
            Check(history.Document.sections.Count == 0, "Legacy maps must open with no sections.");
            var next = history.Document.Copy();
            next.sections.Add(new SpinMapDocument.Section(0, "Intro"));
            next.sections.Add(new SpinMapDocument.Section(2, "Drop"));
            Check(history.Commit(next, out _) && history.IsDirty && history.Document.sections.Count == 2,
                "Sections must use the editor's save and undo history.");
            next.sections.Clear();
            Check(history.Document.sections.Count == 2, "Committed section lists must be independent.");
            next = history.Document.Copy();
            next.sections.Add(new SpinMapDocument.Section(2, "Duplicate"));
            Check(!history.Commit(next, out _) && history.Document.sections.Count == 2, "Duplicate section markers must be rejected.");
            next.sections[2] = new SpinMapDocument.Section(float.NaN, "Invalid");
            Check(!next.TryValidate(out _), "Section positions must be finite.");
            next.sections[2] = new SpinMapDocument.Section(3, " ");
            Check(!next.TryValidate(out _), "Section markers need readable names.");
            history.Undo();
            Check(!history.IsDirty && history.Document.sections.Count == 0, "Undo must restore the old section list.");
        }

        private static void Validation()
        {
            var map = Map();
            Check(map.TryValidate(out _), "Valid map rejected.");
            Check(Math.Abs(map.TimeAtBeat(2) - 1.5) < .0001 && Math.Abs(map.BeatAtTime(1.5) - 2) < .0001,
                "BPM and first beat offset must convert in both directions.");
            foreach (string audio in new[] { "../song.wav", "..\\song.wav", "C:song.wav", "song.exe", "song\0.wav" })
            { map.audioFile = audio; Check(!map.TryValidate(out _), "Unsafe audio reference accepted: " + audio); }
            map.audioFile = "music.wav";
            Check(map.TryValidate(out _), "A neighboring WAV file must be allowed.");
            map.bpm = float.NaN; Check(!map.TryValidate(out _), "Nonfinite BPM accepted.");
            map = Map(); map.firstBeatOffset = 1e30f; Check(!map.TryValidate(out _), "Offsets must not overflow the visible grid.");
            map = Map(); map.version = 99; Check(!map.TryValidate(out _), "Unknown map version accepted.");
            map = Map(); map.id = "../bad"; Check(!map.TryValidate(out _), "Invalid save ID accepted.");
            map = Map(); map.notes.Add(new SpinTrack.Note(4, 3)); Check(!map.TryValidate(out _), "Invalid orbit accepted.");
            map = Map(); map.notes.Add(new SpinTrack.Note(4, 0, (NoteKind)99)); Check(!map.TryValidate(out _), "Unknown note kind accepted.");
            map = Map(); map.notes.Add(new SpinTrack.Note(4, 0, NoteKind.Hold)); Check(!map.TryValidate(out _), "Zero-length hold accepted.");
            map = Map(); map.notes.Add(new SpinTrack.Note(4, 0, NoteKind.Tap, LaneKey.First, 1)); Check(!map.TryValidate(out _), "Tap duration accepted.");
            map = Map(); map.notes.Add(new SpinTrack.Note(1, 0)); Check(!map.TryValidate(out _), "Same-orbit duplicate accepted.");
            map = Map();
            var clip = new AudioClip { length = 20 };
            SpinTrack track = SpinTrack.FromMap(map, clip);
            Check(track.TryValidate(out _), "Editor maps must enter the actual gameplay validator.");
            Check(track.ProgressId == "custom:" + map.id && track.Lanes[0].FirstKey == "F"
                && track.Lanes[0].SecondKey == "E" && track.Lanes[1].FirstKey == "J"
                && track.Lanes[1].SecondKey == "I", "Editor tracks must retain fixed orbit routing and isolated progress IDs.");
            map.notes.Clear(); Check(track.Notes.Count == 2, "Playtesting must use an independent note snapshot.");
            var copied = SpinMapDocument.FromTrack(track);
            Check(copied.id != map.id && copied.notes.Count == 2 && copied.firstBeatOffset == .5f, "Official editing must start a new map identity.");
            copied.notes.Add(new SpinTrack.Note(2.5f, 1));
            Check(SpinTrack.FromMap(copied, clip).TryValidate(out _), "A tap on the other key during a hold must remain playable.");
            copied.notes.Add(new SpinTrack.Note(2.25f, 1, NoteKind.Hold, LaneKey.First, 3));
            Check(!SpinTrack.FromMap(copied, clip).TryValidate(out _), "Overbooking both held orbit keys must fail gameplay validation.");
        }
        private static void Persistence()
        {
            string temporary = Path.GetFullPath(Path.Combine(Path.GetTempPath(), "SpinMapChecks-" + Guid.NewGuid().ToString("N")));
            Check(string.Equals(Path.GetDirectoryName(temporary), Path.GetFullPath(Path.GetTempPath()).TrimEnd(Path.DirectorySeparatorChar), StringComparison.OrdinalIgnoreCase),
                "Test storage must stay directly under the system temporary directory.");
            Application.persistentDataPath = temporary;
            Directory.CreateDirectory(temporary);
            try
            {
                var map = Map();
                map.artist = "Composer / mapper";
                map.description = "First line\nSecond line: \"map details\"";
                map.sections.Add(new SpinMapDocument.Section(1, "Intro"));
                map.effects.Add(new MapEffectCue { beat = 1, style = StageBackdropStyle.GravityDrive,
                    primary = "#FF784A", secondary = "#FFD68C", energy = 1, zoom = 1.14f, flash = .9f, flashBeats = .4f });
                var clip = new AudioClip { frequency = 8, samples = 16, channels = 2, length = 2 };
                string path = MapFileStore.Save(map, clip, "", out _);
                SpinMapDocument loaded = MapFileStore.Read(path, out string audio);
                Check(loaded.id == map.id && loaded.notes.Count == 2 && loaded.notes[1].Key == LaneKey.Second,
                    "Portable map roundtrip must preserve notes and identity.");
                Check(loaded.artist == map.artist && loaded.description == map.description,
                    "Artist and multiline description from the save dialog must survive a file roundtrip.");
                Check(loaded.sections.Count == 1 && loaded.sections[0].beat == 1 && loaded.sections[0].name == "Intro",
                    "Section names and beats must survive a file roundtrip.");
                var trackWithEffects = SpinTrack.FromMap(loaded, clip);
                Check(trackWithEffects.Effects.Count == 1 && trackWithEffects.Effects[0].style == StageBackdropStyle.GravityDrive
                    && trackWithEffects.Effects[0].zoom == 1.14f && trackWithEffects.Effects[0].flashBeats == .4f,
                    "Saved effects must load into the same track used by preview and play.");
                var badEffect = loaded.effects[0]; badEffect.primary = "invalid";
                var editedEffect = loaded.Copy();
                editedEffect.effects[0] = badEffect;
                Check(!editedEffect.TryValidate(out _) && loaded.TryValidate(out _),
                    "Invalid cue colors must fail without changing the original document.");
                string customPath = Path.Combine(temporary, "Chosen folder", "My map.json");
                string original = File.ReadAllText(path);
                Check(MapFileStore.Save(map, clip, audio, out string copiedAudio, customPath) == customPath
                    && MapFileStore.Read(customPath, out string readAudio).id == map.id && readAudio == copiedAudio
                    && Path.GetDirectoryName(copiedAudio) == Path.GetDirectoryName(customPath)
                    && File.ReadAllBytes(copiedAudio).Length == File.ReadAllBytes(audio).Length,
                    "A chosen save path must keep the JSON and its audio together and reopen with the same ID.");
                var editedCopy = MapFileStore.Read(customPath, out _);
                editedCopy.title = "EDITED COPY";
                MapFileStore.Save(editedCopy, clip, copiedAudio, out string reusedCopyAudio, customPath);
                Check(MapFileStore.Read(customPath, out _).title == "EDITED COPY" && reusedCopyAudio == copiedAudio
                    && File.ReadAllText(path) == original, "Saving the active copy must update only its file and reuse its audio.");
                Reject(() => MapFileStore.Save(map, clip, audio, out _, copiedAudio),
                    "Saving a map must reject writing over an audio filename.");
                byte[] wave = File.ReadAllBytes(audio);
                Check(Encoding.ASCII.GetString(wave, 0, 4) == "RIFF" && wave.Length == 44 + 16 * 2 * 2,
                    "Official audio must export a correctly sized PCM WAV.");
                map.title = "SECOND REVISION";
                MapFileStore.Save(map, clip, audio, out _);
                Check(MapFileStore.Read(path, out string reused).title == "SECOND REVISION" && reused == audio,
                    "Repeated saves must reuse unchanged audio.");
                Check(MapFileStore.Read(path + ".bak", out _).title == "TEST MAP", "A save must preserve the previous JSON revision.");
                var broken = map.Copy(); broken.audioFile = "../outside.wav";
                string badPath = Path.Combine(temporary, "bad.json");
                File.WriteAllText(badPath, JsonUtility.ToJson(broken));
                Reject(() => MapFileStore.Read(badPath, out _), "Imports must reject audio path traversal.");
                File.WriteAllText(badPath, "{broken");
                Reject(() => MapFileStore.Read(badPath, out _), "Malformed JSON must be reported as an import error.");
                string prior = File.ReadAllText(path);
                var invalidMetadata = map.Copy(); invalidMetadata.artist = new string('a', 201);
                Reject(() => MapFileStore.Save(invalidMetadata, clip, audio, out _), "Invalid dialog metadata must reject saving.");
                Check(File.ReadAllText(path) == prior, "Rejected save metadata must preserve the previous map file.");
                broken = map.Copy(); broken.id = Guid.NewGuid().ToString("N");
                clip.Readable = false;
                Reject(() => MapFileStore.Save(broken, clip, "", out _), "Unreadable official audio must fail without publishing a map.");
                Check(File.ReadAllText(path) == prior && !File.Exists(Path.Combine(MapFileStore.Root, broken.id, "map.json")),
                    "Failed audio export must not replace a working map or create a broken JSON file.");
                clip.Readable = true;
                broken = map.Copy(); broken.id = Guid.NewGuid().ToString("N"); broken.notes.Clear();
                string draft = MapFileStore.Save(broken, clip, audio, out _);
                Check(MapFileStore.Read(draft, out _).notes.Count == 0, "Empty drafts must be saveable and reloadable.");
            }
            finally
            {
                if (Directory.Exists(temporary) && string.Equals(Path.GetDirectoryName(temporary),
                    Path.GetFullPath(Path.GetTempPath()).TrimEnd(Path.DirectorySeparatorChar), StringComparison.OrdinalIgnoreCase))
                    Directory.Delete(temporary, true);
            }
        }
    }
}
