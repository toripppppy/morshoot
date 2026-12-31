using Morshoot.Core;
using UnityEngine;

namespace Morshoot.Game
{
    /// <summary>自機の当たり判定と体力。無敵の間は点滅する。</summary>
    [RequireComponent(typeof(LineRenderer))]
    public sealed class PlayerBody : MonoBehaviour
    {
        private const float BlinkInterval = 0.1f;

        [SerializeField] private GameTuning _tuning;
        [SerializeField] private EnemySpawner _spawner;
        [SerializeField] private EnemyShots _shots;

        private LineRenderer _shape;

        public Life Life { get; private set; }

        private void Awake()
        {
            _shape = GetComponent<LineRenderer>();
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

            // 勝ちが決まった後と練習では、被弾しない
            if (!_spawner.IsWon && !StageChoice.IsTutorial)
            {
                TakeHits();
            }

            _shape.enabled = !Life.IsInvincible(Time.time) || Mathf.Repeat(Time.time, 2 * BlinkInterval) < BlinkInterval;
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
