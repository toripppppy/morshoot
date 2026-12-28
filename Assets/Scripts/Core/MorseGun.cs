using System;
using System.Collections.Generic;

namespace Morshoot.Core
{
    /// <summary>発射した1打。標的がなかったときは Target と Result が null になる。</summary>
    public readonly struct Shot
    {
        public Shot(MorseSymbol symbol, CodedTarget target, StrikeResult? result)
        {
            Symbol = symbol;
            Target = target;
            Result = result;
        }

        public MorseSymbol Symbol { get; }

        public CodedTarget Target { get; }

        public StrikeResult? Result { get; }
    }

    /// <summary>
    /// ボタンの入力を、標的への1打に変える。フレームごとに UpdateCandidates、届いた入力(発生順)、Tick の順に呼ぶ。
    /// </summary>
    public sealed class MorseGun
    {
        private readonly MorseKey _key;
        private readonly Targeting _targeting;
        private readonly double _errorLockout;

        public MorseGun(double dashThreshold, double errorLockout, double range)
        {
            if (!(errorLockout >= 0))
            {
                throw new ArgumentOutOfRangeException(nameof(errorLockout), errorLockout, "無視する長さは0秒以上にする");
            }

            _key = new MorseKey(dashThreshold);
            _targeting = new Targeting(range);
            _errorLockout = errorLockout;
        }

        public CodedTarget CurrentTarget => _targeting.Current;

        public bool IsLocked => _targeting.IsLocked;

        public void UpdateCandidates(IEnumerable<TargetCandidate> candidates)
        {
            _targeting.UpdateCandidates(candidates);
        }

        public void Press(double time)
        {
            _key.Press(time);
        }

        public Shot? Release(double time)
        {
            return Fire(_key.Release(time), time);
        }

        public Shot? Tick(double time)
        {
            return Fire(_key.Tick(time), time);
        }

        public void CancelPress()
        {
            _key.Cancel();
        }

        private Shot? Fire(MorseSymbol? symbol, double time)
        {
            if (symbol == null)
            {
                return null;
            }

            var strike = _targeting.Strike(symbol.Value);
            if (strike?.Result == StrikeResult.Rejected)
            {
                // 長点は境界に達した時刻に打たれている。フレームの遅れで無視が延びないよう、そこから数える。
                var firedAt = symbol == MorseSymbol.Dash ? _key.DashAt : time;
                _key.IgnorePressesUntil(firedAt + _errorLockout);
            }

            return new Shot(symbol.Value, strike?.Target, strike?.Result);
        }
    }
}
