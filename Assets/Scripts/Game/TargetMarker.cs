using UnityEngine;

namespace Morshoot.Game
{
    /// <summary>狙っている敵を枠で囲む。固定中は枠を太くする。</summary>
    [RequireComponent(typeof(LineRenderer))]
    public sealed class TargetMarker : MonoBehaviour
    {
        [SerializeField] private PlayerGun _gun;
        [SerializeField] private float _width = 0.03f;
        [SerializeField] private float _lockedWidth = 0.09f;

        private LineRenderer _line;

        private void Awake()
        {
            _line = GetComponent<LineRenderer>();
        }

        private void LateUpdate()
        {
            var enemy = _gun.TargetEnemy;
            _line.enabled = enemy != null;
            if (enemy != null)
            {
                transform.position = enemy.transform.position;
                _line.widthMultiplier = _gun.IsLocked ? _lockedWidth : _width;
            }
        }
    }
}
