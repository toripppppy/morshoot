using System;
using Morshoot.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Morshoot.Game
{
    /// <summary>
    /// 符号のボタンの入力口。押した時刻と離した時刻を知らせる。選んだ打ち方のボタンだけを受け付ける。
    /// 自動演奏の間は、機器の入力やフォーカスの変化に影響されない。
    /// </summary>
    public sealed class KeyInput : MonoBehaviour
    {
        [SerializeField] private InputActionReference _key;
        [SerializeField] private InputActionReference _dot;
        [SerializeField] private InputActionReference _dash;

        private bool _isAutomated;

        /// <summary>長短で打ち分けるボタンを押した。</summary>
        public event Action<double> Pressed;

        public event Action<double> Released;

        /// <summary>「・」か「−」に決まっているボタンを押した。</summary>
        public event Action<MorseSymbol, double> Struck;

        public event Action<MorseSymbol, double> Lifted;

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
            if (KeyBindings.Mode == KeyingMode.OneKey)
            {
                Listen(_key, KeyRole.Single);
            }
            else
            {
                Listen(_dot, KeyRole.Dot);
                Listen(_dash, KeyRole.Dash);
            }
        }

        private void OnDisable()
        {
            foreach (var button in new[] { _key.action, _dot.action, _dash.action })
            {
                button.Disable();
                button.performed -= OnPressed;
                button.canceled -= OnReleased;
                button.RemoveAllBindingOverrides();
            }

            Cancelled?.Invoke();
        }

        private void Listen(InputAction button, KeyRole role)
        {
            var keyboard = button.bindings.IndexOf(binding => binding.path.StartsWith("<Keyboard>"));
            button.ApplyBindingOverride(keyboard, KeyBindings.PathOf(role));
            button.performed += OnPressed;
            button.canceled += OnReleased;
            button.Enable();
        }

        /// <summary>「・」か「−」に決まっているボタンなら、その符号</summary>
        private MorseSymbol? SymbolOf(InputAction button)
        {
            return button == _dot.action ? MorseSymbol.Dot : button == _dash.action ? MorseSymbol.Dash : null;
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
            if (_isAutomated)
            {
                return;
            }

            if (SymbolOf(context.action) is { } symbol)
            {
                Struck?.Invoke(symbol, context.time);
            }
            else
            {
                Pressed?.Invoke(context.time);
            }
        }

        private void OnReleased(InputAction.CallbackContext context)
        {
            if (_isAutomated)
            {
                return;
            }

            if (SymbolOf(context.action) is { } symbol)
            {
                Lifted?.Invoke(symbol, context.time);
            }
            else
            {
                Released?.Invoke(context.time);
            }
        }
    }
}
