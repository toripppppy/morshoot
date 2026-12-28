using System;
using System.Collections.Generic;
using Morshoot.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Morshoot.Game
{
    /// <summary>符号のボタンを MorseGun につなぎ、打った弾を出す。</summary>
    public sealed class PlayerGun : MonoBehaviour
    {
        [SerializeField] private GameTuning _tuning;
        [SerializeField] private InputActionReference _key;
        [SerializeField] private EnemySpawner _spawner;
        [SerializeField] private Bullet _bulletPrefab;

        private readonly List<(bool Pressed, double Time)> _inputs = new();
        private readonly List<TargetCandidate> _candidates = new();
        private MorseGun _gun;
        private double _inputTime;

        /// <summary>1打を撃つたびに、撃った順に知らせる。</summary>
        public event Action<Shot> Fired;

        /// <summary>いま狙っている敵。いなければ null</summary>
        public Enemy TargetEnemy { get; private set; }

        public bool IsLocked => _gun.IsLocked;

        private void Awake()
        {
            // 見えている敵はすべて狙えるため、距離では絞らない
            _gun = new MorseGun(_tuning.DashThreshold, _tuning.ErrorLockout, double.PositiveInfinity);
        }

        private void OnEnable()
        {
            InputSystem.onBeforeUpdate += RecordInputTime;
            _key.action.performed += OnPressed;
            _key.action.canceled += OnReleased;
            _key.action.Enable();
        }

        private void OnDisable()
        {
            _key.action.Disable();
            _key.action.performed -= OnPressed;
            _key.action.canceled -= OnReleased;
            InputSystem.onBeforeUpdate -= RecordInputTime;
            CancelPress();
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused)
            {
                CancelPress();
            }
        }

        private void Update()
        {
            // 再生中に数値を調整できるよう、毎フレーム読み直す
            _gun.DashThreshold = _tuning.DashThreshold;
            _gun.ErrorLockout = _tuning.ErrorLockout;

            UpdateCandidates();
            foreach (var (pressed, time) in _inputs)
            {
                if (pressed)
                {
                    _gun.Press(time);
                }
                else
                {
                    Fire(_gun.Release(time));
                }
            }

            _inputs.Clear();

            // いまの時刻ではなく、入力を取り込んだ時刻を渡す。
            // 取り込んだ後に離されたボタンを、先に長点と判定しないため。
            Fire(_gun.Tick(_inputTime));
            TargetEnemy = FindEnemy(_gun.CurrentTarget);
        }

        private void RecordInputTime()
        {
            _inputTime = InputState.currentTime;
        }

        private void OnPressed(InputAction.CallbackContext context)
        {
            _inputs.Add((true, context.time));
        }

        private void OnReleased(InputAction.CallbackContext context)
        {
            _inputs.Add((false, context.time));
        }

        private void CancelPress()
        {
            _inputs.Clear();
            _gun.CancelPress();
        }

        private void UpdateCandidates()
        {
            _candidates.Clear();
            foreach (var enemy in _spawner.Enemies)
            {
                if (!enemy.IsInField)
                {
                    continue;
                }

                var distance = Vector2.Distance(transform.position, enemy.transform.position);
                _candidates.Add(new TargetCandidate(enemy.Target, distance));
            }

            _gun.UpdateCandidates(_candidates);
        }

        private void Fire(Shot? shot)
        {
            if (shot is not { } fired)
            {
                return;
            }

            var bullet = Instantiate(_bulletPrefab, transform.position, Quaternion.identity);
            bullet.Launch(fired.Symbol, FindEnemy(fired.Target), fired.Result);
            Fired?.Invoke(fired);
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
