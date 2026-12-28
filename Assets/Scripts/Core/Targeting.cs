using System;
using System.Collections.Generic;

namespace Morshoot.Core
{
    /// <summary>標的になりうるものと、自機からの距離</summary>
    public readonly struct TargetCandidate
    {
        public TargetCandidate(CodedTarget target, double distance)
        {
            Target = target;
            Distance = distance;
        }

        public CodedTarget Target { get; }

        public double Distance { get; }
    }

    /// <summary>
    /// 射程内で一番近い標的を選び、打ち始めたら固定する。仕様: docs/core/02-morse-combat.md「標的」
    /// </summary>
    public sealed class Targeting
    {
        private readonly double _range;
        private readonly List<TargetCandidate> _inRange = new();
        private CodedTarget _locked;

        public Targeting(double range)
        {
            if (!(range > 0))
            {
                throw new ArgumentOutOfRangeException(nameof(range), range, "射程は正の値にする");
            }

            _range = range;
        }

        public bool IsLocked => _locked != null;

        /// <summary>いま狙っている標的。射程内になければ null</summary>
        public CodedTarget Current => _locked ?? Nearest();

        /// <summary>
        /// 位置が動くたびに、画面にあるすべての標的を渡す。固定中の標的が射程から出るか、
        /// 一覧からなくなると、打ちかけの入力を戻して固定を解く。
        /// </summary>
        public void UpdateCandidates(IEnumerable<TargetCandidate> candidates)
        {
            _inRange.Clear();
            var lockedInRange = false;
            foreach (var candidate in candidates)
            {
                if (candidate.Distance <= _range)
                {
                    _inRange.Add(candidate);
                    lockedInRange |= candidate.Target == _locked;
                }
            }

            if (_locked != null && !lockedInRange)
            {
                _locked.ResetProgress();
                _locked = null;
            }
        }

        /// <summary>狙っている標的を打つ。標的がなければ null を返す。</summary>
        public (CodedTarget Target, StrikeResult Result)? Strike(MorseSymbol symbol)
        {
            var target = Current;
            if (target == null)
            {
                return null;
            }

            var result = target.Strike(symbol);
            _locked = result == StrikeResult.Hit ? target : null;
            return (target, result);
        }

        private CodedTarget Nearest()
        {
            CodedTarget nearest = null;
            var distance = double.PositiveInfinity;
            foreach (var candidate in _inRange)
            {
                // 撃破が確定した標的は、着弾前でも狙わない
                if (!candidate.Target.IsDefeated && candidate.Distance < distance)
                {
                    nearest = candidate.Target;
                    distance = candidate.Distance;
                }
            }

            return nearest;
        }
    }
}
