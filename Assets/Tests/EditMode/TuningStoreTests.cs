using System.IO;
using System.Linq;
using Morshoot.EditorTools;
using Morshoot.Game;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Morshoot.Tests
{
    /// <summary>本物の設定アセットは使わず、一時的なアセットで確かめる。</summary>
    public class TuningStoreTests
    {
        private const string TemporaryPath = "Assets/TuningStoreTests.asset";

        private GameTuning _tuning;
        private TuningStore _store;

        [SetUp]
        public void SetUp()
        {
            _tuning = ScriptableObject.CreateInstance<GameTuning>();
            AssetDatabase.CreateAsset(_tuning, TemporaryPath);
            AssetDatabase.SaveAssetIfDirty(_tuning);
            _store = new TuningStore(_tuning);
        }

        [TearDown]
        public void TearDown()
        {
            AssetDatabase.DeleteAsset(TemporaryPath);
        }

        [Test]
        public void 変えた値はすぐ読めるがファイルには書かれない()
        {
            var file = File.ReadAllText(TemporaryPath);
            var before = _store.Get("dashThreshold");

            _store.Set("dashThreshold", "0.3");

            Assert.That(_tuning.DashThreshold, Is.EqualTo(0.3f));
            Assert.That(_store.Get("dashThreshold"), Is.EqualTo("0.3"));
            Assert.That(_store.GetSaved("dashThreshold"), Is.EqualTo(before));

            AssetDatabase.SaveAssets();
            Assert.That(File.ReadAllText(TemporaryPath), Is.EqualTo(file), "ほかの保存に巻き込まれて書かれた");
        }

        [Test]
        public void 選んだ値だけを保存し残りは試したままにする()
        {
            var speed = _store.Get("enemySpeed");
            _store.Set("dashThreshold", "0.3");
            _store.Set("enemySpeed", "5");

            _store.Save(new[] { "dashThreshold" });

            Assert.That(_store.GetSaved("dashThreshold"), Is.EqualTo("0.3"));
            Assert.That(_store.GetSaved("enemySpeed"), Is.EqualTo(speed));
            Assert.That(_tuning.EnemySpeed, Is.EqualTo(5));
            Assert.That(File.ReadAllText(TemporaryPath), Does.Contain("_dashThreshold: 0.3"));
        }

        [Test]
        public void 選んだ値だけを保存済みの値に戻す()
        {
            var before = _store.Get("dashThreshold");
            _store.Set("dashThreshold", "0.3");
            _store.Set("enemySpeed", "5");

            _store.Reset(new[] { "dashThreshold" });

            Assert.That(_store.Get("dashThreshold"), Is.EqualTo(before));
            Assert.That(_store.Get("enemySpeed"), Is.EqualTo("5"));
        }

        [Test]
        public void 整数と組と文字列も変えられる()
        {
            _store.Set("toneFrequency", "700");
            _store.Set("fieldSize", "8,10.5");
            _store.Set("SPAWNLETTERS", "SOS");

            Assert.That(_tuning.ToneFrequency, Is.EqualTo(700));
            Assert.That(_tuning.Field.size, Is.EqualTo(new Vector2(8, 10.5f)));
            Assert.That(_tuning.SpawnLetters, Is.EqualTo("SOS"));
            Assert.That(_store.Get("fieldSize"), Is.EqualTo("8,10.5"));
        }

        [TestCase("dashThreshold", "0")]
        [TestCase("dashThreshold", "1.1")]
        [TestCase("dashThreshold", "NaN")]
        [TestCase("dashThreshold", "速い")]
        [TestCase("enemySpeed", "0")]
        [TestCase("toneFrequency", "600.5")]
        [TestCase("fieldSize", "9")]
        [TestCase("fieldSize", "0,12")]
        [TestCase("spawnLetters", "EX")]
        public void 使えない値は断り元の値を保つ(string name, string value)
        {
            var before = _store.Get(name);

            Assert.That(() => _store.Set(name, value), Throws.ArgumentException);
            Assert.That(_store.Get(name), Is.EqualTo(before));
        }

        [Test]
        public void ない名前を指定すると使える名前を伝える()
        {
            Assert.That(() => _store.Set("dash", "0.1"), Throws.ArgumentException.With.Message.Contains("dashThreshold"));
        }

        [Test]
        public void 設定の数値がすべて並び範囲も分かる()
        {
            Assert.That(_store.Names, Does.Contain("playerSpeed").And.Contain("spawnLetters"));
            Assert.That(_store.Names.Count(), Is.EqualTo(File.ReadLines(TemporaryPath).Count(line => line.StartsWith("  _"))));
            Assert.That(_store.Describe("dashThreshold"), Does.Contain("境界").And.Contain("0.05〜1"));
        }
    }
}
