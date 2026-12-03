using System;
using System.Collections.Generic;
using UnityEngine;

namespace Spin.Rhythm
{
    [CreateAssetMenu(menuName = "SPIN/Level", fileName = "Level")]
    public sealed class SpinLevel : ScriptableObject
    {
        [SerializeField, Min(1)] private int number = 1;
        [SerializeField] private string displayName = "FIRST ORBIT";
        [SerializeField, TextArea(2, 5)] private string description;
        [SerializeField] private SpinTrack[] tracks = Array.Empty<SpinTrack>();

        public int Number => number;
        public string DisplayName => displayName;
        public string Description => description;
        public IReadOnlyList<SpinTrack> Tracks => tracks;
    }
}
