using System.Linq;
using Morshoot.Core;
using Morshoot.Game;
using NUnit.Framework;
using UnityEngine;

namespace Morshoot.Tests
{
    /// <summary>遊んだ記録には触れず、別の保存先で確かめる。</summary>
    public class RecordStoreTests
    {
        private const string TemporaryKey = "Records RecordStoreTests";

        [SetUp]
        public void SetUp()
        {
            RecordStore.Key = TemporaryKey;
        }

        [TearDown]
        public void TearDown()
        {
            PlayerPrefs.DeleteKey(TemporaryKey);
            RecordStore.Key = null;
        }

        [Test]
        public void 保存した解禁とスコア表を読み直せる()
        {
            RecordStore.Add(GameMode.Normal, 0, new ScoreEntry(300, true));
            RecordStore.Add(GameMode.Normal, 0, new ScoreEntry(5_000_000_000, false));
            RecordStore.Add(GameMode.Operator, 9, new ScoreEntry(200, false));
            RecordStore.Add(GameMode.Operator, 0, new ScoreEntry(0, true));
            var before = RecordStore.Records;
            Reload();

            Assert.That(RecordStore.Records, Is.Not.SameAs(before));
            Assert.That(RecordStore.Records.Scores(GameMode.Normal, 0), Is.EqualTo(new[] { new ScoreEntry(5_000_000_000, false), new ScoreEntry(300, true) }));
            Assert.That(RecordStore.Records.Scores(GameMode.Operator, 9), Is.EqualTo(new[] { new ScoreEntry(200, false) }));
            Assert.That(RecordStore.Records.IsOpen(GameMode.Normal, 1), Is.True);
            Assert.That(RecordStore.Records.IsOpen(GameMode.Operator, 1), Is.True, "点のないクリアが消えた");
            Assert.That(RecordStore.Records.IsCleared(GameMode.Operator, 9), Is.False);
        }

        [TestCase("")]
        [TestCase("こわれた")]
        [TestCase("{\"version\":1,\"stages\":[{\"mode\":")]
        [TestCase("{\"version\":1}")]
        [TestCase("{\"version\":999,\"stages\":[{\"mode\":\"Normal\",\"stage\":1,\"isCleared\":true}]}")]
        [TestCase("{\"version\":1,\"stages\":[{\"mode\":\"Unknown\",\"stage\":1,\"isCleared\":true},{\"mode\":\"7\",\"stage\":1,\"isCleared\":true},{\"mode\":\"Normal\",\"stage\":0,\"isCleared\":true}]}")]
        public void 読めない内容なら最初の状態から始め新しく保存できる(string saved)
        {
            PlayerPrefs.SetString(TemporaryKey, saved);
            Reload();
            Assert.That(RecordStore.Records.Played, Is.Empty);

            RecordStore.Add(GameMode.Normal, 0, new ScoreEntry(100, true));
            Reload();
            Assert.That(RecordStore.Records.Scores(GameMode.Normal, 0).Single().Points, Is.EqualTo(100));
        }

        /// <summary>ゲームを閉じて開き直したときと同じように、保存先から読み直させる。</summary>
        private static void Reload()
        {
            RecordStore.Key = TemporaryKey;
        }
    }
}
