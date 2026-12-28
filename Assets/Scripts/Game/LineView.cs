using UnityEngine;

namespace Morshoot.Game
{
    /// <summary>LineRenderer に形と色を設定する共通の処理</summary>
    public static class LineView
    {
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
