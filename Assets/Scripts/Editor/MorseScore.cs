using System;
using System.Collections.Generic;
using System.Linq;
using Morshoot.Core;

namespace Morshoot.EditorTools
{
    /// <summary>ボタンを押してから離すまでの1打。時刻は演奏の開始からの秒数。</summary>
    public readonly struct KeyStroke
    {
        public KeyStroke(int letterIndex, MorseSymbol symbol, double press, double release)
        {
            LetterIndex = letterIndex;
            Symbol = symbol;
            Press = press;
            Release = release;
        }

        /// <summary>何文字目の打鍵か。空白は数えない。</summary>
        public int LetterIndex { get; }

        /// <summary>打つつもりの長短。誤打を混ぜたときは、符号表と食い違う。</summary>
        public MorseSymbol Symbol { get; }

        public double Press { get; }

        public double Release { get; }
    }

    /// <summary>文字列を、いつ押していつ離すかに変えたもの。同じ引数なら、いつも同じ結果になる。</summary>
    public sealed class MorseScore
    {
        // 国際モールス符号の比率。短点の長さを1とする。
        private const int DashUnits = 3;
        private const int SymbolGapUnits = 1;
        private const int LetterGapUnits = 3;
        private const int WordGapUnits = 7;

        /// <param name="text">打つ文字。空白は単語の区切りになる</param>
        /// <param name="unit">短点の長さ(秒)</param>
        /// <param name="jitter">長さのばらつき。0.2 なら、押す長さと間隔がそれぞれ ±20% の範囲でずれる</param>
        /// <param name="mistakes">1打ごとに長短を打ち間違える確率</param>
        /// <param name="seed">ばらつきと誤打の乱数の種</param>
        public MorseScore(string text, double unit, double jitter = 0, double mistakes = 0, int seed = 0)
        {
            Require(unit > 0 && double.IsFinite(unit), "短点の長さは正の秒数にする");
            Require(jitter >= 0 && jitter < 1, "ばらつきは0以上1未満にする");
            Require(mistakes >= 0 && mistakes <= 1, "誤打の確率は0以上1以下にする");

            var words = text.ToUpperInvariant().Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
            Letters = string.Concat(words);
            Require(Letters.Length > 0, "打つ文字がない");
            var unknown = Letters.Where(letter => !MorseCode.TryGet(letter, out _)).Distinct().ToArray();
            Require(unknown.Length == 0, $"符号表にない文字がある: {new string(unknown)}。使える文字: {MorseCode.Letters}");

            var random = new Random(seed);
            var strokes = new List<KeyStroke>();
            var time = 0.0;
            var letterIndex = 0;
            foreach (var word in words)
            {
                for (var i = 0; i < word.Length; i++, letterIndex++)
                {
                    MorseCode.TryGet(word[i], out var code);
                    for (var j = 0; j < code.Count; j++)
                    {
                        if (strokes.Count > 0)
                        {
                            time += Vary(j > 0 ? SymbolGapUnits : i > 0 ? LetterGapUnits : WordGapUnits);
                        }

                        var symbol = random.NextDouble() < mistakes ? Opposite(code[j]) : code[j];
                        var press = time;
                        time += Vary(symbol == MorseSymbol.Dot ? 1 : DashUnits);
                        strokes.Add(new KeyStroke(letterIndex, symbol, press, time));
                    }
                }
            }

            Strokes = strokes;

            double Vary(int units)
            {
                return units * unit * (1 + (jitter * ((2 * random.NextDouble()) - 1)));
            }
        }

        /// <summary>空白を除いた文字</summary>
        public string Letters { get; }

        public IReadOnlyList<KeyStroke> Strokes { get; }

        private static MorseSymbol Opposite(MorseSymbol symbol)
        {
            return symbol == MorseSymbol.Dot ? MorseSymbol.Dash : MorseSymbol.Dot;
        }

        private static void Require(bool condition, string message)
        {
            if (!condition)
            {
                throw new ArgumentException(message);
            }
        }
    }
}
