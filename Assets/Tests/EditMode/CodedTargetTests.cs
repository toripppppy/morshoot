using System;
using System.Linq;
using Morshoot.Core;
using NUnit.Framework;

namespace Morshoot.Tests
{
    public class CodedTargetTests
    {
        private const MorseSymbol Dot = MorseSymbol.Dot;
        private const MorseSymbol Dash = MorseSymbol.Dash;

        [Test]
        public void 正しく打ち終えた瞬間に撃破が確定する()
        {
            var target = new CodedTarget(new[] { Dot, Dash, Dot });

            Assert.That(target.Strike(Dot), Is.EqualTo(StrikeResult.Hit));
            Assert.That(target.Progress, Is.EqualTo(1));
            Assert.That(target.Strike(Dash), Is.EqualTo(StrikeResult.Hit));
            Assert.That(target.IsDefeated, Is.False);
            Assert.That(target.Strike(Dot), Is.EqualTo(StrikeResult.Defeated));
            Assert.That(target.IsDefeated, Is.True);
        }

        [TestCase(Dot, Dash)]
        [TestCase(Dash, Dot)]
        public void 一打の符号も正誤を判定する(MorseSymbol code, MorseSymbol wrong)
        {
            var target = new CodedTarget(new[] { code });

            Assert.That(target.Strike(wrong), Is.EqualTo(StrikeResult.Rejected));
            Assert.That(target.Strike(code), Is.EqualTo(StrikeResult.Defeated));
        }

        [Test]
        public void 誤ると弾かれて最初から打ち直しになる()
        {
            // 仕様書の例: S に「・−」と打つ
            var target = new CodedTarget(new[] { Dot, Dot, Dot });
            target.Strike(Dot);

            Assert.That(target.Strike(Dash), Is.EqualTo(StrikeResult.Rejected));
            Assert.That(target.Progress, Is.Zero);
            Assert.That(target.Strike(Dot), Is.EqualTo(StrikeResult.Hit));
            Assert.That(target.Strike(Dot), Is.EqualTo(StrikeResult.Hit));
            Assert.That(target.Strike(Dot), Is.EqualTo(StrikeResult.Defeated));
        }

        [Test]
        public void 誤った1打は打ち直しの1打目に数えない()
        {
            // N(−・)に「−−」と打つ。2打目の「−」は誤りであり、新しい1打目ではない
            var target = new CodedTarget(new[] { Dash, Dot });
            target.Strike(Dash);
            target.Strike(Dash);

            Assert.That(target.Progress, Is.Zero);
            Assert.That(target.Strike(Dot), Is.EqualTo(StrikeResult.Rejected));
        }

        [Test]
        public void 打ちかけの入力を最初に戻せる()
        {
            var target = new CodedTarget(new[] { Dot, Dash });
            target.Strike(Dot);
            target.ResetProgress();

            Assert.That(target.Progress, Is.Zero);
            Assert.That(target.Strike(Dot), Is.EqualTo(StrikeResult.Hit));
        }

        [Test]
        public void 撃破が確定した標的は戻らず再び打てない()
        {
            var target = new CodedTarget(new[] { Dot });
            target.Strike(Dot);
            target.ResetProgress();

            Assert.That(target.IsDefeated, Is.True);
            Assert.That(() => target.Strike(Dot), Throws.InvalidOperationException);
        }

        [Test]
        public void 試作の8文字はどれも符号どおりに打つと最後の1打で撃破できる()
        {
            foreach (var letter in "ETIANMSO")
            {
                MorseCode.TryGet(letter, out var code);
                var target = new CodedTarget(code);
                var results = code.Select(target.Strike).ToArray();

                Assert.That(results.Take(code.Count - 1), Is.All.EqualTo(StrikeResult.Hit), $"{letter}");
                Assert.That(results.Last(), Is.EqualTo(StrikeResult.Defeated), $"{letter}");
            }
        }

        [Test]
        public void 二十六文字のどれも符号どおりに打つと最後の1打で撃破できる()
        {
            foreach (var letter in MorseCode.Letters)
            {
                MorseCode.TryGet(letter, out var code);
                var target = new CodedTarget(code);
                var results = code.Select(target.Strike).ToArray();

                Assert.That(results.Take(code.Count - 1), Is.All.EqualTo(StrikeResult.Hit), $"{letter}");
                Assert.That(results.Last(), Is.EqualTo(StrikeResult.Defeated), $"{letter}");
            }
        }

        [Test]
        public void 誤ると打った符号とそれまでに正しかった数を知らせる()
        {
            var target = new CodedTarget(new[] { Dot, Dash });
            var told = new System.Collections.Generic.List<(MorseSymbol, int)>();
            target.Rejected += (symbol, correct) => told.Add((symbol, correct));
            target.Strike(Dash);
            target.Strike(Dot);
            target.Strike(Dot);
            target.Strike(Dot);
            target.Strike(Dash);

            Assert.That(told, Is.EqualTo(new[] { (Dash, 0), (Dot, 1) }));
        }

        [Test]
        public void 空の符号では作れない()
        {
            Assert.That(() => new CodedTarget(Array.Empty<MorseSymbol>()), Throws.ArgumentException);
        }
    }
}
