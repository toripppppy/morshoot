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

        // Symbol は、「・」か「−」に決まっているボタンの符号。長短で打ち分けるボタンなら null
        private readonly List<(bool Pressed, double Time, MorseSymbol? Symbol)> _inputs = new();
        private readonly List<TargetCandidate> _candidates = new();
        private KeyInput _key;
        private MorseGun _gun;
        private double _inputTime;
        private Bullet _heldBullet;

        // 最後に伸ばした長点。離した後も、次の弾と重ならないよう覚えておく
        private Bullet _lastDash;

        /// <summary>1打を撃つたびに、撃った順に知らせる。</summary>
        public event Action<Shot> Fired;

        /// <summary>この標的の符号を打っている途中なら true</summary>
        public bool IsKeying(CodedTarget target)
        {
            return target is { Progress: > 0 } && FindEnemy(target) is { } enemy && enemy.IsTargetable;
        }

        /// <summary>押し続けている長点の弾が、自機につながって伸びている間は true</summary>
        public bool IsStretching => _heldBullet != null && _heldBullet.IsHeld;

        /// <summary>いま効いている、短点と長点の境界(秒)</summary>
        public double DashThreshold => _gun.DashThreshold;

        private void Awake()
        {
            _key = GetComponent<KeyInput>();

            // 真上に見えている敵はすべて狙えるため、距離では絞らない
            _gun = new MorseGun(_tuning.DashThreshold, _tuning.ErrorLockout, double.PositiveInfinity);
        }

        private void OnEnable()
        {
            InputSystem.onBeforeUpdate += RecordInputTime;
            _key.Pressed += OnPressed;
            _key.Released += OnReleased;
            _key.Struck += OnStruck;
            _key.Lifted += OnLifted;
            _key.Cancelled += CancelPress;
        }

        private void OnDisable()
        {
            _key.Pressed -= OnPressed;
            _key.Released -= OnReleased;
            _key.Struck -= OnStruck;
            _key.Lifted -= OnLifted;
            _key.Cancelled -= CancelPress;
            InputSystem.onBeforeUpdate -= RecordInputTime;
            CancelPress();
        }

        private void Update()
        {
            // 再生中に数値を調整できるよう、毎フレーム読み直す
            _gun.DashThreshold = _tuning.DashThreshold;
            _gun.ErrorLockout = _tuning.ErrorLockout;

            foreach (var (pressed, time, symbol) in _inputs)
            {
                // 1打ごとに選び直す。1フレームに何打も届いても、ボスの次の文字を続けて打てるようにするため。
                UpdateCandidates();
                if (symbol is { } fixedSymbol)
                {
                    StrikeOrLift(fixedSymbol, pressed, time);
                }
                else if (pressed)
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
                Hold(held);
            }
        }

        private void StrikeOrLift(MorseSymbol symbol, bool pressed, double time)
        {
            // 長点を伸ばしたまま次を打ったら、間を空けて切り離す
            if (pressed && _lastDash != null)
            {
                _lastDash.CutTail(transform.position.y + LineShapes.Symbol(symbol)[1].x + _tuning.BulletGap);
                _heldBullet = null;
            }
            else if (symbol == MorseSymbol.Dash)
            {
                LetGoBullet();
            }

            if (pressed && Fire(_gun.Strike(symbol, time)) is { } bullet && symbol == MorseSymbol.Dash)
            {
                Hold(bullet);
            }
        }

        private void Hold(Bullet bullet)
        {
            _heldBullet = _lastDash = bullet;
            bullet.Hold(transform);
        }

        private void RecordInputTime()
        {
            _inputTime = InputState.currentTime;
        }

        private void OnPressed(double time)
        {
            _inputs.Add((true, time, null));
        }

        private void OnReleased(double time)
        {
            _inputs.Add((false, time, null));
        }

        private void OnStruck(MorseSymbol symbol, double time)
        {
            _inputs.Add((true, time, symbol));
        }

        private void OnLifted(MorseSymbol symbol, double time)
        {
            _inputs.Add((false, time, symbol));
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
                if (!enemy.IsTargetable || !IsAbove(enemy) || BlockerBelow(enemy.transform.position.y) != null)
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
            return offset.y > 0 && Mathf.Abs(offset.x) <= (enemy.Wall == null ? _tuning.AimReach : Wall.HalfWindow);
        }

        /// <summary>まっすぐ上に撃った弾を、この高さより手前で止める壁。窓の下にいるか、壁がなければ null</summary>
        private Enemy BlockerBelow(float y)
        {
            Enemy nearest = null;
            foreach (var enemy in _spawner.Enemies)
            {
                if (enemy.Wall != null && enemy.IsTargetable && !enemy.Target.IsDefeated && !IsAbove(enemy)
                    && enemy.Wall.Covers(transform.position.x) && enemy.transform.position.y > transform.position.y
                    && enemy.transform.position.y < y && (nearest == null || enemy.transform.position.y < nearest.transform.position.y))
                {
                    nearest = enemy;
                }
            }

            return nearest;
        }

        /// <summary>出した弾を返す。何も撃っていなければ null</summary>
        private Bullet Fire(Shot? shot)
        {
            if (shot is not { } fired)
            {
                return null;
            }

            var bullet = Instantiate(_bulletPrefab, transform.position, Quaternion.identity);
            bullet.Launch(fired.Symbol, FindEnemy(fired.Target), fired.Result);
            if (fired.Target == null)
            {
                bullet.StopAt(BlockerBelow(float.PositiveInfinity));
            }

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
