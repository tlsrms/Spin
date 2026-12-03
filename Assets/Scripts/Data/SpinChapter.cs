using System;
using System.Collections.Generic;
using UnityEngine;

namespace Spin.Rhythm
{
    // One chapter is one galaxy. Levels contain the numbered playable stages.
    [CreateAssetMenu(menuName = "SPIN/Chapter Galaxy", fileName = "ChapterGalaxy")]
    public sealed class SpinChapter : ScriptableObject
    {
        [SerializeField, Min(1)] private int number = 1;
        [SerializeField] private string displayName = "FIRST LIGHT";
        [SerializeField, TextArea(2, 5)] private string description;
        [SerializeField] private Color primary = new Color(.42f, .60f, .9f);
        [SerializeField] private Color secondary = new Color(.98f, .65f, .44f);
        [SerializeField] private SpinLevel[] levels = Array.Empty<SpinLevel>();

        public int Number => number;
        public string DisplayName => displayName;
        public string Description => description;
        public Color Primary => primary;
        public Color Secondary => secondary;
        public IReadOnlyList<SpinLevel> Levels => levels;
    }
}
