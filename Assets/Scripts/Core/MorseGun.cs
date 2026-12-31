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
    /// ボタンの入力を、標的への1打に変える。フレームごとに、届いた入力(発生順)、Tick の順に呼ぶ。
    /// 1打で標的が変わるため、どちらもその直前に UpdateCandidates を呼ぶ。
    /// </summary>
    public sealed class MorseGun
    {
        private readonly MorseKey _key;
        private readonly Targeting _targeting;
        private double _errorLockout;
        private double _ignoreUntil = double.NegativeInfinity;

        public MorseGun(double dashThreshold, double errorLockout, double range)
        {
            _key = new MorseKey(dashThreshold);
            _targeting = new Targeting(range);
            ErrorLockout = errorLockout;
        }

        /// <summary>短点と長点の境界(秒)。変えると、次に押したときから効く。</summary>
        public double DashThreshold
        {
            get => _key.DashThreshold;
            set => _key.DashThreshold = value;
        }

        /// <summary>誤入力の直後に入力を無視する長さ(秒)</summary>
        public double ErrorLockout
        {
            get => _errorLockout;
            set => _errorLockout = value >= 0
                ? value
                : throw new ArgumentOutOfRangeException(nameof(value), value, "無視する長さは0秒以上にする");
        }

        public CodedTarget CurrentTarget => _targeting.Current;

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
            // 長点は境界に達した時刻に打たれている。フレームの遅れで無視が延びないよう、そこから数える。
            var symbol = _key.Release(time);
            return Fire(symbol, symbol == MorseSymbol.Dash ? _key.DashAt : time);
        }

        public Shot? Tick(double time)
        {
            return Fire(_key.Tick(time), _key.DashAt);
        }

        /// <summary>長短を測らず、押した時刻に、決まった1打を撃つ。</summary>
        public Shot? Strike(MorseSymbol symbol, double time)
        {
            return time < _ignoreUntil ? null : Fire(symbol, time);
        }

        public void CancelPress()
        {
            _key.Cancel();
        }

        private Shot? Fire(MorseSymbol? symbol, double firedAt)
        {
            if (symbol == null)
            {
                return null;
            }

            var strike = _targeting.Strike(symbol.Value);
            if (strike?.Result == StrikeResult.Rejected)
            {
                _ignoreUntil = firedAt + _errorLockout;
                _key.IgnorePressesUntil(_ignoreUntil);
            }

            return new Shot(symbol.Value, strike?.Target, strike?.Result);
        }
    }
}
