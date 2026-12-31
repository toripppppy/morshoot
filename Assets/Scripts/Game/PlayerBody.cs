using Morshoot.Core;
using UnityEngine;

namespace Morshoot.Game
{
    /// <summary>自機の当たり判定と体力。当たり判定の大きさを、中心の丸で見せる。無敵の間は、丸を残して点滅する。</summary>
    [RequireComponent(typeof(LineRenderer))]
    public sealed class PlayerBody : MonoBehaviour
    {
        private const float BlinkInterval = 0.1f;
        private const float CircleWidth = 0.045f;

        [SerializeField] private GameTuning _tuning;
        [SerializeField] private EnemySpawner _spawner;
        [SerializeField] private EnemyShots _shots;

        private LineRenderer _shape;
        private LineRenderer _circle;

        public Life Life { get; private set; }

        private void Awake()
        {
            _shape = GetComponent<LineRenderer>();
            _circle = AddCircle();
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
            FitCircle();

            // 勝ちが決まった後と練習では、被弾しない
            if (!_spawner.IsWon && !StageChoice.IsTutorial)
            {
                TakeHits();
            }

            _shape.enabled = !Life.IsInvincible(Time.time) || Mathf.Repeat(Time.time, 2 * BlinkInterval) < BlinkInterval;
        }

        private LineRenderer AddCircle()
        {
            var circle = new GameObject("Hit Circle").AddComponent<LineRenderer>();
            circle.transform.SetParent(transform, false);
            circle.sharedMaterial = _shape.sharedMaterial;
            circle.useWorldSpace = false;
            circle.loop = true;
            circle.startWidth = circle.endWidth = CircleWidth;
            circle.SetShape(LineShapes.Circle());
            return circle;
        }

        /// <summary>線の外側の端を、当たり判定の端に合わせる。</summary>
        private void FitCircle()
        {
            _circle.transform.localScale = Vector3.one * Mathf.Max(0, (2 * _tuning.HitRadius) - CircleWidth);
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
