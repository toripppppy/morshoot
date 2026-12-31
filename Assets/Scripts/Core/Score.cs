using System;

namespace Morshoot.Core
{
    /// <summary>得点の決まり。</summary>
    public readonly struct ScoreRules
    {
        public ScoreRules(int pointsPerSymbol, int comboPerMultiplier, int maxMultiplier, double wordBonus = 0, double wallBonus = 1)
        {
            PointsPerSymbol = pointsPerSymbol;
            ComboPerMultiplier = comboPerMultiplier;
            MaxMultiplier = maxMultiplier;
            WordBonus = wordBonus;
            WallBonus = wallBonus;
        }

        /// <summary>符号1打あたりの基本点</summary>
        public int PointsPerSymbol { get; }

        /// <summary>倍率が1上がるまでに倒す数</summary>
        public int ComboPerMultiplier { get; }

        public int MaxMultiplier { get; }

        /// <summary>単語をすべて倒したときに、全部の文字の基本点に掛けて加える数</summary>
        public double WordBonus { get; }

        /// <summary>壁を壊したときに、得点に掛ける数</summary>
        public double WallBonus { get; }
    }

    /// <summary>得点とコンボ。仕様: docs/core/04-stage-and-progression.md</summary>
    public sealed class Score
    {
        public long Points { get; private set; }

        /// <summary>誤入力なしで続けて倒した数</summary>
        public int Combo { get; private set; }

        public int MaxCombo { get; private set; }

        /// <summary>倒した敵の数。ボスが出したものは数えない。誤入力しても減らない</summary>
        public int Defeats { get; private set; }

        /// <summary>次に倒したときの倍率</summary>
        public int Multiplier(ScoreRules rules)
        {
            return Math.Min(rules.MaxMultiplier, 1 + (Combo / rules.ComboPerMultiplier));
        }

        /// <summary>1打を撃つたびに呼ぶ。標的がなかった1打は、得点にもコンボにも影響しない。
        /// 壁なら isWall を true にする。入った得点を返す。
        /// ボスが出したものなら isSummoned を true にする。コンボだけが増え、得点と倒した数には入れない。</summary>
        public long Record(Shot shot, ScoreRules rules, bool isWall = false, bool isSummoned = false)
        {
            if (shot.Result == StrikeResult.Rejected)
            {
                Combo = 0;
            }
            else if (shot.Result == StrikeResult.Defeated)
            {
                if (isSummoned)
                {
                    Combo++;
                    MaxCombo = Math.Max(MaxCombo, Combo);
                    return 0;
                }

                var bonus = isWall ? rules.WallBonus : 1;
                var points = (long)Math.Round((long)shot.Target.Code.Count * rules.PointsPerSymbol * Multiplier(rules) * bonus);
                Points += points;
                Combo++;
                Defeats++;
                MaxCombo = Math.Max(MaxCombo, Combo);
                return points;
            }

            return 0;
        }

        /// <summary>単語をすべて倒したときに呼び、加えた得点を返す。multiplier には、最後の文字を倒したときの倍率を渡す。</summary>
        public long AddWordBonus(int strokes, int multiplier, ScoreRules rules)
        {
            var points = (long)Math.Round((long)strokes * rules.PointsPerSymbol * multiplier * rules.WordBonus);
            Points += points;
            return points;
        }
    }
}
