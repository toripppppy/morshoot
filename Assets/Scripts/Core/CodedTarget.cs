using System;
using System.Collections.Generic;
using System.Linq;

namespace Morshoot.Core
{
    public enum StrikeResult
    {
        /// <summary>正しい1打。符号はまだ残っている。</summary>
        Hit,

        /// <summary>最後の1打が正しく、撃破が確定した。</summary>
        Defeated,

        /// <summary>誤った1打。弾かれ、最初から打ち直しになる。</summary>
        Rejected,
    }

    /// <summary>
    /// 符号を持つ標的。雑魚、ボスの文字、障壁などで共通に使う。仕様: docs/core/02-morse-combat.md
    /// 正誤と撃破は発射した時点で確定し、弾の着弾を待たない。
    /// </summary>
    public sealed class CodedTarget
    {
        private readonly MorseSymbol[] _code;

        public CodedTarget(IEnumerable<MorseSymbol> code)
        {
            _code = code.ToArray();
            if (_code.Length == 0)
            {
                throw new ArgumentException("符号は1打以上にする", nameof(code));
            }
        }

        public IReadOnlyList<MorseSymbol> Code => _code;

        /// <summary>正しく打ち終えた数</summary>
        public int Progress { get; private set; }

        /// <summary>誤った1打を、それまでに正しく打てていた数と一緒に知らせる。</summary>
        public event Action<MorseSymbol, int> Rejected;

        /// <summary>一度でも誤って打たれたら true。Rejected を知らせた後に変わる。</summary>
        public bool WasMistaken { get; private set; }

        public bool IsDefeated => Progress == _code.Length;

        public StrikeResult Strike(MorseSymbol symbol)
        {
            if (IsDefeated)
            {
                throw new InvalidOperationException("撃破が確定した標的は打てない");
            }

            if (_code[Progress] != symbol)
            {
                var correct = Progress;
                Progress = 0;
                Rejected?.Invoke(symbol, correct);
                WasMistaken = true;
                return StrikeResult.Rejected;
            }

            Progress++;
            return IsDefeated ? StrikeResult.Defeated : StrikeResult.Hit;
        }

        /// <summary>射程外に出たときなど、打ちかけの入力を最初に戻す。撃破は取り消さない。</summary>
        public void ResetProgress()
        {
            if (!IsDefeated)
            {
                Progress = 0;
            }
        }
    }
}
