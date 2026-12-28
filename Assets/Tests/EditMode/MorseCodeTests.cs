using System.Linq;
using Morshoot.Core;
using NUnit.Framework;

namespace Morshoot.Tests
{
    public class MorseCodeTests
    {
        [TestCase('E', ".")]
        [TestCase('T', "-")]
        [TestCase('I', "..")]
        [TestCase('A', ".-")]
        [TestCase('N', "-.")]
        [TestCase('M', "--")]
        [TestCase('S', "...")]
        [TestCase('O', "---")]
        public void 符号が国際モールス符号と一致する(char letter, string expected)
        {
            Assert.That(MorseCode.TryGet(letter, out var symbols), Is.True);

            var actual = string.Concat(symbols.Select(s => s == MorseSymbol.Dot ? "." : "-"));
            Assert.That(actual, Is.EqualTo(expected));
        }

        [Test]
        public void 試作の文字は8文字だけ()
        {
            var found = Enumerable.Range(0, char.MaxValue)
                .Select(i => (char)i)
                .Where(c => MorseCode.TryGet(c, out _));

            Assert.That(found, Is.EquivalentTo("ETIANMSO"));
            Assert.That(MorseCode.Letters, Is.EquivalentTo("ETIANMSO"));
        }

        [Test]
        public void 表にない文字は見つからない()
        {
            Assert.That(MorseCode.TryGet('Z', out _), Is.False);
        }
    }
}
