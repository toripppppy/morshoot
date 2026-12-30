using UnityEngine;
using UnityEngine.InputSystem;

namespace Morshoot.Game
{
    /// <summary>自機をプレイ領域の中で動かす。</summary>
    public sealed class PlayerMover : MonoBehaviour
    {
        [SerializeField] private GameTuning _tuning;
        [SerializeField] private InputActionReference _move;

        private void OnEnable()
        {
            _move.action.Enable();
        }

        private void OnDisable()
        {
            _move.action.Disable();
        }

        private void Update()
        {
            var direction = _move.action.ReadValue<Vector2>();
            var next = (Vector2)transform.position + (direction * (_tuning.PlayerSpeed * Time.deltaTime));

            var field = _tuning.Field;
            var margin = Vector2.one * _tuning.PlayerRadius;
            transform.position = Vector2.Max(field.min + margin, Vector2.Min(field.max - margin, next));
        }
    }
}
