using Morshoot.Core;
using UnityEngine;

namespace Morshoot.Game
{
    /// <summary>撃った結果から、得点とコンボ、打鍵の正確さを数える。</summary>
    public sealed class ScoreKeeper : MonoBehaviour
    {
        [SerializeField] private GameTuning _tuning;
        [SerializeField] private PlayerGun _gun;

        public Score Score { get; } = new();

        public KeyingRecord Keying { get; } = new();

        /// <summary>次に倒したときの倍率</summary>
        public int Multiplier => Score.Multiplier(_tuning.ScoreRules);

        private void OnEnable()
        {
            _gun.Fired += OnFired;
        }

        private void OnDisable()
        {
            _gun.Fired -= OnFired;
        }

        private void OnFired(Shot shot)
        {
            Score.Record(shot, _tuning.ScoreRules);
            Keying.Record(shot);
        }
    }
}
