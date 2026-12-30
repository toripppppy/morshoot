using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Morshoot.Core
{
    public enum EnemyMotion
    {
        /// <summary>まっすぐ下りる。</summary>
        Straight,

        /// <summary>左右に揺れて下りる。</summary>
        Weave,

        /// <summary>上部で止まって弾を撃ち、しばらくすると下りる。</summary>
        Shooter,
    }

    /// <summary>敵1体の出現</summary>
    public readonly struct EnemySpawn
    {
        public EnemySpawn(double time, char letter, EnemyMotion motion, float position, float offset, bool isInFormation = false)
        {
            Time = time;
            Letter = letter;
            Motion = motion;
            Position = position;
            Offset = offset;
            IsInFormation = isInFormation;
        }

        /// <summary>ステージの開始からの秒数</summary>
        public double Time { get; }

        public char Letter { get; }

        public EnemyMotion Motion { get; }

        /// <summary>左右の位置。0が左端、1が右端</summary>
        public float Position { get; }

        /// <summary>単語の隊列の中で、中心から左右にずれる距離</summary>
        public float Offset { get; }

        /// <summary>隣に別の文字が並ぶ、単語の隊列の1文字なら true</summary>
        public bool IsInFormation { get; }
    }

    /// <summary>ステージの最後に出るボス</summary>
    public readonly struct BossSpawn
    {
        public BossSpawn(double time, string letters)
        {
            Time = time;
            Letters = letters;
        }

        /// <summary>早くてもこの秒数までは出ない。ほかの敵が残っていれば、いなくなるまで待つ。</summary>
        public double Time { get; }

        public string Letters { get; }
    }

    /// <summary>
    /// ステージの出現表。1行に「秒 文字 動き 左右の位置」を書く。2文字以上なら横一列の隊列になる。
    /// 最後の行には「秒 文字 boss」でボスを書ける。
    /// </summary>
    public sealed class StageScript
    {
        /// <summary>隊列の文字の間隔</summary>
        public const float FormationSpacing = 1.2f;

        private const string BossWord = "boss";

        private StageScript(IReadOnlyList<EnemySpawn> spawns, BossSpawn? boss)
        {
            Spawns = spawns;
            Boss = boss;
        }

        /// <summary>早い順に並んだ出現</summary>
        public IReadOnlyList<EnemySpawn> Spawns { get; }

        /// <summary>いなければ null</summary>
        public BossSpawn? Boss { get; }

        /// <summary>ボスを含めて、このステージに出る文字</summary>
        public IEnumerable<char> Letters => Spawns.Select(spawn => spawn.Letter).Concat(Boss?.Letters ?? "").Distinct();

        /// <summary>隊列の文字が、中心から左右にずれる距離</summary>
        public static float FormationOffset(int index, int count)
        {
            return (index - ((count - 1) / 2f)) * FormationSpacing;
        }

        /// <summary>「#」から行末まではコメント。書き方の誤りは、行番号を付けて FormatException にする。</summary>
        public static StageScript Parse(string text)
        {
            var spawns = new List<EnemySpawn>();
            BossSpawn? boss = null;
            var lines = text.Split('\n');
            for (var i = 0; i < lines.Length; i++)
            {
                var words = lines[i].Split('#')[0].Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
                if (words.Length == 0)
                {
                    continue;
                }

                Require(boss == null, i + 1, "ボスは最後の行に書く");
                if (words.Length == 3 && words[2].Equals(BossWord, StringComparison.OrdinalIgnoreCase))
                {
                    boss = new BossSpawn(ParseTime(words[0], i + 1, spawns), ParseLetters(words[1], i + 1));
                }
                else
                {
                    AddLine(words, i + 1, spawns);
                }
            }

            return new StageScript(spawns, boss);
        }

        private static void AddLine(string[] words, int line, List<EnemySpawn> spawns)
        {
            Require(words.Length == 4, line, "「秒 文字 動き 左右の位置」の4つを書く");
            var time = ParseTime(words[0], line, spawns);
            Require(TryParse(words[3], out var position) && position >= 0 && position <= 1, line, $"左右の位置は0から1にする: {words[3]}");

            var isMotion = Enum.TryParse<EnemyMotion>(words[2], true, out var motion) && !char.IsDigit(words[2][0]);
            Require(isMotion, line, $"知らない動き: {words[2]}。使える動き: {string.Join(", ", Enum.GetNames(typeof(EnemyMotion)))}");

            var letters = ParseLetters(words[1], line);
            for (var i = 0; i < letters.Length; i++)
            {
                spawns.Add(new EnemySpawn(time, letters[i], motion, (float)position, FormationOffset(i, letters.Length), letters.Length > 1));
            }
        }

        private static double ParseTime(string word, int line, List<EnemySpawn> spawns)
        {
            Require(TryParse(word, out var time) && time >= 0, line, $"秒は0以上の数にする: {word}");
            Require(spawns.Count == 0 || time >= spawns[^1].Time, line, "早い順に並べる");
            return time;
        }

        private static string ParseLetters(string word, int line)
        {
            var unknown = word.Where(letter => !MorseCode.TryGet(letter, out _)).ToArray();
            Require(unknown.Length == 0, line, $"符号表にない文字: {new string(unknown)}。使える文字: {MorseCode.Letters}");
            return word;
        }

        private static bool TryParse(string word, out double value)
        {
            return double.TryParse(word, NumberStyles.Float, CultureInfo.InvariantCulture, out value) && double.IsFinite(value);
        }

        private static void Require(bool condition, int line, string message)
        {
            if (!condition)
            {
                throw new FormatException($"出現表の{line}行目: {message}");
            }
        }
    }
}
