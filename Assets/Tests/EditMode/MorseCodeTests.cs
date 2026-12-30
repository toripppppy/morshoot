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
        [TestCase('D', "-..")]
        [TestCase('K', "-.-")]
        [TestCase('R', ".-.")]
        [TestCase('U', "..-")]
        [TestCase('F', "..-.")]
        [TestCase('G', "--.")]
        [TestCase('H', "....")]
        [TestCase('L', ".-..")]
        [TestCase('W', ".--")]
        [TestCase('B', "-...")]
        [TestCase('C', "-.-.")]
        [TestCase('P', ".--.")]
        [TestCase('V', "...-")]
        [TestCase('Y', "-.--")]
        [TestCase('J', ".---")]
        [TestCase('Q', "--.-")]
        [TestCase('X', "-..-")]
        [TestCase('Z', "--..")]
        public void 符号が国際モールス符号と一致する(char letter, string expected)
        {
            Assert.That(MorseCode.TryGet(letter, out var symbols), Is.True);

            var actual = string.Concat(symbols.Select(s => s == MorseSymbol.Dot ? "." : "-"));
            Assert.That(actual, Is.EqualTo(expected));
        }

        [Test]
        public void 文字はAからZの26文字だけ()
        {
            var found = Enumerable.Range(0, char.MaxValue)
                .Select(i => (char)i)
                .Where(c => MorseCode.TryGet(c, out _));

            Assert.That(found, Is.EquivalentTo("ABCDEFGHIJKLMNOPQRSTUVWXYZ"));
            Assert.That(MorseCode.Letters, Is.EquivalentTo("ABCDEFGHIJKLMNOPQRSTUVWXYZ"));
        }

        [Test]
        public void 表にない文字は見つからない()
        {
            Assert.That(MorseCode.TryGet('1', out _), Is.False);
        }
    }
}
