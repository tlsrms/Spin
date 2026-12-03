using System;
using System.Collections.Generic;
using UnityEngine;

namespace Spin.Rhythm
{
    public static class StageProgressStore
    {
        private const string Prefix = "Spin.Conquest.v1.";
        private static readonly Dictionary<string, StageProgressRecord> records = new Dictionary<string, StageProgressRecord>();

        public static StageProgressRecord Get(SpinTrack track)
        {
            if (track == null) return new StageProgressRecord();
            string id = track.ProgressId;
            if (records.TryGetValue(id, out StageProgressRecord cached)) return cached;
            StageProgressRecord result = null;
            string json = PlayerPrefs.GetString(Prefix + id, string.Empty);
            if (!string.IsNullOrEmpty(json))
            {
                try { result = JsonUtility.FromJson<StageProgressRecord>(json); }
                catch (ArgumentException) { Debug.LogWarning($"SPIN: Ignoring invalid progress for {track.name}."); }
            }
            if (result == null || !result.IsValidSave) result = new StageProgressRecord();
            else result = result.WithCurrentScoreScale();
            records[id] = result;
            return result;
        }

        // Called only when the session resolves every note and reaches the end of the song.
        public static void RecordCompletion(SpinTrack track, RunResult result)
        {
            if (track == null) return;
            StageProgressRecord previous = Get(track);
            StageProgressRecord next = previous.WithCompletion(result);
            if (ReferenceEquals(previous, next)) return;
            records[track.ProgressId] = next;
            try
            {
                PlayerPrefs.SetString(Prefix + track.ProgressId, JsonUtility.ToJson(next));
                PlayerPrefs.Save();
            }
            catch (PlayerPrefsException error)
            {
                // A storage failure must not prevent the results screen from opening.
                Debug.LogWarning($"SPIN: Could not save conquest for {track.name}: {error.Message}");
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCache() => records.Clear();
    }
}
