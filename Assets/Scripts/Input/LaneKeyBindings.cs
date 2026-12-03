using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Spin.Rhythm
{
    // Maps lane IDs to unique keys and persists assignments; it does not own input actions.
    internal sealed class LaneKeyBindings
    {
        private const string PreferencePrefix = "Spin.LaneKey.";
        private static readonly Key[] FallbackKeys = { Key.F, Key.E, Key.J, Key.I, Key.D, Key.K, Key.S, Key.L };
        private IReadOnlyList<SpinTrack.Lane> lanes = Array.Empty<SpinTrack.Lane>();
        private Key[] keys = Array.Empty<Key>();

        public int Count => lanes.Count;
        public Key this[int lane, LaneKey key] => keys[lane * 2 + (int)key];
        public string Label(int lane, LaneKey key) => lane >= 0 && lane < Count
            && (key == LaneKey.First || key == LaneKey.Second) ? this[lane, key].ToString().ToUpperInvariant() : "?";

        public void Clear()
        {
            lanes = Array.Empty<SpinTrack.Lane>();
            keys = Array.Empty<Key>();
        }

        public void Reload(IReadOnlyList<SpinTrack.Lane> definitions, bool loadSaved)
        {
            lanes = definitions;
            keys = new Key[lanes.Count * 2];
            var used = new HashSet<Key>();
            for (int slot = 0; slot < keys.Length; slot++)
            {
                int lane = slot / 2;
                SpinTrack.Lane definition = lanes[lane];
                string defaultKey = definition.KeyLabel((LaneKey)(slot % 2));
                string value = loadSaved
                    ? PlayerPrefs.GetString(PreferenceKey(slot), defaultKey) : defaultKey;
                if (!Enum.TryParse(value, true, out Key key) || !IsAssignable(key) || used.Contains(key))
                {
                    key = Key.None;
                    foreach (Key fallback in FallbackKeys)
                        if (!used.Contains(fallback)) { key = fallback; break; }
                }
                keys[slot] = key;
                used.Add(key);
            }
        }

        public bool TryRebind(int lane, LaneKey key, Key selected)
        {
            if (lane < 0 || lane >= Count || (key != LaneKey.First && key != LaneKey.Second)
                || !IsAssignable(selected)) return false;
            int slot = lane * 2 + (int)key;
            int occupiedSlot = Array.IndexOf(keys, selected);
            if (occupiedSlot >= 0) keys[occupiedSlot] = keys[slot];
            keys[slot] = selected;
            for (int index = 0; index < keys.Length; index++)
                PlayerPrefs.SetString(PreferenceKey(index), keys[index].ToString());
            PlayerPrefs.Save();
            return true;
        }

        // Keep each default key's saved binding when orbit pairs change.
        private string PreferenceKey(int slot)
        {
            switch (lanes[slot / 2].KeyLabel((LaneKey)(slot % 2)).ToUpperInvariant())
            {
                case "F": return PreferencePrefix + "ring-1";
                case "J": return PreferencePrefix + "ring-2";
                case "E": return PreferencePrefix + "ring-1.Secondary";
                case "I": return PreferencePrefix + "ring-2.Secondary";
                default: throw new InvalidOperationException("Unknown fixed-orbit key.");
            }
        }

        private static bool IsAssignable(Key key) => Enum.IsDefined(typeof(Key), key)
            && key != Key.None && key != Key.Space && key != Key.R && key != Key.Escape;
    }
}
