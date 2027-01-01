using UnityEngine;

namespace Morshoot.Game
{
    /// <summary>文字が輪になって回り、単語の並びに収まるまでの動き。ボスの組み変わりと、タイトルの題名の登場に使う。</summary>
    public static class WordRing
    {
        // かかる時間のうち、輪に広がり終える時点、新しい文字が現れる間、並びに収まり始める時点
        private const float Gathered = 0.25f;
        private const float NewLetterFrom = 0.3f;
        private const float NewLetterTo = 0.6f;
        private const float Leaving = 0.7f;

        /// <summary>輪が回る数</summary>
        private const float Turns = 1.5f;

        /// <summary>輪の上の位置。0が真上で、1で時計回りに1周する。</summary>
        public static Vector3 OnCircle(float turn)
        {
            var angle = 2 * Mathf.PI * (0.25f - turn);
            return new Vector3(Mathf.Cos(angle), Mathf.Sin(angle));
        }

        /// <summary>進み具合(0〜1)での、文字の位置。place は輪の中の場所(0〜1)。from は始まりの位置で、新しく現れる文字なら null。center は輪の中心</summary>
        public static Vector3 Position(float progress, float place, Vector2 radius, Vector3? from, Vector3 goal, Vector3 center = default)
        {
            var ring = center + Vector3.Scale(OnCircle(place + (Turns * progress)), radius);
            var start = from is { } old ? Vector3.Lerp(old, ring, Mathf.SmoothStep(0, 1, progress / Gathered)) : ring;
            return Vector3.Lerp(start, goal, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(Leaving, 1, progress)));
        }

        /// <summary>進み具合(0〜1)での、文字の大きさ。新しい文字は0から、残った文字は縮んだ大きさから、1へ戻る。</summary>
        public static float Size(float progress, bool isNew, float fallenScale)
        {
            return isNew ? Mathf.InverseLerp(NewLetterFrom, NewLetterTo, progress) : Mathf.Lerp(fallenScale, 1, progress / Gathered);
        }
    }
}
