using UnityEngine;

namespace Morshoot.Game
{
    /// <summary>狙っている敵に十字の照準を合わせる。固定中は線を太くする。</summary>
    [RequireComponent(typeof(LineRenderer))]
    public sealed class TargetMarker : MonoBehaviour
    {
        [SerializeField] private PlayerGun _gun;
        [SerializeField] private float _width = 0.03f;
        [SerializeField] private float _lockedWidth = 0.09f;

        // 十字の4本の線。1本は自分、残りは子に持つ
        private LineRenderer[] _lines;

        private void Awake()
        {
            _lines = GetComponentsInChildren<LineRenderer>();
            var shapes = LineShapes.Crosshair();
            for (var i = 0; i < shapes.Length; i++)
            {
                _lines[i].SetShape(shapes[i]);
            }
        }

        private void LateUpdate()
        {
            var enemy = _gun.TargetEnemy;
            foreach (var line in _lines)
            {
                line.enabled = enemy != null;
                line.widthMultiplier = _gun.IsLocked ? _lockedWidth : _width;
            }

            if (enemy != null)
            {
                transform.position = enemy.transform.position;
            }
        }
    }
}
