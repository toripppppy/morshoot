using System;
using System.Linq;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Morshoot.Game
{
    /// <summary>設定画面で音量を変えられる音の種類</summary>
    public enum VolumeKind
    {
        /// <summary>効果音と信号音</summary>
        Effects,
        Music,
    }

    /// <summary>
    /// 遊ぶ人が選んだ音量を PlayerPrefs に残す。GameTuning で決めた大きさに、この割合を掛けて鳴らす。
    /// 仕様: docs/core/05-presentation.md「設定」
    /// </summary>
    [AutoStaticsCleanup]
    public static partial class VolumeStore
    {
        /// <summary>一番大きい段階。最初はこの大きさで鳴らす。</summary>
        public const int Max = 10;

        private const string DefaultKey = "Volume";

        private static string _key;
        private static int[] _levels;

        /// <summary>保存先の名前。テストは、遊ぶ人の選択に触れないよう別の名前にする。null で元に戻す。</summary>
        public static string Key
        {
            get => _key ?? DefaultKey;
            set
            {
                _key = value;
                _levels = null;
            }
        }

        /// <summary>0(無音)から Max までの段階</summary>
        public static int Level(VolumeKind kind)
        {
            _levels ??= Enum.GetValues(typeof(VolumeKind)).Cast<VolumeKind>().Select(Read).ToArray();
            return _levels[(int)kind];
        }

        /// <summary>段階を、0から1の割合にしたもの</summary>
        public static float Rate(VolumeKind kind)
        {
            return (float)Level(kind) / Max;
        }

        public static void Choose(VolumeKind kind, int level)
        {
            PlayerPrefs.SetInt(NameOf(kind), level);
            PlayerPrefs.Save();
            _levels = null;
        }

        private static int Read(VolumeKind kind)
        {
            return Mathf.Clamp(PlayerPrefs.GetInt(NameOf(kind), Max), 0, Max);
        }

        private static string NameOf(VolumeKind kind)
        {
            return $"{Key} {kind}";
        }
    }
}
