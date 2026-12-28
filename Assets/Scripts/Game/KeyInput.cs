using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Morshoot.Game
{
    /// <summary>
    /// 符号のボタンの入力口。押した時刻と離した時刻を知らせる。
    /// 自動演奏の間は、機器の入力やフォーカスの変化に影響されない。
    /// </summary>
    public sealed class KeyInput : MonoBehaviour
    {
        [SerializeField] private InputActionReference _key;

        private bool _isAutomated;

        public event Action<double> Pressed;

        public event Action<double> Released;

        /// <summary>押している途中の1打を、なかったことにする。</summary>
        public event Action Cancelled;

        /// <summary>自動演奏の間は true。切り替えると、押している途中の1打は取り消される。</summary>
        public bool IsAutomated
        {
            get => _isAutomated;
            set
            {
                _isAutomated = value;
                Cancelled?.Invoke();
            }
        }

        private void OnEnable()
        {
            _key.action.performed += OnPressed;
            _key.action.canceled += OnReleased;
            _key.action.Enable();
        }

        private void OnDisable()
        {
            _key.action.Disable();
            _key.action.performed -= OnPressed;
            _key.action.canceled -= OnReleased;
            Cancelled?.Invoke();
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused && !_isAutomated)
            {
                Cancelled?.Invoke();
            }
        }

        /// <summary>自動演奏で押す。</summary>
        public void Press(double time)
        {
            Pressed?.Invoke(time);
        }

        /// <summary>自動演奏で離す。</summary>
        public void Release(double time)
        {
            Released?.Invoke(time);
        }

        private void OnPressed(InputAction.CallbackContext context)
        {
            if (!_isAutomated)
            {
                Pressed?.Invoke(context.time);
            }
        }

        private void OnReleased(InputAction.CallbackContext context)
        {
            if (!_isAutomated)
            {
                Released?.Invoke(context.time);
            }
        }
    }
}
