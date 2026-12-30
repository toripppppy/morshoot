using UnityEngine;
using UnityEngine.UI;

namespace Morshoot.Game
{
    /// <summary>文字の形を変えずに、中心から左右へ離す。</summary>
    [RequireComponent(typeof(Text))]
    public sealed class SpreadText : BaseMeshEffect
    {
        // 1文字を作る頂点の数
        private const int Corners = 4;

        private float _spread;

        /// <summary>中心からの距離を、何倍ぶん増やすか。0なら元の並び</summary>
        public float Spread
        {
            get => _spread;
            set
            {
                _spread = value;
                graphic.SetVerticesDirty();
            }
        }

        public override void ModifyMesh(VertexHelper vh)
        {
            var vertex = default(UIVertex);
            for (var first = 0; first + Corners <= vh.currentVertCount; first += Corners)
            {
                var center = 0f;
                for (var i = 0; i < Corners; i++)
                {
                    vh.PopulateUIVertex(ref vertex, first + i);
                    center += vertex.position.x / Corners;
                }

                for (var i = 0; i < Corners; i++)
                {
                    vh.PopulateUIVertex(ref vertex, first + i);
                    vertex.position.x += center * _spread;
                    vh.SetUIVertex(vertex, first + i);
                }
            }
        }
    }
}
