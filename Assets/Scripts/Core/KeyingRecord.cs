using System.Collections.Generic;
using System.Linq;

namespace Morshoot.Core
{
    /// <summary>打鍵の正確さの記録。結果画面に出す。仕様: docs/core/04-stage-and-progression.md</summary>
    public sealed class KeyingRecord
    {
        private readonly Dictionary<char, int> _mistakes = new();
        private int _correct;

        /// <summary>正しい打鍵の割合(%)。端数は切り捨て、100 は誤りがないときだけにする。1打も当てていなければ null</summary>
        public int? AccuracyPercent
        {
            get
            {
                var total = _correct + _mistakes.Values.Sum();
                return total == 0 ? null : (int)(_correct * 100L / total);
            }
        }

        /// <summary>文字ごとの誤入力の数。多い順で、同じ数なら符号表の順。誤っていない文字は含まない。</summary>
        public IEnumerable<(char Letter, int Count)> Mistakes =>
            MorseCode.Letters.Where(_mistakes.ContainsKey).Select(letter => (letter, _mistakes[letter])).OrderByDescending(mistake => mistake.Item2);

        /// <summary>1打を撃つたびに呼ぶ。標的がなかった1打は数えない。</summary>
        public void Record(Shot shot)
        {
            if (shot.Result == StrikeResult.Rejected)
            {
                var letter = MorseCode.LetterOf(shot.Target.Code);
                _mistakes[letter] = _mistakes.GetValueOrDefault(letter) + 1;
            }
            else if (shot.Result != null)
            {
                _correct++;
            }
        }
    }
}
