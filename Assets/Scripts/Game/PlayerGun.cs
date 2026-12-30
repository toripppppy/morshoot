using System;
using System.Collections.Generic;
using Morshoot.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Morshoot.Game
{
    /// <summary>符号のボタンを MorseGun につなぎ、打った弾を出す。</summary>
    [RequireComponent(typeof(KeyInput))]
    public sealed class PlayerGun : MonoBehaviour
    {
        [SerializeField] private GameTuning _tuning;
        [SerializeField] private EnemySpawner _spawner;
        [SerializeField] private Bullet _bulletPrefab;

        private readonly List<(bool Pressed, double Time)> _inputs = new();
        private readonly List<TargetCandidate> _candidates = new();
        private KeyInput _key;
        private MorseGun _gun;
        private double _inputTime;
        private Bullet _heldBullet;

        /// <summary>1打を撃つたびに、撃った順に知らせる。</summary>
        public event Action<Shot> Fired;

        /// <summary>自動で狙っている敵。いないか、自力で狙う設定なら null</summary>
        public Enemy TargetEnemy { get; private set; }

        public bool IsLocked => _gun.IsLocked;

        /// <summary>この標的の符号を打っている途中なら true</summary>
        public bool IsKeying(CodedTarget target)
        {
            return _tuning.AutoAim ? _gun.IsLocked : target is { Progress: > 0 } && FindEnemy(target) is { } enemy && enemy.IsTargetable;
        }

        /// <summary>いま効いている、短点と長点の境界(秒)</summary>
        public double DashThreshold => _gun.DashThreshold;

        private void Awake()
        {
            _key = GetComponent<KeyInput>();

            // 見えている敵はすべて狙えるため、距離では絞らない
            _gun = new MorseGun(_tuning.DashThreshold, _tuning.ErrorLockout, double.PositiveInfinity);
        }

        private void OnEnable()
        {
            InputSystem.onBeforeUpdate += RecordInputTime;
            _key.Pressed += OnPressed;
            _key.Released += OnReleased;
            _key.Cancelled += CancelPress;
        }

        private void OnDisable()
        {
            _key.Pressed -= OnPressed;
            _key.Released -= OnReleased;
            _key.Cancelled -= CancelPress;
            InputSystem.onBeforeUpdate -= RecordInputTime;
            TargetEnemy = null;
            CancelPress();
        }

        private void Update()
        {
            // 再生中に数値を調整できるよう、毎フレーム読み直す
            _gun.DashThreshold = _tuning.DashThreshold;
            _gun.ErrorLockout = _tuning.ErrorLockout;
            _gun.CanLock = _tuning.AutoAim;

            foreach (var (pressed, time) in _inputs)
            {
                // 1打ごとに選び直す。1フレームに何打も届いても、ボスの次の文字を続けて打てるようにするため。
                UpdateCandidates();
                if (pressed)
                {
                    _gun.Press(time);
                }
                else
                {
                    LetGoBullet();
                    Fire(_gun.Release(time));
                }
            }

            _inputs.Clear();

            UpdateCandidates();

            // いまの時刻ではなく、入力を取り込んだ時刻を渡す。
            // 取り込んだ後に離されたボタンを、先に長点と判定しないため。
            var held = Fire(_gun.Tick(_inputTime));
            if (held != null)
            {
                // まだ押しているため、離すまで伸ばす
                _heldBullet = held;
                held.Hold(transform);
            }

            TargetEnemy = _tuning.AutoAim ? FindEnemy(_gun.CurrentTarget) : null;
        }

        private void RecordInputTime()
        {
            _inputTime = InputState.currentTime;
        }

        private void OnPressed(double time)
        {
            _inputs.Add((true, time));
        }

        private void OnReleased(double time)
        {
            _inputs.Add((false, time));
        }

        private void CancelPress()
        {
            _inputs.Clear();
            _gun.CancelPress();
            LetGoBullet();
        }

        private void LetGoBullet()
        {
            if (_heldBullet != null)
            {
                _heldBullet.LetGo();
            }

            _heldBullet = null;
        }

        private void UpdateCandidates()
        {
            _candidates.Clear();
            foreach (var enemy in _spawner.Enemies)
            {
                if (!enemy.IsTargetable || !(_tuning.AutoAim || IsAbove(enemy)))
                {
                    continue;
                }

                var distance = Vector2.Distance(transform.position, enemy.transform.position);
                _candidates.Add(new TargetCandidate(enemy.Target, distance));
            }

            _gun.UpdateCandidates(_candidates);
        }

        /// <summary>まっすぐ上に撃った弾が当たる位置にいれば true</summary>
        private bool IsAbove(Enemy enemy)
        {
            var offset = enemy.transform.position - transform.position;
            return offset.y > 0 && Mathf.Abs(offset.x) <= _tuning.AimReach;
        }

        /// <summary>出した弾を返す。何も撃っていなければ null</summary>
        private Bullet Fire(Shot? shot)
        {
            if (shot is not { } fired)
            {
                return null;
            }

            var bullet = Instantiate(_bulletPrefab, transform.position, Quaternion.identity);
            bullet.Launch(fired.Symbol, FindEnemy(fired.Target), fired.Result, !_tuning.AutoAim);
            Fired?.Invoke(fired);
            return bullet;
        }

        private Enemy FindEnemy(CodedTarget target)
        {
            if (target != null)
            {
                foreach (var enemy in _spawner.Enemies)
                {
                    if (enemy.Target == target)
                    {
                        return enemy;
                    }
                }
            }

            return null;
        }
    }
}
