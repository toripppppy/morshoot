using System.Collections.Generic;

namespace Morshoot.Core
{
    /// <summary>文字ごとの慣れ。慣れた文字は、符号の表示を消す。仕様: docs/core/04-stage-and-progression.md</summary>
    public sealed class LetterStudy
    {
        private readonly Dictionary<char, int> _defeats = new();

        /// <summary>最後に誤ってから、required 回以上倒していれば true</summary>
        public bool IsMastered(char letter, int required)
        {
            return _defeats.GetValueOrDefault(letter) >= required;
        }

        /// <summary>1打を撃つたびに呼ぶ。標的がなかった1打は影響しない。</summary>
        public void Record(Shot shot)
        {
            if (shot.Result == StrikeResult.Defeated)
            {
                var letter = MorseCode.LetterOf(shot.Target.Code);
                _defeats[letter] = _defeats.GetValueOrDefault(letter) + 1;
            }
            else if (shot.Result == StrikeResult.Rejected)
            {
                _defeats[MorseCode.LetterOf(shot.Target.Code)] = 0;
            }
        }
    }
}
