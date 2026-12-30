using System.Collections.Generic;
using UnityEngine;

namespace Morshoot.Game
{
    /// <summary>壁の撃破の演出。窓に近いところから順に、レンガのように割れて崩れ落ちる。見せるだけで、当たり判定には関わらない。</summary>
    public sealed class CrumbleEffect : MonoBehaviour
    {
        /// <summary>縦に割る数</summary>
        private const int Rows = 3;

        private const float BrickWidth = Wall.HalfWindow;

        /// <summary>割れ目が見えるよう、ブロックの間に空ける幅</summary>
        private const float Crack = 0.05f;

        private const float Gravity = 13;

        /// <summary>一番遠いブロックが崩れ始めるまでに使う、演出全体に対する割合</summary>
        private const float Spread = 0.3f;

        /// <summary>敵や弾を隠さないよう、奥に描く。</summary>
        private const int SortingOrder = -2;

        private readonly List<Brick> _bricks = new();
        private float _duration;
        private float _age;

        /// <summary>生成の直後に、1回だけ呼ぶ。area は、窓の中心を原点とした壁の範囲</summary>
        public void Play(Rect area, LineRenderer blockPrefab, float duration)
        {
            _duration = duration;
            var height = area.height / Rows;
            var farthest = Mathf.Max(-area.xMin, area.xMax);
            for (var row = 0; row < Rows; row++)
            {
                // 1段おきに半分ずらし、レンガの積み方にする
                for (var x = area.xMin - (row % 2 * BrickWidth / 2); x < area.xMax - Crack; x += BrickWidth)
                {
                    var y = area.yMin + (row * height);
                    var brick = Rect.MinMaxRect(Mathf.Max(x, area.xMin), y, Mathf.Min(x + BrickWidth, area.xMax) - Crack, y + height - Crack);

                    // 真ん中の段の窓には、ブロックがない
                    if (row == 1 && Mathf.Abs(brick.center.x) < Wall.HalfWindow)
                    {
                        continue;
                    }

                    var line = Wall.AddBlock(blockPrefab, transform, brick);
                    line.sortingOrder = SortingOrder;
                    var push = new Vector2((brick.center.x < 0 ? -1 : 1) * Scatter(0, 1.2f), Scatter(0.3f, 2.2f));
                    _bricks.Add(new Brick(line, push, Scatter(-220, 220), Mathf.Abs(brick.center.x) / farthest * Spread * duration));
                }
            }
        }

        private void Update()
        {
            _age += Time.deltaTime;
            if (_age >= _duration)
            {
                Destroy(gameObject);
                return;
            }

            foreach (var brick in _bricks)
            {
                var age = Mathf.Max(0, _age - brick.Delay);
                var progress = age / (_duration - brick.Delay);
                var offset = (brick.Push * age) + (Vector2.down * (Gravity * age * age / 2));
                brick.Line.transform.SetLocalPositionAndRotation(brick.From + (Vector3)offset, Quaternion.Euler(0, 0, brick.Spin * age));

                // 下の敵の文字が読めるよう、落ちながら透ける
                var color = Color.white;
                color.a = 1 - (progress * progress);
                brick.Line.SetColor(color);
            }
        }

        /// <summary>ブロックごとにばらつく値。毎回同じ並びになる。</summary>
        private float Scatter(float min, float max)
        {
            var seed = (_bricks.Count * 7.13f) + min + (max * 3.7f);
            return Mathf.Lerp(min, max, Mathf.Repeat(Mathf.Sin(seed * 12.9898f) * 4375.85f, 1));
        }

        private readonly struct Brick
        {
            public Brick(LineRenderer line, Vector2 push, float spin, float delay)
            {
                Line = line;
                From = line.transform.localPosition;
                Push = push;
                Spin = spin;
                Delay = delay;
            }

            public LineRenderer Line { get; }

            public Vector3 From { get; }

            public Vector2 Push { get; }

            public float Spin { get; }

            /// <summary>崩れ始めるまでの秒数</summary>
            public float Delay { get; }
        }
    }
}
