using UnityEngine;
using UnityEngine.InputSystem;

namespace Morshoot.Game
{
    /// <summary>自機をプレイ領域の中で動かす。低速のボタンを押している間は、細かく位置を合わせられるようゆっくり動く。</summary>
    public sealed class PlayerMover : MonoBehaviour
    {
        [SerializeField] private GameTuning _tuning;
        [SerializeField] private InputActionReference _move;
        [SerializeField] private InputActionReference _slow;

        private void OnEnable()
        {
            _move.action.Enable();
            _slow.action.Enable();
        }

        private void OnDisable()
        {
            _move.action.Disable();
            _slow.action.Disable();
        }

        private void Update()
        {
            var direction = _move.action.ReadValue<Vector2>();
            var speed = _slow.action.IsPressed() ? _tuning.PlayerSlowSpeed : _tuning.PlayerSpeed;
            var next = (Vector2)transform.position + (direction * (speed * Time.deltaTime));

            var field = _tuning.Field;
            var margin = Vector2.one * _tuning.PlayerRadius;
            transform.position = Vector2.Max(field.min + margin, Vector2.Min(field.max - margin, next));
        }
    }
}
