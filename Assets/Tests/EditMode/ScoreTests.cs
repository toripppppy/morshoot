using System.Linq;
using Morshoot.Core;
using NUnit.Framework;

namespace Morshoot.Tests
{
    public class ScoreTests
    {
        private static readonly ScoreRules _rules = new(100, 10, 5);

        [TestCase('E', 100)]
        [TestCase('A', 200)]
        [TestCase('O', 300)]
        public void 基本点は符号の打数に比例し倒したときに入る(char letter, int points)
        {
            var score = new Score();
            var target = Target(letter);
            foreach (var symbol in target.Code)
            {
                Assert.That(score.Points, Is.Zero, "倒す前に得点が入った");
                score.Record(new Shot(symbol, target, target.Strike(symbol)), _rules);
            }

            Assert.That(score.Points, Is.EqualTo(points));
            Assert.That(score.Combo, Is.EqualTo(1));
        }

        [TestCase(14, 1, 2, 2800)]
        [TestCase(14, 5, 2, 14000)]
        [TestCase(8, 1, 1.5, 1200)]
        [TestCase(8, 1, 0, 0)]
        public void 単語のボーナスは打数と倍率に比例しコンボは変えない(int strokes, int multiplier, double wordBonus, int points)
        {
            var score = new Score();
            Defeat(score);
            var added = score.AddWordBonus(strokes, multiplier, new ScoreRules(100, 10, 5, wordBonus));

            Assert.That(added, Is.EqualTo(points));
            Assert.That(score.Points, Is.EqualTo(100 + points));
            Assert.That(score.Combo, Is.EqualTo(1));
        }

        [TestCase(0, 600)]
        [TestCase(10, 1200)]
        public void 壁の得点はコンボの倍率にさらに掛かる(int combo, int points)
        {
            var score = new Score();
            for (var i = 0; i < combo; i++)
            {
                Defeat(score);
            }

            var target = Target('X');
            var before = score.Points;
            var added = 0L;
            foreach (var symbol in target.Code)
            {
                added = score.Record(new Shot(symbol, target, target.Strike(symbol)), new ScoreRules(100, 10, 5, 2, 1.5), true);
            }

            Assert.That(added, Is.EqualTo(points));
            Assert.That(score.Points - before, Is.EqualTo(points));
            Assert.That(score.Combo, Is.EqualTo(combo + 1));
        }

        [Test]
        public void 倍率は10体ごとに1上がり最大で5倍になる()
        {
            var score = new Score();
            var multipliers = Enumerable.Range(0, 60).Select(_ =>
            {
                var before = score.Points;
                Defeat(score);
                return (score.Points - before) / 100;
            }).ToArray();

            Assert.That(multipliers, Is.EqualTo(Enumerable.Range(0, 60).Select(defeated => (long)System.Math.Min(5, 1 + (defeated / 10)))));
            Assert.That(score.MaxCombo, Is.EqualTo(60));
        }

        [Test]
        public void 誤入力でコンボと倍率が元に戻り得点と最大コンボは残る()
        {
            var score = new Score();
            for (var i = 0; i < 12; i++)
            {
                Defeat(score);
            }

            var points = score.Points;
            score.Record(new Shot(MorseSymbol.Dash, Target('E'), StrikeResult.Rejected), _rules);

            Assert.That(score.Combo, Is.Zero);
            Assert.That(score.Multiplier(_rules), Is.EqualTo(1));
            Assert.That(score.Points, Is.EqualTo(points));
            Assert.That(score.MaxCombo, Is.EqualTo(12));

            Defeat(score);
            Assert.That(score.Points, Is.EqualTo(points + 100));
            Assert.That(score.MaxCombo, Is.EqualTo(12));
        }

        [Test]
        public void 割り増しの小数の誤差で得点が減らない()
        {
            var score = new Score();
            score.Record(new Shot(MorseSymbol.Dot, Target('E'), StrikeResult.Defeated), new ScoreRules(100, 10, 5, 0, 1.3f), true);
            Assert.That(score.Points, Is.EqualTo(130));
        }

        [Test]
        public void ボスが出したものを倒しても得点とコンボと倒した数に入らず誤ればコンボが終わる()
        {
            var rules = new ScoreRules(100, 10, 5, 2, 1.5);
            var score = new Score();
            MorseCode.TryGet('X', out var code);
            var shot = new Shot(code[^1], new CodedTarget(code), StrikeResult.Defeated);
            for (var i = 0; i < 10; i++)
            {
                Assert.That(score.Record(shot, rules, isWall: true, isSummoned: true), Is.Zero);
            }

            Assert.That((score.Points, score.Defeats, score.Combo, score.MaxCombo), Is.EqualTo((0L, 0, 0, 0)));

            // 続けて倒しても、次に倒した敵の倍率は上がらない
            Assert.That(score.Record(shot, rules), Is.EqualTo(400));
            Assert.That((score.Defeats, score.Combo), Is.EqualTo((1, 1)));
            score.Record(new Shot(code[^1], new CodedTarget(code), StrikeResult.Rejected), rules, isSummoned: true);
            Assert.That(score.Combo, Is.Zero);
        }

        [Test]
        public void 標的がない1打は得点にもコンボにも影響しない()
        {
            var score = new Score();
            Defeat(score);
            score.Record(new Shot(MorseSymbol.Dash, null, null), _rules);

            Assert.That(score.Points, Is.EqualTo(100));
            Assert.That(score.Combo, Is.EqualTo(1));
        }

        private static void Defeat(Score score)
        {
            score.Record(new Shot(MorseSymbol.Dot, Target('E'), StrikeResult.Defeated), _rules);
        }

        private static CodedTarget Target(char letter)
        {
            MorseCode.TryGet(letter, out var code);
            return new CodedTarget(code);
        }
    }
}
