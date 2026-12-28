using Morshoot.Core;
using UnityEngine;

namespace Morshoot.Game
{
    /// <summary>・や−の形の弾。結果は発射時に決まっており、ここでは見せるだけ。</summary>
    [RequireComponent(typeof(LineRenderer))]
    public sealed class Bullet : MonoBehaviour
    {
        [SerializeField] private GameTuning _tuning;
        [SerializeField] private Color _rejectedColor = Color.red;
        [SerializeField] private float _bounceTime = 0.4f;

        private Enemy _enemy;
        private StrikeResult? _result;
        private Vector3 _destination;
        private Vector3 _direction = Vector3.up;
        private float _bounceLeft;

        /// <summary>弾かれて跳ね返っている間は true</summary>
        public bool IsBouncing => _bounceLeft > 0;

        public MorseSymbol Symbol { get; private set; }

        /// <summary>生成の直後に、1回だけ呼ぶ。標的がなければ enemy は null にする。</summary>
        public void Launch(MorseSymbol symbol, Enemy enemy, StrikeResult? result)
        {
            Symbol = symbol;
            _enemy = enemy;
            _result = result;
            if (enemy != null)
            {
                // 最初に動く前に敵がいなくなっても、行き先が分かるようにする
                _destination = enemy.transform.position;
            }

            GetComponent<LineRenderer>().SetSymbol(symbol);
            PointAlong(_direction);
        }

        private void Update()
        {
            var step = _tuning.BulletSpeed * Time.deltaTime;
            if (IsBouncing)
            {
                Bounce(step);
            }
            else if (_result == null)
            {
                FlyAway(step);
            }
            else
            {
                Chase(step);
            }
        }

        private void FlyAway(float step)
        {
            transform.position += Vector3.up * step;
            if (transform.position.y > _tuning.Field.yMax)
            {
                Destroy(gameObject);
            }
        }

        private void Chase(float step)
        {
            // 飛んでいる間に敵がいなくなったら、最後にいた位置まで飛ぶ
            if (_enemy != null)
            {
                _destination = _enemy.transform.position;
            }

            var toTarget = _destination - transform.position;
            if (toTarget.magnitude > step)
            {
                _direction = toTarget.normalized;
                transform.position += _direction * step;
                PointAlong(_direction);
                return;
            }

            transform.position = _destination;
            Arrive();
        }

        /// <summary>長点の棒を、進む向きに立てる。</summary>
        private void PointAlong(Vector3 direction)
        {
            transform.rotation = Quaternion.FromToRotation(Vector3.right, direction);
        }

        private void Arrive()
        {
            if (_result == StrikeResult.Rejected)
            {
                // 飛んできた向きから少しそれて跳ね返る
                _direction = Quaternion.Euler(0, 0, 150) * _direction;
                _bounceLeft = _bounceTime;
                GetComponent<LineRenderer>().SetColor(_rejectedColor);
                return;
            }

            if (_result == StrikeResult.Defeated && _enemy != null)
            {
                _enemy.Shatter();
            }

            Destroy(gameObject);
        }

        private void Bounce(float step)
        {
            transform.position += _direction * (step * 0.4f);
            transform.Rotate(0, 0, 900 * Time.deltaTime);
            _bounceLeft -= Time.deltaTime;
            if (!IsBouncing)
            {
                Destroy(gameObject);
            }
        }
    }
}
