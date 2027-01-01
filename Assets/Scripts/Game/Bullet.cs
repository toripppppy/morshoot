using System.Collections.Generic;
using Morshoot.Core;
using UnityEngine;

namespace Morshoot.Game
{
    /// <summary>
    /// ・や−の形の弾。まっすぐ上へ飛ぶ。結果は発射時に決まっており、ここでは見せるだけ。
    /// 押し続けている長点は、後ろの端を自機に残したまま飛び、離すまで伸びる。
    /// </summary>
    [RequireComponent(typeof(LineRenderer))]
    public sealed class Bullet : MonoBehaviour
    {
        /// <summary>後ろを縮めても、棒に見えるように残す長さ</summary>
        private const float ShortestDash = 0.3f;

        [SerializeField] private GameTuning _tuning;
        [SerializeField] private Color _rejectedColor = Color.red;
        [SerializeField] private float _bounceTime = 0.4f;

        private Enemy _enemy;

        // 途中で弾を止める壁。なければ null
        private Enemy _blocker;
        private StrikeResult? _result;
        private Vector3 _destination;
        private Vector3 _direction = Vector3.up;
        private float _bounceLeft;
        private LineRenderer _line;
        private Transform _muzzle;
        private bool _arrived;

        // 押している間に自機から出た各部分の位置。先に出たものから並び、どれも真上へ進む
        private readonly List<Vector3> _trail = new();

        /// <summary>弾かれて跳ね返っている間は true</summary>
        public bool IsBouncing => _bounceLeft > 0;

        /// <summary>後ろの端が自機につながっている間は true</summary>
        public bool IsHeld => _muzzle != null;

        public MorseSymbol Symbol { get; private set; }

        /// <summary>伸びる前の棒の、中心から端までの長さ</summary>
        private float HalfLength => LineShapes.Symbol(Symbol)[1].x;

        /// <summary>生成の直後に、1回だけ呼ぶ。標的がなければ enemy は null にする。</summary>
        public void Launch(MorseSymbol symbol, Enemy enemy, StrikeResult? result)
        {
            Symbol = symbol;
            _enemy = enemy;
            _result = result;
            if (enemy != null)
            {
                // 最初に動く前に敵がいなくなっても、行き先が分かるようにする
                FollowEnemy();
            }

            _line = GetComponent<LineRenderer>();
            _line.SetSymbol(symbol);
            PointAlong(_direction);
        }

        /// <summary>標的のない弾を、この壁のブロックで跳ね返す。null なら上まで抜ける。</summary>
        public void StopAt(Enemy blocker)
        {
            _blocker = blocker;
        }

        /// <summary>LetGo を呼ぶまで、後ろの端を muzzle につなぎ、弾を伸ばす。</summary>
        public void Hold(Transform muzzle)
        {
            _muzzle = muzzle;
            Emit(muzzle.position);
        }

        /// <summary>自機から切り離す。伸びた長さのまま飛び続ける。</summary>
        public void LetGo()
        {
            _muzzle = null;
            if (!_arrived && _trail.Count > 0 && _trail[^1].y > transform.position.y - HalfLength)
            {
                // もとの棒より短いうちに離したら、もとの棒にする
                DropTrail();
            }
        }

        /// <summary>次の弾と重ならないよう、bottom より下の部分を切り、自機から切り離す。</summary>
        public void CutTail(float bottom)
        {
            _muzzle = null;
            if (IsBouncing)
            {
                return;
            }

            bottom = Mathf.Min(bottom, transform.position.y + HalfLength - ShortestDash);
            if (_trail.Count == 0)
            {
                if (transform.position.y - HalfLength >= bottom)
                {
                    return;
                }

                _trail.Add(new Vector3(transform.position.x, bottom));
            }

            while (_trail.Count >= 2 && _trail[^2].y <= bottom)
            {
                _trail.RemoveAt(_trail.Count - 1);
            }

            if (_trail[^1].y < bottom)
            {
                var x = _trail.Count < 2 ? _trail[^1].x : Mathf.Lerp(_trail[^1].x, _trail[^2].x, Mathf.InverseLerp(_trail[^1].y, _trail[^2].y, bottom));
                _trail[^1] = new Vector3(x, bottom);
            }
        }

