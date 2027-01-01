using Morshoot.Core;
using UnityEngine;

namespace Morshoot.Game
{
    /// <summary>自機の当たり判定と体力。電鍵を載せた戦闘機の姿で、つまみの丸が当たり判定の大きさを表す。無敵の間は、丸を残して点滅する。</summary>
    [RequireComponent(typeof(LineRenderer))]
    public sealed class PlayerBody : MonoBehaviour
    {
        private const float BlinkInterval = 0.1f;

        [SerializeField] private GameTuning _tuning;
        [SerializeField] private EnemySpawner _spawner;
        [SerializeField] private EnemyShots _shots;

        private ShipView _ship;

        public Life Life { get; private set; }

        private void Awake()
        {
            _ship = new ShipView(GetComponent<LineRenderer>());
            Life = new Life(_tuning.MaxLife, _tuning.InvincibleTime);
        }

        private void OnEnable()
        {
            _spawner.BossChanged += OnBossChanged;
        }

        private void OnDisable()
        {
            _spawner.BossChanged -= OnBossChanged;
        }

        private void OnBossChanged()
        {
            Life.Heal();
        }

        // 自機と敵が動き、撃破が決まった後に判定する
        private void LateUpdate()
        {
            // 再生中に数値を調整できるよう、毎フレーム読み直す
            Life.InvincibleTime = _tuning.InvincibleTime;
            _ship.FitCircle(_tuning.HitRadius);

            // 最後の弾が着いて勝ちが決まった後と、練習では、被弾しない
            if (!_spawner.IsWon && !StageChoice.IsTutorial)
            {
                TakeHits();
            }

            var isShown = !Life.IsInvincible(Time.time) || Mathf.Repeat(Time.time, 2 * BlinkInterval) < BlinkInterval;
            _ship.ShowShip(isShown);
        }

        /// <summary>体力が減ったら true。無敵の間は減らない。</summary>
        private bool TakeHit()
        {
            if (!Life.TakeHit(Time.time))
            {
                return false;
            }

            SoundPlayer.Play(Sound.PlayerDamaged);
            return true;
        }

        private void TakeHits()
        {
            foreach (var enemy in _spawner.Enemies)
            {
                if (enemy.Touches(transform.position, _tuning.HitRadius))
                {
                    TakeHit();
                    break;
                }
            }

            foreach (var shot in _shots.Shots)
            {
                if (shot.Touches(transform.position, _tuning.HitRadius) && TakeHit())
                {
                    Destroy(shot.gameObject);
                    break;
                }
            }
        }
    }
}
