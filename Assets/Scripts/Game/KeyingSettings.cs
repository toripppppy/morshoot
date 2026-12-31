using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.UI;

namespace Morshoot.Game
{
    /// <summary>
    /// 設定画面のうち、符号の打ち方と、そのキーを選ぶところ。
    /// キーを待つ間は、メニューの移動、決定、マウスを止める。仕様: docs/core/05-presentation.md「設定」
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class KeyingSettings : MonoBehaviour
    {
        [SerializeField] private MenuButton _mode;
        [SerializeField] private TMP_Text _about;
        [Tooltip("1キーのキー、2キーの「・」、「−」の順に並べる")]
        [SerializeField] private MenuButton[] _keys;
        [Tooltip("打ち方のボタンより上にあるものを、上から順に並べる")]
        [SerializeField] private Selectable[] _above;
        [SerializeField] private MenuButton _below;

        private CanvasGroup _group;
        private KeyRole? _waiting;
        private int _waitsFrom;

        // 決めたばかりのキー。離すまで、メニューの操作を戻さない
        private KeyControl _held;

        private void Awake()
        {
            _group = GetComponent<CanvasGroup>();
            _mode.Chosen += SwitchMode;
            for (var i = 0; i < _keys.Length; i++)
            {
                var role = (KeyRole)i;
                _keys[i].Chosen += () => Wait(role);
            }
        }

        private void OnEnable()
        {
            Show();
        }

        private void OnDisable()
        {
            Finish();
        }

        private void Update()
        {
            if (_held != null)
            {
                if (!_held.isPressed)
                {
                    Finish();
                }

                return;
            }

            // ボタンを決定したキーを、選んだキーとして受け取らない
            if (_waiting is not { } role || Time.frameCount == _waitsFrom || Keyboard.current == null)
            {
                return;
            }

            var pressed = Keyboard.current.allKeys.FirstOrDefault(key => key is { wasPressedThisFrame: true });
            if (pressed != null)
            {
                Choose(role, pressed);
            }
        }

        /// <summary>選んだ言語、打ち方、キーに合わせて、表示をすべて直す。</summary>
        public void Show()
        {
            var mode = KeyBindings.Mode;
            var name = mode == KeyingMode.OneKey ? "settings.keying.one" : "settings.keying.two";
            _mode.Label = Words.Get(name);
            _about.text = Words.Get(mode == KeyingMode.OneKey ? "settings.keying.one_about" : "settings.keying.two_about");
            foreach (var (role, label) in new[] { (KeyRole.Single, "settings.key"), (KeyRole.Dot, "settings.key.dot"), (KeyRole.Dash, "settings.key.dash") })
            {
                var button = _keys[(int)role];
                button.gameObject.SetActive(role == KeyRole.Single == (mode == KeyingMode.OneKey));
                button.Label = Words.Get(label, KeyBindings.NameOf(role));
            }

            Link();
        }

        /// <summary>キーを待っていれば、何も変えずにやめて true を返す。</summary>
        public bool Cancel()
        {
            if (_waiting == null && _held == null)
            {
                return false;
            }

            if (_waiting != null)
            {
                Finish();
                Show();
            }

            return true;
        }

        private void SwitchMode()
        {
            KeyBindings.Mode = KeyBindings.Mode == KeyingMode.OneKey ? KeyingMode.TwoKeys : KeyingMode.OneKey;
            Show();
        }

        private void Wait(KeyRole role)
        {
            _waiting = role;
            _waitsFrom = Time.frameCount;
            _about.text = Words.Get("settings.key.wait");
            LetOperate(false);
        }

        private void Choose(KeyRole role, KeyControl key)
        {
            if (!KeyBindings.Choose(role, key.name))
            {
                _about.text = Words.Get("settings.key.refused");
                return;
            }

            SoundPlayer.Play(Sound.MenuClick);
            _waiting = null;
            _held = key;
            Show();
        }

        private void Finish()
        {
            _waiting = null;
            _held = null;
            LetOperate(true);
        }

        private void LetOperate(bool isAllowed)
        {
            _group.blocksRaycasts = isAllowed;
            if (EventSystem.current != null)
            {
                EventSystem.current.sendNavigationEvents = isAllowed;
            }
        }

        // 自動で決めると、横に並ぶ2つのキーのどちらかが飛ばされるため、並びのとおりにつなぐ
        private void Link()
        {
            var isSingle = KeyBindings.Mode == KeyingMode.OneKey;
            var single = SelectableOf(_keys[(int)KeyRole.Single]);
            var dot = SelectableOf(_keys[(int)KeyRole.Dot]);
            var dash = SelectableOf(_keys[(int)KeyRole.Dash]);
            var column = new List<Selectable>(_above) { SelectableOf(_mode), isSingle ? single : dot, SelectableOf(_below) };
            for (var i = 0; i < column.Count; i++)
            {
                column[i].navigation = new Navigation
                {
                    mode = Navigation.Mode.Explicit,
                    selectOnUp = i > 0 ? column[i - 1] : null,
                    selectOnDown = i + 1 < column.Count ? column[i + 1] : null,
                    selectOnRight = column[i] == dot ? dash : null,
                };
            }

            dash.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = SelectableOf(_mode), selectOnDown = SelectableOf(_below), selectOnLeft = dot };
        }

        private static Selectable SelectableOf(MenuButton button)
        {
            return button.GetComponent<Selectable>();
        }
    }
}
