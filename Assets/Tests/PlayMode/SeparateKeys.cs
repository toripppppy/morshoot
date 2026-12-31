using System;
using Morshoot.Game;
using NUnit.Framework;
using UnityEngine;

namespace Morshoot.Tests
{
    /// <summary>テストの間だけ、打ち方とキーの保存先を分ける。遊ぶ人の選択を書き換えず、その選択で結果も変わらないようにするため。</summary>
    [SetUpFixture]
    public class SeparateKeys
    {
        public const string Key = "Keying PlayMode Tests";

        /// <summary>何も選んでいない状態に戻す。</summary>
        public static void Clear()
        {
            Assert.That(KeyBindings.Key, Is.EqualTo(Key), "テストの始めに、保存先が分かれていない");
            Reset(Key);
        }

        private static void Reset(string next)
        {
            PlayerPrefs.DeleteKey($"{Key} Mode");
            foreach (var role in Enum.GetNames(typeof(KeyRole)))
            {
                PlayerPrefs.DeleteKey($"{Key} {role}");
            }

            KeyBindings.Key = next;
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
