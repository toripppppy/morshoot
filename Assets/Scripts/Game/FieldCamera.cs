using UnityEngine;

namespace Morshoot.Game
{
    /// <summary>画面の縦横比が変わっても、プレイ領域の全体を映す。</summary>
    [RequireComponent(typeof(Camera))]
    public sealed class FieldCamera : MonoBehaviour
    {
        [SerializeField] private GameTuning _tuning;
        [SerializeField, Min(0)] private float _margin = 0.3f;

        private Camera _camera;

        private void Awake()
        {
            _camera = GetComponent<Camera>();
        }

        private void LateUpdate()
        {
            // 縦長でも横長でも、上下左右のどこにも余白を残す
            _camera.orthographicSize = SizeToFit(_tuning.Field.size + (2 * _margin * Vector2.one), _camera.aspect);
        }

        /// <summary>画面いっぱいの Canvas の上での、領域の大きさ</summary>
        public static Vector2 SizeOnCanvas(Vector2 field, Camera camera, RectTransform canvas)
        {
            return field * (canvas.rect.height / (2 * camera.orthographicSize));
        }

        /// <summary>広げた枠と一緒に、横の表示を外側へ動かす距離(Canvas の長さ)</summary>
        public static float OutwardOnCanvas(GameTuning tuning, Camera camera, RectTransform canvas)
        {
            return SizeOnCanvas(new Vector2(tuning.Widening / 2, 0), camera, canvas).x;
        }

        /// <summary>領域が収まる最小の表示範囲(高さの半分)</summary>
        public static float SizeToFit(Vector2 field, float aspect)
        {
            return Mathf.Max(field.y, field.x / aspect) / 2;
        }
    }
}
