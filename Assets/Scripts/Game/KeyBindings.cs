using System;
using System.Linq;
using System.Text.RegularExpressions;
using Morshoot.Core;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Morshoot.Game
{
    /// <summary>符号の打ち方</summary>
    public enum KeyingMode
    {
        /// <summary>1つのキーの長短で打ち分ける</summary>
        OneKey,

        /// <summary>「・」と「−」を別々のキーで打つ</summary>
        TwoKeys,
    }

    /// <summary>符号のキーの役目</summary>
    public enum KeyRole
    {
        Single,
        Dot,
        Dash,
    }

    /// <summary>
    /// 遊ぶ人が選んだ打ち方とキーを PlayerPrefs に残す。キーは打ち方ごとに覚える。
    /// 仕様: docs/core/02-morse-combat.md「操作」
    /// </summary>
    [AutoStaticsCleanup]
    public static partial class KeyBindings
    {
        private const string DefaultKey = "Keying";
        private const string Device = "<Keyboard>/";

        // 移動、低速移動、決定、戻るに使うキーと、離したことが届かないことのあるキー
        private static readonly string[] _reserved =
        {
            "w", "a", "s", "d", "upArrow", "downArrow", "leftArrow", "rightArrow",
            "shift", "leftShift", "rightShift", "enter", "numpadEnter", "escape", "leftMeta", "rightMeta", "capsLock",
        };

        private static string _key;

        /// <summary>保存先の名前。テストは、遊ぶ人の選択に触れないよう別の名前にする。null で元に戻す。</summary>
        public static string Key
        {
            get => _key ?? DefaultKey;
            set => _key = value;
        }

        public static KeyingMode Mode
        {
            get => PlayerPrefs.GetInt($"{Key} Mode") == (int)KeyingMode.TwoKeys ? KeyingMode.TwoKeys : KeyingMode.OneKey;
            set
            {
                PlayerPrefs.SetInt($"{Key} Mode", (int)value);
                PlayerPrefs.Save();
            }
        }

        public static KeyRole RoleOf(MorseSymbol symbol)
        {
            return symbol == MorseSymbol.Dash ? KeyRole.Dash : KeyRole.Dot;
        }

        /// <summary>「space」のような、キーの位置の名前。文字の配列が違っても、同じ位置のキーを指す。</summary>
        public static string Of(KeyRole role)
        {
            var saved = PlayerPrefs.GetString($"{Key} {role}");
            return IsAllowed(saved) ? saved : Default(role);
        }

        public static string PathOf(KeyRole role)
        {
            return Device + Of(role);
        }

        /// <summary>ほかの操作に使わないキーなら true</summary>
        public static bool IsAllowed(string name)
        {
            return !string.IsNullOrEmpty(name) && !_reserved.Contains(name);
        }

        /// <summary>キーを決める。2キーのもう片方と同じなら、2つを入れ替える。使えないキーなら何も変えず、false を返す。</summary>
        public static bool Choose(KeyRole role, string name)
        {
            if (!IsAllowed(name))
            {
                return false;
            }

            if (role != KeyRole.Single)
            {
                var other = role == KeyRole.Dot ? KeyRole.Dash : KeyRole.Dot;
                if (Of(other) == name)
                {
                    PlayerPrefs.SetString($"{Key} {other}", Of(role));
                }
            }

            PlayerPrefs.SetString($"{Key} {role}", name);
            PlayerPrefs.Save();
            return true;
        }

        /// <summary>画面に出すキーの名前。フォントにある、英大文字と記号だけにする。</summary>
        public static string NameOf(KeyRole role)
        {
            // 1文字のキーは、使っている配列で刻まれている文字を出す
            var shown = InputSystem.FindControl(PathOf(role))?.displayName;
            return shown is { Length: 1 } && shown[0] is > ' ' and <= '~'
                ? shown.ToUpperInvariant()
                : Regex.Replace(Of(role), "(?<=[a-z])(?=[A-Z])|(?<=[a-z]{2})(?=[0-9])", " ").ToUpperInvariant();
        }

        private static string Default(KeyRole role)
        {
            return role switch
            {
                KeyRole.Single => "space",
                KeyRole.Dot => "n",
                KeyRole.Dash => "m",
                _ => throw new ArgumentOutOfRangeException(nameof(role), role, null),
            };
        }
    }
}
