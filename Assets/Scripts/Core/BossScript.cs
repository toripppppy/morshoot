using System.Collections.Generic;
using System.Linq;

namespace Morshoot.Core
{
    /// <summary>ボスの1段階。文字をすべて倒すと、次の段階の単語へ組み変わる。</summary>
    public sealed class BossPhase
    {
        /// <summary>1段階に並べられる文字数。これを超えると、端の文字がプレイ領域からはみ出す</summary>
        public const int MaxLetters = 7;

        public BossPhase(string letters)
        {
            Letters = letters;
        }

        public string Letters { get; }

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
