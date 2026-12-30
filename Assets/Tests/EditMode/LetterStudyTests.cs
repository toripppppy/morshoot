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
        public void 途中で誤っても数え直さない()
        {
            var study = new LetterStudy();
            Strike(study, 'A', ".-");
            Strike(study, 'A', "-");
            Strike(study, 'A', "-.-");
            Assert.That(study.IsMastered('A', 2), Is.True);
            Assert.That(study.IsMastered('A', 3), Is.False);

            Strike(study, 'A', ".-");
            Assert.That(study.IsMastered('A', 3), Is.True);
            Strike(study, 'A', "-");
            Assert.That(study.IsMastered('A', 3), Is.True, "慣れた後に誤って、慣れが消えた");
        }

        [Test]
        public void 慣れた文字の符号は誤った標的にだけ見せる()
        {
            MorseCode.TryGet('A', out var code);
            var study = new LetterStudy();
            var target = new CodedTarget(code);
            Assert.That(study.HidesCode(target, 1), Is.False, "慣れる前から消えた");

            Strike(study, 'A', ".-");
            Assert.That(study.HidesCode(target, 1), Is.True);

            study.Record(new Shot(MorseSymbol.Dash, target, target.Strike(MorseSymbol.Dash)));
            Assert.That(study.HidesCode(target, 1), Is.False);
            Assert.That(study.HidesCode(new CodedTarget(code), 1), Is.True, "次の標的にも見せた");

            // 打ち直している間も、見せたままにする
            target.Strike(MorseSymbol.Dot);
            target.ResetProgress();
            Assert.That(study.HidesCode(target, 1), Is.False);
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
