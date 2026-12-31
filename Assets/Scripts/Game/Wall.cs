using System;
using Morshoot.Core;
using UnityEngine;

namespace Morshoot.Game
{
    /// <summary>
    /// 壁の白いブロック。文字のある1枠だけが窓になっている。窓の中心が、このオブジェクトの位置になる。
    /// 仕様: docs/core/03-enemies-and-boss.md「壁」
    /// </summary>
    public sealed class Wall : MonoBehaviour
    {
        /// <summary>壁の中心から上下の端までの長さ</summary>
        public const float HalfHeight = HalfWindow + Rim;

        /// <summary>窓の中心から端までの長さ</summary>
        public const float HalfWindow = StageScript.WallSpacing / 2;

        /// <summary>窓に収める文字の大きさ</summary>
        public const float LetterScale = 0.75f;

        /// <summary>符号を並べる高さ。壁のすぐ下</summary>
        public const float CodeHeight = -HalfHeight - 0.2f;

        /// <summary>窓の上下に残る縁の太さ</summary>
        private const float Rim = 0.12f;

        private LineRenderer _blockPrefab;
        private float _openTime;
        private float _age;
        private float _left;
        private float _right;

        /// <summary>壊したときに入った得点</summary>
        public long Points { get; set; }

        /// <summary>崩れ始めたときに知らせる。</summary>
        public event Action Broken;

        /// <summary>生成の直後に、1回だけ呼ぶ。shape は「**W**___」のような形</summary>
        public void Build(string shape, LineRenderer blockPrefab)
        {
            _blockPrefab = blockPrefab;
            var window = Array.FindIndex(shape.ToCharArray(), char.IsLetter);
            var first = shape.Length - shape.TrimStart(StageScript.WallGap).Length;
            var end = shape.TrimEnd(StageScript.WallGap).Length;
            _left = ((first - window) * StageScript.WallSpacing) - HalfWindow;
            _right = ((end - window) * StageScript.WallSpacing) - HalfWindow;

            AddBlock(transform, new Rect(-HalfWindow, HalfWindow, 2 * HalfWindow, Rim));
            AddBlock(transform, new Rect(-HalfWindow, -HalfHeight, 2 * HalfWindow, Rim));
            if (first < window)
            {
                AddBlock(transform, Rect.MinMaxRect(_left, -HalfHeight, -HalfWindow, HalfHeight));
            }

            if (window + 1 < end)
            {
                AddBlock(transform, Rect.MinMaxRect(HalfWindow, -HalfHeight, _right, HalfHeight));
            }
        }

        /// <summary>窓から左右へ、seconds 秒かけて開く。</summary>
        public void Open(float seconds)
        {
            _openTime = seconds;
            Stretch();
        }

        private void Update()
        {
            if (_age < _openTime)
            {
                _age += Time.deltaTime;
                Stretch();
            }
        }

        private void Stretch()
        {
            transform.localScale = new Vector3(Mathf.Clamp01(_age / _openTime), 1, 1);
        }

        /// <summary>この横の位置に壁があれば true。窓も含む。</summary>
        public bool Covers(float x)
        {
            var offset = x - transform.position.x;
            return offset >= _left && offset <= _right;
        }

        /// <summary>円が壁に触れていれば true。窓も壁の一部として扱う。</summary>
        public bool Touches(Vector2 center, float radius)
        {
            var offset = center - (Vector2)transform.position;
            var nearest = Vector2.Max(new Vector2(_left, -HalfHeight), Vector2.Min(new Vector2(_right, HalfHeight), offset));
            return (offset - nearest).sqrMagnitude <= radius * radius;
        }

        /// <summary>ブロックを崩す。壁そのものを消すのは Enemy に任せる。</summary>
        public void Crumble(GameTuning tuning)
        {
            if (tuning.CrumbleTime > 0)
            {
                var effect = new GameObject("Crumble Effect").AddComponent<CrumbleEffect>();
                effect.transform.position = transform.position;
                effect.Play(Rect.MinMaxRect(_left, -HalfHeight, _right, HalfHeight), _blockPrefab, tuning.CrumbleTime);
            }

            Broken?.Invoke();
        }

        /// <summary>塗りつぶした長方形を1つ足す。</summary>
        public static LineRenderer AddBlock(LineRenderer prefab, Transform parent, Rect area)
        {
            // 太さが高さと同じ線で、長方形を塗る
            var line = Instantiate(prefab, parent);
            line.numCapVertices = 0;
            line.transform.localPosition = area.center;
            line.widthMultiplier = area.height;
            line.SetShape(new[] { new Vector3(-area.width / 2, 0), new Vector3(area.width / 2, 0) });
            return line;
        }

        private void AddBlock(Transform parent, Rect area)
        {
            AddBlock(_blockPrefab, parent, area);
        }
    }
}
