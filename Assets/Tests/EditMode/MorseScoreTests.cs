using System.Collections.Generic;
using System.Linq;
using Morshoot.Core;
using Morshoot.EditorTools;
using NUnit.Framework;

namespace Morshoot.Tests
{
    public class MorseScoreTests
    {
        private const double Unit = 0.1;
        private const double Tolerance = 1e-9;

        [Test]
        public void 長短と間隔が国際モールス符号の比率になる()
        {
            // A は「・－」、T は「－」、空白の後の E は「・」
            var strokes = new MorseScore("at e", Unit).Strokes;

            Assert.That(strokes.Select(s => s.Symbol), Is.EqualTo(new[] { MorseSymbol.Dot, MorseSymbol.Dash, MorseSymbol.Dash, MorseSymbol.Dot }));
            Assert.That(strokes.Select(s => s.LetterIndex), Is.EqualTo(new[] { 0, 0, 1, 2 }));
            Assert.That(strokes.Select(s => s.Press / Unit), Is.EqualTo(new[] { 0.0, 2, 8, 18 }).Within(Tolerance));
            Assert.That(strokes.Select(s => s.Release / Unit), Is.EqualTo(new[] { 1.0, 5, 11, 19 }).Within(Tolerance));
        }

        [Test]
        public void ばらつきは指定した幅に収まり長短の並びは変わらない()
        {
            const double jitter = 0.3;
            var text = string.Concat(Enumerable.Repeat(MorseCode.Letters, 10));
            var exact = new MorseScore(text, Unit).Strokes;
            var varied = new MorseScore(text, Unit, jitter).Strokes;

            Assert.That(varied.Select(s => s.Symbol), Is.EqualTo(exact.Select(s => s.Symbol)));
            var ratios = varied.Zip(exact, (v, e) => (v.Release - v.Press) / (e.Release - e.Press)).ToArray();
            Assert.That(ratios, Is.All.InRange(1 - jitter, 1 + jitter));
            Assert.That(ratios.Min(), Is.LessThan(1 - (jitter / 2)));
            Assert.That(ratios.Max(), Is.GreaterThan(1 + (jitter / 2)));

            var gaps = Gaps(varied).Zip(Gaps(exact), (v, e) => v / e).ToArray();
            Assert.That(gaps, Is.All.InRange(1 - jitter - Tolerance, 1 + jitter + Tolerance));
            Assert.That(gaps.Max() - gaps.Min(), Is.GreaterThan(jitter));
        }

        [Test]
        public void 誤打の確率に応じて長短が入れ替わり押す長さもそれに合う()
        {
            var text = new string('E', 1000);

            Assert.That(CountDashes(new MorseScore(text, Unit)), Is.Zero);
            Assert.That(CountDashes(new MorseScore(text, Unit, mistakes: 1)), Is.EqualTo(1000));
            Assert.That(CountDashes(new MorseScore(text, Unit, mistakes: 0.2)), Is.InRange(130, 270));

            var dash = new MorseScore("E", Unit, mistakes: 1).Strokes.Single();
            Assert.That(dash.Release - dash.Press, Is.EqualTo(3 * Unit).Within(Tolerance));
        }

        [Test]
        public void 同じ種なら同じ打ち方で種を変えると変わる()
        {
            var first = new MorseScore("TITAN", Unit, 0.3, 0.3, 1).Strokes;

            Assert.That(new MorseScore("TITAN", Unit, 0.3, 0.3, 1).Strokes, Is.EqualTo(first));
            Assert.That(new MorseScore("TITAN", Unit, 0.3, 0.3, 2).Strokes, Is.Not.EqualTo(first));
        }

        [TestCase("", 0.1, 0, 0)]
        [TestCase("  ", 0.1, 0, 0)]
        [TestCase("TIX", 0.1, 0, 0)]
        [TestCase("E", 0, 0, 0)]
        [TestCase("E", double.NaN, 0, 0)]
        [TestCase("E", 0.1, 1, 0)]
        [TestCase("E", 0.1, -0.1, 0)]
        [TestCase("E", 0.1, 0, 1.1)]
        [TestCase("E", 0.1, 0, -0.1)]
        public void 打てない指定は断る(string text, double unit, double jitter, double mistakes)
        {
            Assert.That(() => new MorseScore(text, unit, jitter, mistakes), Throws.ArgumentException);
        }

        private static int CountDashes(MorseScore score)
        {
            return score.Strokes.Count(s => s.Symbol == MorseSymbol.Dash);
        }

        private static double[] Gaps(IReadOnlyList<KeyStroke> strokes)
        {
            return strokes.Skip(1).Zip(strokes, (next, previous) => next.Press - previous.Release).ToArray();
        }
    }
}
