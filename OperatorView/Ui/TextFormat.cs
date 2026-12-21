using UnityEngine;

namespace HammerheadKamikaze.OperatorView.Ui
{
    /// <summary>Small text helpers shared by the operator view's screens.</summary>
    internal static class TextFormat
    {
        /// <summary>Seconds as "mm:ss".</summary>
        public static string MinutesSeconds(float seconds)
        {
            int total = Mathf.Max(0, Mathf.RoundToInt(seconds));
            return (total / 60).ToString("00") + ":" + (total % 60).ToString("00");
        }

        /// <summary>Player and base names are user-controlled; keeps them from being parsed as TMP rich-text tags.</summary>
        public static string Clean(string text)
        {
            return string.IsNullOrEmpty(text) ? string.Empty : text.Replace('<', '(').Replace('>', ')');
        }

        public static string Truncate(string text, int max)
        {
            return text.Length <= max ? text : text.Substring(0, max);
        }
    }
}
