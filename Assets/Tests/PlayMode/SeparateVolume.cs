using System;
using Morshoot.Game;
using NUnit.Framework;
using UnityEngine;

namespace Morshoot.Tests
{
    /// <summary>テストの間だけ、音量の保存先を分ける。遊ぶ人が選んだ音量を書き換えず、その音量で結果も変わらないようにするため。</summary>
    [SetUpFixture]
    public class SeparateVolume
    {
        public const string Key = "Volume PlayMode Tests";

        /// <summary>何も選んでいない状態に戻す。</summary>
        public static void Clear()
        {
            Assert.That(VolumeStore.Key, Is.EqualTo(Key), "テストの始めに、保存先が分かれていない");
            Reset(Key);
        }

        private static void Reset(string next)
        {
            foreach (var kind in Enum.GetNames(typeof(VolumeKind)))
            {
                PlayerPrefs.DeleteKey($"{Key} {kind}");
            }

            VolumeStore.Key = next;
        }

        [OneTimeSetUp]
        public void Separate()
        {
            Reset(Key);
        }

        [OneTimeTearDown]
        public void Restore()
        {
            Reset(null);
        }
    }
}
