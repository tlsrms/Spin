using UnityEngine;

namespace Spin.Rhythm
{
    // Shared grade colors for note labels, impacts, accuracy and result history.
    internal static class JudgementPalette
    {
        public static readonly Color Perfect = new Color(.42f, 1f, .62f);
        public static readonly Color Good = new Color(1f, 1f, 1f);
        public static readonly Color Miss = new Color(1f, .28f, .22f);

        public static Color For(HitResult result) => For(result.Grade);

        public static Color For(HitGrade grade)
        {
            switch (grade)
            {
                case HitGrade.Perfect: return Perfect;
                case HitGrade.Great:
                case HitGrade.Good: return Good;
                default: return Miss;
            }
        }
    }
}
