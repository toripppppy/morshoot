using System.Collections.Generic;
using System.Linq;

namespace Morshoot.Core
{
    /// <summary>ボスの攻撃の種類。出現表には、小文字の名前で書く。</summary>
    public enum BossAttackKind
    {
        /// <summary>自機へ扇の形に撃つ。1発なら狙い撃ち</summary>
        Fan,

        /// <summary>円の形に撃つ。</summary>
        Ring,

        /// <summary>隙間を1つ空けて、横一列に降らせる。</summary>
        Rain,

        /// <summary>うねる弾を続けて撃つ。</summary>
        Snake,

        /// <summary>線で知らせてから、雷を落とす。</summary>
        Bolt,

        /// <summary>向きを回しながら撃ち続ける。</summary>
        Spiral,

        /// <summary>扇を端から端まで振る。</summary>
        Breath,

        /// <summary>残っている文字がすべて撃つ。</summary>
        Heads,

        /// <summary>壁を下ろす。</summary>
        Wall,

        /// <summary>自機の真上へ、文字を落とす。</summary>
        Spike,
    }

    /// <summary>一定の間隔で繰り返す、ボスの攻撃</summary>
    public sealed class BossAttack
    {
        public BossAttack(BossAttackKind kind, float interval, float amount, IReadOnlyList<string> letters = null)
        {
            Kind = kind;
            Interval = interval;
            Amount = amount;
            Letters = letters;
        }

        public BossAttackKind Kind { get; }

        /// <summary>繰り返す間隔(秒)</summary>
        public float Interval { get; }

        /// <summary>弾の数。雨では隙間の幅</summary>
        public float Amount { get; }

        /// <summary>壁なら順に出す形、棘なら落とす文字を並べた1つの文字列。ほかは null</summary>
        public IReadOnlyList<string> Letters { get; }
    }

    /// <summary>ボスの1段階。文字をすべて倒すと、次の段階の単語へ組み変わる。</summary>
    public sealed class BossPhase
    {
        /// <summary>1段階に並べられる文字数。もとのプレイ領域に収まるのは7文字までで、それより長ければ領域を広げる</summary>
        public const int MaxLetters = 8;

        public BossPhase(string letters, bool isCircle = false, bool isReversed = false, IReadOnlyList<BossAttack> attacks = null)
        {
            Letters = letters;
            IsCircle = isCircle;
            IsReversed = isReversed;
            Attacks = attacks ?? new BossAttack[0];
        }

        public string Letters { get; }

        /// <summary>横一列ではなく、輪に並んで回るなら true</summary>
        public bool IsCircle { get; }

        /// <summary>右の文字から順に打つなら true</summary>
        public bool IsReversed { get; }

        /// <summary>同時に続ける攻撃。空なら、自機へ1発ずつ撃つ</summary>
        public IReadOnlyList<BossAttack> Attacks { get; }

        /// <summary>
        /// 次の単語の各文字に使う、前の単語の文字の番号。新しく現れる文字は -1。
        /// 同じ文字が複数あれば、前の単語にある数だけ、左から順に使う。
        /// </summary>
        public static int[] Carry(string from, string to)
        {
            var used = new HashSet<int>();
            return to.Select(letter =>
            {
                for (var i = 0; i < from.Length; i++)
                {
                    if (from[i] == letter && used.Add(i))
                    {
                        return i;
                    }
                }

                return -1;
            }).ToArray();
        }
    }

    /// <summary>ステージの最後に出るボス</summary>
    public readonly struct BossSpawn
    {
        public BossSpawn(double time, IReadOnlyList<BossPhase> phases)
        {
            Time = time;
            Phases = phases;
        }

        /// <summary>早くてもこの秒数までは出ない。ほかの敵が残っていれば、いなくなるまで待つ。</summary>
        public double Time { get; }

        /// <summary>戦う順に並んだ段階。1つ以上ある</summary>
        public IReadOnlyList<BossPhase> Phases { get; }

        /// <summary>すべての段階の文字を、倒す順につなげたもの</summary>
        public string Letters => string.Concat(Phases.Select(phase => phase.Letters));
    }
}
