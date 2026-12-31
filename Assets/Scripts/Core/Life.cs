using System;

namespace Morshoot.Core
{
    /// <summary>自機の体力。被弾した直後は、しばらく無敵になる。</summary>
    public sealed class Life
    {
        private readonly int _max;
        private double _invincibleTime;
        private double _lastHit = double.NegativeInfinity;

        public Life(int max, double invincibleTime)
        {
            if (max < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(max), max, "体力は1以上にする");
            }

            _max = max;
            Remaining = max;
            InvincibleTime = invincibleTime;
        }

        public int Remaining { get; private set; }

        public bool IsGone => Remaining == 0;

        /// <summary>被弾した後の無敵の長さ(秒)。変えると、いまの無敵にも効く。</summary>
        public double InvincibleTime
        {
            get => _invincibleTime;
            set => _invincibleTime = value >= 0
                ? value
                : throw new ArgumentOutOfRangeException(nameof(value), value, "無敵の長さは0秒以上にする");
        }

        public bool IsInvincible(double time)
        {
            return time < _lastHit + _invincibleTime;
        }

        /// <summary>体力を1つ戻す。最大を超えず、尽きた後には戻らない。</summary>
        public void Heal()
        {
            if (!IsGone && Remaining < _max)
            {
                Remaining++;
            }
        }

        /// <summary>敵か敵弾に触れたときに呼ぶ。体力が減ったら true を返す。</summary>
        public bool TakeHit(double time)
        {
            if (IsGone || IsInvincible(time))
            {
                return false;
            }

            Remaining--;
            _lastHit = time;
            return true;
        }
    }
}
