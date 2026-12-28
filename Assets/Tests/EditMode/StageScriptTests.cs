using System;
using System.Linq;
using Morshoot.Core;
using Morshoot.Game;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Morshoot.Tests
{
    public class StageScriptTests
    {
        [Test]
        public void 行ごとに出現を読みコメントと空行は飛ばす()
        {
            var spawns = StageScript.Parse("# 説明\n\n1.5 E straight 0.25 # 最初\r\n3 T WEAVE 1\n").Spawns;

            Assert.That(spawns.Count, Is.EqualTo(2));
            Assert.That(spawns[0], Is.EqualTo(new EnemySpawn(1.5, 'E', EnemyMotion.Straight, 0.25f, 0)));
            Assert.That(spawns[1], Is.EqualTo(new EnemySpawn(3, 'T', EnemyMotion.Weave, 1, 0)));
        }

        [Test]
        public void 単語は同時に出て中心から左右に並ぶ()
        {
            var spawns = StageScript.Parse("2 SOS straight 0.5\n2 TE straight 0.5").Spawns;

            Assert.That(new string(spawns.Select(s => s.Letter).ToArray()), Is.EqualTo("SOSTE"));
            Assert.That(spawns.Select(s => s.Time), Is.All.EqualTo(2));
            const float gap = StageScript.FormationSpacing;
            Assert.That(spawns.Select(s => s.Offset), Is.EqualTo(new[] { -gap, 0, gap, -gap / 2, gap / 2 }).Within(0.0001f));
        }

        [TestCase("1 E straight")]
        [TestCase("1 E straight 0.5 0.5")]
        [TestCase("-1 E straight 0.5")]
        [TestCase("NaN E straight 0.5")]
        [TestCase("1 X straight 0.5")]
        [TestCase("1 e straight 0.5")]
        [TestCase("1 E zigzag 0.5")]
        [TestCase("1 E 1 0.5")]
        [TestCase("1 E straight 1.1")]
        [TestCase("1 E straight -0.1")]
        [TestCase("1 E straight 中央")]
        [TestCase("0.5 E straight 0.5")]
        public void 書き方の誤りは行番号を付けて伝える(string line)
        {
            Assert.That(() => StageScript.Parse("1 E straight 0.5\n" + line), Throws.TypeOf<FormatException>().With.Message.Contains("2行目"));
        }

        [TestCase(0, 30, "ET")]
        [TestCase(30, 65, "ETIAN")]
        [TestCase(65, 100, "ETIANMSO")]
        [TestCase(100, 135, "ETIANMSO")]
        public void ステージの区間ごとに決めた文字がすべて出る(double start, double end, string letters)
        {
            var spawns = Stage().Spawns.Where(s => s.Time >= start && s.Time < end).ToArray();

            Assert.That(spawns.Select(s => s.Letter).Distinct(), Is.SubsetOf(letters));
            var appeared = Stage().Spawns.Where(s => s.Time < end).Select(s => s.Letter).Distinct();
            Assert.That(appeared, Is.EquivalentTo(letters));
        }

        [Test]
        public void 最初の区間は直進だけでその後は蛇行も出る()
        {
            var spawns = Stage().Spawns;

            Assert.That(spawns.Where(s => s.Time < 30).Select(s => s.Motion), Is.All.EqualTo(EnemyMotion.Straight));
            Assert.That(spawns.Where(s => s.Time >= 30 && s.Time < 65).Select(s => s.Motion), Does.Contain(EnemyMotion.Weave));
            Assert.That(spawns[^1].Time, Is.LessThan(135));
        }

        [Test]
        public void 新しい文字は直進で単独で出る()
        {
            var spawns = Stage().Spawns;
            foreach (var letter in MorseCode.Letters)
            {
                var first = spawns.First(s => s.Letter == letter);
                Assert.That(first.Motion, Is.EqualTo(EnemyMotion.Straight), $"{letter}");
                Assert.That(spawns.Count(s => Math.Abs(s.Time - first.Time) < 3), Is.EqualTo(1), $"{letter} の前後3秒に、ほかの敵が出る");
            }
        }

        [Test]
        public void ステージの敵はどれもプレイ領域に収まる()
        {
            var tuning = AssetDatabase.LoadAssetAtPath<GameTuning>("Assets/Settings/GameTuning.asset");
            foreach (var spawn in Stage().Spawns)
            {
                var x = Mathf.Lerp(tuning.Field.xMin + 1, tuning.Field.xMax - 1, spawn.Position) + spawn.Offset;
                var reach = Mathf.Abs(x) + 0.5f + (spawn.Motion == EnemyMotion.Weave ? tuning.WeaveWidth : 0);
                Assert.That(reach, Is.LessThanOrEqualTo(tuning.Field.xMax), $"{spawn.Time}秒の {spawn.Letter}");
            }
        }

        private static StageScript Stage()
        {
            return StageScript.Parse(AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Settings/Stage1.txt").text);
        }
    }
}
