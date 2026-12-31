using System.Collections.Generic;
using Morshoot.Core;
using UnityEngine;

namespace Morshoot.Game
{
    /// <summary>自機の当たり判定と体力。電鍵を載せた戦闘機の姿で、つまみの丸が当たり判定の大きさを表す。無敵の間は、丸を残して点滅する。</summary>
    [RequireComponent(typeof(LineRenderer))]
    public sealed class PlayerBody : MonoBehaviour
    {
        private const float BlinkInterval = 0.1f;

        // 機体と丸で同じ太さにする。細いと、ほかの文字や弾より細かく見える
        private const float LineWidth = 0.05f;

        [SerializeField] private GameTuning _tuning;
        [SerializeField] private EnemySpawner _spawner;
        [SerializeField] private EnemyShots _shots;

        private readonly List<LineRenderer> _ship = new();
        private LineRenderer _circle;

        public Life Life { get; private set; }

        private void Awake()
        {
            foreach (var points in LineShapes.Ship())
            {
                AddShipLine(points);
            }

            _circle = AddLine("Hit Circle");
            _circle.loop = true;
            _circle.startWidth = _circle.endWidth = LineWidth;
            _circle.SetShape(LineShapes.Circle());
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

            var isShown = !Life.IsInvincible(Time.time) || Mathf.Repeat(Time.time, 2 * BlinkInterval) < BlinkInterval;
            foreach (var line in _ship)
            {
                line.enabled = isShown;
            }
        }

        private void AddShipLine(Vector3[] points)
        {
            // 最初の1本は、プレハブに置いてある線を使う
            var line = _ship.Count == 0 ? GetComponent<LineRenderer>() : AddLine("Ship Line");
            line.startWidth = line.endWidth = LineWidth;
            line.SetShape(points);
            _ship.Add(line);
        }

        private LineRenderer AddLine(string label)
        {
            var line = new GameObject(label).AddComponent<LineRenderer>();
            line.transform.SetParent(transform, false);
            line.sharedMaterial = GetComponent<LineRenderer>().sharedMaterial;
            line.useWorldSpace = false;
            return line;
        }

        /// <summary>線の外側の端を、当たり判定の端に合わせる。</summary>
        private void FitCircle()
        {
            _circle.transform.localScale = Vector3.one * Mathf.Max(0, (2 * _tuning.HitRadius) - LineWidth);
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
