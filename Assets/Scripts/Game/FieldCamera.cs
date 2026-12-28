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
            _camera.orthographicSize = SizeToFit(_tuning.Field.size, _camera.aspect) + _margin;
        }

        /// <summary>領域が収まる最小の表示範囲(高さの半分)</summary>
        public static float SizeToFit(Vector2 field, float aspect)
        {
            return Mathf.Max(field.y, field.x / aspect) / 2;
        }
    }
}
