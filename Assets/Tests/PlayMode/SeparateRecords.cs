using Morshoot.Game;
using NUnit.Framework;
using UnityEngine;

namespace Morshoot.Tests
{
    /// <summary>テストの間だけ、記録の保存先を分ける。遊んだ記録を書き換えないため。</summary>
    [SetUpFixture]
    public class SeparateRecords
    {
        public const string Key = "Records PlayMode Tests";

        /// <summary>何も遊んでいない状態に戻す。</summary>
        public static void Clear()
        {
            // ここで初めて分けると、記録を気にしないほかのテストが、遊んだ記録に書き込んでいても気づけない
            Assert.That(RecordStore.Key, Is.EqualTo(Key), "テストの始めに、保存先が分かれていない");
            Reset();
        }

        private static void Reset()
        {
            PlayerPrefs.DeleteKey(Key);
            RecordStore.Key = Key;
        }

        [OneTimeSetUp]
        public void Separate()
        {
            Reset();
        }

        [OneTimeTearDown]
        public void Restore()
        {
            PlayerPrefs.DeleteKey(Key);
            RecordStore.Key = null;
        }
    }
}
