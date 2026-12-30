using System.Collections.Generic;
using System.Linq;

namespace Morshoot.Core
{
    public enum MorseSymbol
    {
        Dot,
        Dash,
    }

    /// <summary>A〜Zの国際モールス符号。仕様: docs/core/02-morse-combat.md</summary>
    public static class MorseCode
    {
        /// <summary>符号表のすべての文字。ステージで覚える順に並ぶ。</summary>
        public const string Letters = "ETIANMSO" + "DKRU" + "FGHLW" + "BCPVY" + "JQXZ";

        public static bool TryGet(char letter, out IReadOnlyList<MorseSymbol> symbols)
        {
            var code = Notation(letter);
            symbols = code == null ? null : Parse(code);
            return code != null;
        }

        /// <summary>符号表にある符号から、その文字を返す。</summary>
        public static char LetterOf(IEnumerable<MorseSymbol> code)
        {
            return Letters.First(letter => Parse(Notation(letter)).SequenceEqual(code));
        }

        /// <summary>短点を「.」、長点を「-」で書いた符号。符号表になければ null</summary>
        public static string Notation(char letter)
        {
            return letter switch
            {
                'E' => ".",
                'T' => "-",
                'I' => "..",
                'A' => ".-",
                'N' => "-.",
                'M' => "--",
                'S' => "...",
                'O' => "---",
                'D' => "-..",
                'K' => "-.-",
                'R' => ".-.",
                'U' => "..-",
                'F' => "..-.",
                'G' => "--.",
                'H' => "....",
                'L' => ".-..",
                'W' => ".--",
                'B' => "-...",
                'C' => "-.-.",
                'P' => ".--.",
                'V' => "...-",
                'Y' => "-.--",
                'J' => ".---",
                'Q' => "--.-",
                'X' => "-..-",
                'Z' => "--..",
                _ => null,
            };
        }

        private static MorseSymbol[] Parse(string code)
        {
            var symbols = new MorseSymbol[code.Length];
            for (var i = 0; i < code.Length; i++)
            {
                symbols[i] = code[i] == '.' ? MorseSymbol.Dot : MorseSymbol.Dash;
            }

            return symbols;
        }
    }
}
