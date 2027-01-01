using UnityEngine;

namespace Morshoot.Game
{
    /// <summary>線で描いた文字を、線の太さごと拡大、縮小する。作ったときの太さを、もとの太さとして覚える。</summary>
    public sealed class SizedLines
    {
        /// <summary>縮んだ線の太さの下限。これより細いと、小さな画面で線が欠ける。</summary>
        private const float MinLineWidth = 0.03f;

        private readonly LineRenderer[] _lines;
        private readonly float[] _widths;

        public SizedLines(Component root)
        {
            _lines = root.GetComponentsInChildren<LineRenderer>(true);
            _widths = System.Array.ConvertAll(_lines, line => line.widthMultiplier);
        }

        /// <summary>線の太さだけを変える。位置と長さは、親の大きさで変わる。</summary>
        public void Resize(float scale)
        {
            for (var i = 0; i < _lines.Length; i++)
            {
                // 線の太さは、大きさを変えても付いてこない。赤い弾の表示は、途中で消えることがある
                if (_lines[i] != null)
                {
                    _lines[i].widthMultiplier = Mathf.Max(_widths[i] * scale, Mathf.Min(_widths[i], MinLineWidth));
                }
            }
        }
    }
}
