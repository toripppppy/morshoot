using System;

namespace Morshoot.Core
{
    /// <summary>
    /// 1つのボタンの長短を、短点と長点に分ける。仕様: docs/core/02-morse-combat.md
    /// 時刻は入力の発生時刻(秒)で渡す。フレームごとに、届いた入力を発生順に渡してから Tick を呼ぶ。
    /// </summary>
    public sealed class MorseKey
    {
        private double _dashThreshold;
        private double _ignoreUntil = double.NegativeInfinity;
        private State _state = State.Up;

        public MorseKey(double dashThreshold)
        {
            DashThreshold = dashThreshold;
        }

        private enum State
        {
            Up,
            Held,
            DashSent,
        }

        /// <summary>短点と長点の境界(秒)。変えると、次に押したときから効く。</summary>
        public double DashThreshold
        {
            get => _dashThreshold;
            set => _dashThreshold = value > 0
                ? value
                : throw new ArgumentOutOfRangeException(nameof(value), value, "境界は正の秒数にする");
        }

        /// <summary>最後の押下が長点になる時刻(押した時刻 + 境界)</summary>
        public double DashAt { get; private set; }

        public void Press(double time)
        {
            if (_state != State.Up || time < _ignoreUntil)
            {
                return;
            }

            DashAt = time + _dashThreshold;
            _state = State.Held;
        }

        /// <summary>境界より前に離すと短点になる。Tick より先に境界を超えて離した場合は長点になる。</summary>
        public MorseSymbol? Release(double time)
        {
            var wasHeld = _state == State.Held;
            _state = State.Up;
            if (!wasHeld)
            {
                return null;
            }

            return time < DashAt ? MorseSymbol.Dot : MorseSymbol.Dash;
        }

        /// <summary>押したまま境界に達していれば、長点を1回だけ返す。</summary>
        public MorseSymbol? Tick(double time)
        {
            if (_state != State.Held || time < DashAt)
            {
                return null;
            }

            _state = State.DashSent;
            return MorseSymbol.Dash;
        }

        /// <summary>
        /// 誤入力の直後など、この時刻より前に押し始めた入力を無視する。離すのが後になっても、その1打は出ない。
        /// </summary>
        public void IgnorePressesUntil(double time)
        {
            _ignoreUntil = time;
        }

        /// <summary>画面の切り替えなどで離したことが分からなくなったとき、何も打たずに離した状態へ戻す。</summary>
        public void Cancel()
        {
            _state = State.Up;
        }
    }
}
