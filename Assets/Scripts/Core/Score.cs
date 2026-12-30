using System;

namespace Morshoot.Core
{
    /// <summary>得点の決まり。</summary>
    public readonly struct ScoreRules
    {
        public ScoreRules(int pointsPerSymbol, int comboPerMultiplier, int maxMultiplier, double memoryBonus = 1)
        {
            PointsPerSymbol = pointsPerSymbol;
            ComboPerMultiplier = comboPerMultiplier;
            MaxMultiplier = maxMultiplier;
            MemoryBonus = memoryBonus;
        }

        /// <summary>符号1打あたりの基本点</summary>
        public int PointsPerSymbol { get; }

        /// <summary>倍率が1上がるまでに倒す数</summary>
        public int ComboPerMultiplier { get; }

        public int MaxMultiplier { get; }

        /// <summary>符号の表示なしで倒したときに、得点に掛ける数</summary>
        public double MemoryBonus { get; }
    }

    /// <summary>得点とコンボ。仕様: docs/core/04-stage-and-progression.md</summary>
    public sealed class Score
    {
        public long Points { get; private set; }

        /// <summary>誤入力なしで続けて倒した数</summary>
        public int Combo { get; private set; }

        public int MaxCombo { get; private set; }

        /// <summary>次に倒したときの倍率</summary>
        public int Multiplier(ScoreRules rules)
        {
            return Math.Min(rules.MaxMultiplier, 1 + (Combo / rules.ComboPerMultiplier));
        }

        /// <summary>1打を撃つたびに呼ぶ。標的がなかった1打は、得点にもコンボにも影響しない。
        /// 標的の符号を表示していなければ、fromMemory を true にする。</summary>
        public void Record(Shot shot, ScoreRules rules, bool fromMemory = false)
        {
            if (shot.Result == StrikeResult.Rejected)
            {
                Combo = 0;
            }
            else if (shot.Result == StrikeResult.Defeated)
            {
                var points = (long)shot.Target.Code.Count * rules.PointsPerSymbol * Multiplier(rules);
                Points += fromMemory ? (long)Math.Round(points * rules.MemoryBonus) : points;
                Combo++;
                MaxCombo = Math.Max(MaxCombo, Combo);
            }
        }
    }
}