        private void Update()
        {
            var step = _tuning.BulletSpeed * Time.deltaTime;
            for (var i = 0; i < _trail.Count; i++)
            {
                _trail[i] += Vector3.up * step;
            }

            if (IsBouncing)
            {
                Bounce(step);
            }
            else if (_arrived)
            {
                Sink();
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

        private void LateUpdate()
        {
            // 自機が動き終えてから、後ろの端を合わせる
            if (_muzzle != null)
            {
                Emit(_muzzle.position);
            }

            if (_trail.Count > 0)
            {
                DrawTrail();
            }
        }

        private void Emit(Vector3 from)
        {
            if (_trail.Count > 0 && _trail[^1].y <= from.y)
            {
                // 撃ったフレームでは、前の点がまだ進んでいない。同じ高さに点を足すと、弾に段ができる
                return;
            }

            // 左右に動いていない間は、点を増やさずに後ろの端だけを動かす
            if (_trail.Count >= 2 && _trail[^1].x == from.x && _trail[^2].x == from.x)
            {
                _trail[^1] = from;
            }
            else
            {
                _trail.Add(from);
            }
        }

        /// <summary>自機の動きに沿って曲がった弾を、後ろの端から先へ向かって描く。</summary>
        private void DrawTrail()
        {
            // 先端が着いた後は、それより上へ進んだ部分を描かない
            var top = transform.position.y + HalfLength;
            if (_trail[^1].y >= top)
            {
                _line.enabled = false;
                return;
            }

            _line.enabled = true;
            var points = new List<Vector3>();
            var next = _trail.Count - 1;
            for (; next >= 0 && _trail[next].y < top; next--)
            {
                points.Add(_trail[next]);
            }

            var x = next < 0
                ? _trail[0].x
                : Mathf.Lerp(points[^1].x, _trail[next].x, Mathf.InverseLerp(points[^1].y, _trail[next].y, top));
            points.Add(new Vector3(x, top));
            _trail.RemoveRange(0, Mathf.Max(0, next));

            for (var i = 0; i < points.Count; i++)
            {
                points[i] = transform.InverseTransformPoint(points[i]);
            }

            _line.SetShape(points.ToArray());
        }

        private void FlyAway(float step)
        {
            transform.position += Vector3.up * step;

            // 着く前に壊れた壁は、通り抜ける
            if (_blocker != null && !_blocker.Target.IsDefeated
                && transform.position.y + HalfLength >= _blocker.transform.position.y - Wall.HalfHeight)
            {
                // 誤りではないため、赤くしない
                BounceBack();
                return;
            }

            if (transform.position.y > _tuning.Field.yMax)
            {
                transform.position = new Vector3(transform.position.x, _tuning.Field.yMax);
                _destination = transform.position;
                Arrive();
            }
        }

        private void Chase(float step)
        {
            FollowEnemy();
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

        /// <summary>先端が着いた後、残りの長さを着いた場所へ吸い込ませる。自機とつながっている間は待つ。</summary>
        private void Sink()
        {
            FollowEnemy();
            transform.position = _destination;
            if (_muzzle != null)
            {
                return;
            }

            // 残りの部分が、先端の高さまで進みきったら消える
            if (_trail.Count == 0 || _trail[^1].y >= transform.position.y + HalfLength)
            {
                Destroy(gameObject);
            }
        }

        private void FollowEnemy()
        {
            // 敵がいなくなったら、最後にいた位置を行き先にする
            if (_enemy != null)
            {
                // 敵が左右に動いても、弾は曲げない
                _destination = new Vector3(transform.position.x, _enemy.transform.position.y);
            }
        }

        /// <summary>伸びた分を捨て、もとの棒に戻す。</summary>
        private void DropTrail()
        {
            _trail.Clear();
            _line.SetShape(LineShapes.Symbol(Symbol));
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
                BounceBack();
                _line.SetColor(_rejectedColor);
                return;
            }

            // 標的のない弾は、上へ抜けるだけなので鳴らさない
            if (_result != null)
            {
                SoundPlayer.Play(Sound.AttackCorrect);
            }

            if (_result == StrikeResult.Defeated && _enemy != null)
            {
                _enemy.Shatter();
            }

            _arrived = true;
            if (_muzzle == null && _trail.Count == 0)
            {
                Destroy(gameObject);
            }
        }

        /// <summary>伸びた分は切れ、もとの長さで、飛んできた向きから少しそれて跳ね返る。</summary>
        private void BounceBack()
        {
            SoundPlayer.Play(Sound.AttackMiss);
            LetGo();
            DropTrail();
            _direction = Quaternion.Euler(0, 0, 150) * _direction;
            _bounceLeft = _bounceTime;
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
