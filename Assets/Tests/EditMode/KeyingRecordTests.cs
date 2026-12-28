using System.Linq;
using Morshoot.Core;
using NUnit.Framework;

namespace Morshoot.Tests
{
    public class KeyingRecordTests
    {
        [Test]
        public void 正確さは当てた打鍵の割合で標的がない1打は数えない()
        {
            var record = new KeyingRecord();
            Assert.That(record.AccuracyPercent, Is.Null);
            record.Record(new Shot(MorseSymbol.Dot, null, null));
            Assert.That(record.AccuracyPercent, Is.Null);

            Strike(record, 'A', ".-");
            Assert.That(record.AccuracyPercent, Is.EqualTo(100));
            Strike(record, 'A', "-");
            Assert.That(record.AccuracyPercent, Is.EqualTo(66), "端数は切り捨てる");
            record.Record(new Shot(MorseSymbol.Dot, null, null));
            Assert.That(record.AccuracyPercent, Is.EqualTo(66));
        }

        [Test]
        public void 一度でも誤れば100にならない()
        {
            var record = new KeyingRecord();
            for (var i = 0; i < 999; i++)
            {
                Strike(record, 'E', ".");
            }

            Strike(record, 'E', "-");
            Assert.That(record.AccuracyPercent, Is.EqualTo(99));
        }

        [Test]
        public void 誤入力は狙っていた文字ごとに数え多い順に並ぶ()
        {
            var record = new KeyingRecord();
            Assert.That(record.Mistakes, Is.Empty);
            Strike(record, 'E', ".");
            Strike(record, 'O', "--.");
            Strike(record, 'T', ".");
            Strike(record, 'N', ".");
            Strike(record, 'N', "--");

            Assert.That(record.Mistakes, Is.EqualTo(new[] { ('N', 2), ('T', 1), ('O', 1) }));
        }

        [Test]
        public void 符号から文字に戻せる()
        {
            foreach (var letter in MorseCode.Letters)
            {
                MorseCode.TryGet(letter, out var code);
                Assert.That(MorseCode.LetterOf(code), Is.EqualTo(letter));
                Assert.That(MorseCode.Notation(letter), Is.EqualTo(string.Concat(code.Select(symbol => symbol == MorseSymbol.Dot ? '.' : '-'))));
            }
        }

        private static void Strike(KeyingRecord record, char letter, string symbols)
        {
            MorseCode.TryGet(letter, out var code);
            var target = new CodedTarget(code);
            foreach (var symbol in symbols.Select(c => c == '.' ? MorseSymbol.Dot : MorseSymbol.Dash))
            {
                record.Record(new Shot(symbol, target, target.Strike(symbol)));
            }
        }
    }
}
