using Morshoot.Core;
using UnityEngine;

namespace Morshoot.Game
{
    /// <summary>LineRenderer に形と色を設定する共通の処理</summary>
    public static class LineView
    {
        /// <summary>短点の丸の直径。長点の線の太さに対する倍率</summary>
        public const float DotThickness = 2.2f;

        /// <summary>短点は丸、長点は棒にする。生成の直後に、1回だけ呼ぶ。</summary>
        public static void SetSymbol(this LineRenderer line, MorseSymbol symbol)
        {
            line.SetShape(LineShapes.Symbol(symbol));
            line.numCapVertices = 8;
            if (symbol == MorseSymbol.Dot)
            {
                line.widthMultiplier *= DotThickness;
            }
        }

        /// <summary>SetSymbol で描いたときの横幅</summary>
        public static float SymbolWidth(this LineRenderer prefab, MorseSymbol symbol, float scale)
        {
            return symbol == MorseSymbol.Dot
                ? prefab.widthMultiplier * DotThickness
                : LineShapes.Symbol(symbol)[1].x * 2 * scale;
        }

        /// <summary>同じ材質の線を、like の子に足す。子から見た位置で描く。</summary>
        public static LineRenderer AddChildLine(this LineRenderer like, string label)
        {
            var line = new GameObject(label).AddComponent<LineRenderer>();
            line.transform.SetParent(like.transform, false);
            line.sharedMaterial = like.sharedMaterial;
            line.useWorldSpace = false;
            return line;
        }

        public static void SetShape(this LineRenderer line, Vector3[] points)
        {
            line.positionCount = points.Length;
            line.SetPositions(points);
        }

        public static void SetColor(this LineRenderer line, Color color)
        {
            line.startColor = color;
            line.endColor = color;
        }
    }
}
