using System.Linq;
using Morshoot.Core;
using NUnit.Framework;

namespace Morshoot.Tests
{
    public class LetterStudyTests
    {
        [Test]
        public void 同じ文字を決めた回数倒すと慣れたことになる()
        {
            var study = new LetterStudy();
            for (var i = 0; i < 3; i++)
            {
                Assert.That(study.IsMastered('A', 3), Is.False);
                Strike(study, 'A', ".-");
            }

            Assert.That(study.IsMastered('A', 3), Is.True);
            Assert.That(study.IsMastered('A', 4), Is.False);
            Assert.That(study.IsMastered('N', 3), Is.False);
        }

        [Test]
        public void 誤るとその文字だけ数え直す()
        {
            var study = new LetterStudy();
            for (var i = 0; i < 5; i++)
            {
                Strike(study, 'A', ".-");
                Strike(study, 'E', ".");
            }

            Strike(study, 'A', "-");
            Assert.That(study.IsMastered('A', 1), Is.False);
            Assert.That(study.IsMastered('E', 3), Is.True);

            Strike(study, 'A', ".-");
            Strike(study, 'A', ".-");
            Assert.That(study.IsMastered('A', 3), Is.False);
            Strike(study, 'A', ".-");
            Assert.That(study.IsMastered('A', 3), Is.True);
        }

        [Test]
        public void 倒していない1打と標的がない1打は数えない()
        {
            var study = new LetterStudy();
            Strike(study, 'O', "--");
            study.Record(new Shot(MorseSymbol.Dot, null, null));

            Assert.That(MorseCode.Letters.Any(letter => study.IsMastered(letter, 1)), Is.False);
        }

        private static void Strike(LetterStudy study, char letter, string symbols)
        {
            MorseCode.TryGet(letter, out var code);
            var target = new CodedTarget(code);
            foreach (var symbol in symbols.Select(c => c == '.' ? MorseSymbol.Dot : MorseSymbol.Dash))
            {
                study.Record(new Shot(symbol, target, target.Strike(symbol)));
            }
        }
    }
}
