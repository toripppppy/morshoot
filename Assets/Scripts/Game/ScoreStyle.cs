using Morshoot.Core;

namespace Morshoot.Game
{
    /// <summary>得点の見せ方。どの画面でも、理論値を黄色にする。</summary>
    public static class ScoreStyle
    {
        private const string PerfectColor = "#FFD900";

        public static string Show(ScoreEntry entry)
        {
            return entry.IsPerfect ? $"<color={PerfectColor}>{entry.Points}</color>" : entry.Points.ToString();
        }
    }
}
