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
            var added = score.AddWordBonus(strokes, multiplier, new ScoreRules(100, 10, 5, 1.5, wordBonus));

            Assert.That(added, Is.EqualTo(points));
            Assert.That(score.Points, Is.EqualTo(100 + points));
            Assert.That(score.Combo, Is.EqualTo(1));
        }

        [TestCase(0, false, 600)]
        [TestCase(10, false, 1200)]
        [TestCase(0, true, 900)]
        public void 壁の得点はコンボと暗記の倍率にさらに掛かる(int combo, bool fromMemory, int points)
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
                added = score.Record(new Shot(symbol, target, target.Strike(symbol)), new ScoreRules(100, 10, 5, 1.5, 2, 1.5), fromMemory, true);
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
        public void 符号の表示なしで倒すと倍率に加えて得点が1点5倍になる()
        {
            var rules = new ScoreRules(100, 1, 5, 1.5);
            var score = new Score();
            score.Record(new Shot(MorseSymbol.Dot, Target('E'), StrikeResult.Defeated), rules, fromMemory: true);
            Assert.That(score.Points, Is.EqualTo(150));

            score.Record(new Shot(MorseSymbol.Dash, Target('A'), StrikeResult.Defeated), rules, fromMemory: true);
            Assert.That(score.Points, Is.EqualTo(150 + 600));

            score.Record(new Shot(MorseSymbol.Dot, Target('E'), StrikeResult.Defeated), rules, fromMemory: false);
            Assert.That(score.Points, Is.EqualTo(750 + 300));
        }

        [Test]
        public void 割り増しの小数の誤差で得点が減らない()
        {
            var score = new Score();
            score.Record(new Shot(MorseSymbol.Dot, Target('E'), StrikeResult.Defeated), new ScoreRules(100, 10, 5, 1.3f), fromMemory: true);
            Assert.That(score.Points, Is.EqualTo(130));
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
