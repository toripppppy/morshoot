using System.Reflection;
using Morshoot.Game;
using UnityEngine;

namespace Morshoot.Tests
{
    /// <summary>設定アセットは変えず、写しを使って狙い方を切り替える。</summary>
    public static class AimMode
    {
        /// <summary>自機に渡した写しを返す。テストの終わりに DestroyImmediate で消す。</summary>
        public static GameTuning Use(PlayerGun gun, GameTuning tuning, bool auto)
        {
            var copy = Object.Instantiate(tuning);
            JsonUtility.FromJsonOverwrite($"{{\"_autoAim\":{(auto ? 1 : 0)}}}", copy);
            typeof(PlayerGun).GetField("_tuning", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(gun, copy);
            return copy;
        }
    }
}
