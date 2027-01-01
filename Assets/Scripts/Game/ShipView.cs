using System.Collections.Generic;
using UnityEngine;

namespace Morshoot.Game
{
    /// <summary>自機の姿。電鍵を載せた戦闘機の機体と、つまみの丸。本編とタイトルで使う。</summary>
    public sealed class ShipView
    {
        // 機体と丸で同じ太さにする。細いと、ほかの文字や弾より細かく見える
        private const float LineWidth = 0.05f;

        private readonly List<LineRenderer> _ship = new();
        private readonly LineRenderer _circle;
        private readonly float _size;

        /// <summary>first を機体の最初の1本に使い、残りをその子に足す。size は、線の太さの倍率</summary>
        public ShipView(LineRenderer first, float size = 1)
        {
            _size = size;
            foreach (var points in LineShapes.Ship())
            {
                _ship.Add(Draw(_ship.Count == 0 ? first : first.AddChildLine("Ship Line"), points));
            }

            _circle = Draw(first.AddChildLine("Hit Circle"), LineShapes.Circle());
            _circle.loop = true;
        }

        /// <summary>丸の線の外側の端を、当たり判定の端に合わせる。</summary>
        public void FitCircle(float hitRadius)
        {
            _circle.transform.localScale = Vector3.one * Mathf.Max(0, (2 * hitRadius) - LineWidth);
        }

        /// <summary>丸を残して、機体だけを出すか隠す。</summary>
        public void ShowShip(bool isShown)
        {
            foreach (var line in _ship)
            {
                line.enabled = isShown;
            }
        }

        private LineRenderer Draw(LineRenderer line, Vector3[] points)
        {
            line.startWidth = line.endWidth = LineWidth * _size;
            line.SetShape(points);
            return line;
        }
    }
}
