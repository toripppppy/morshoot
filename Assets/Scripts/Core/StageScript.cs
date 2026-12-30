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
        public EnemySpawn(double time, char letter, EnemyMotion motion, float position, float offset, bool isInFormation = false, string word = null)
        {
            Time = time;
            Letter = letter;
            Motion = motion;
            Position = position;
            Offset = offset;
            IsInFormation = isInFormation;
            Word = word;
        }

        /// <summary>ステージの開始からの秒数</summary>
        public double Time { get; }

        public char Letter { get; }

        public EnemyMotion Motion { get; }

        /// <summary>左右の位置。0が左端、1が右端</summary>
        public float Position { get; }

        /// <summary>単語の隊列の中で、中心から左右にずれる距離</summary>
        public float Offset { get; }

        /// <summary>隣に別の文字が並ぶなら true</summary>
        public bool IsInFormation { get; }

        /// <summary>単語レベルの敵の1文字なら、その単語。文字レベルの敵なら null。同じ単語の文字は、左から続けて並ぶ。</summary>
        public string Word { get; }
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

    /// <summary>ステージの激しさ。全ステージ共通の数値に掛ける倍率</summary>
    public readonly struct StagePace
    {
        public StagePace(float enemySpeed, float shotSpeed, float shotInterval)
        {
            EnemySpeed = enemySpeed;
            ShotSpeed = shotSpeed;
            ShotInterval = shotInterval;
        }

        /// <summary>共通の数値のまま</summary>
        public static StagePace Normal => new(1, 1, 1);

        public float EnemySpeed { get; }

        public float ShotSpeed { get; }

        /// <summary>小さいほど、続けて撃つ。</summary>
        public float ShotInterval { get; }
    }

    /// <summary>
    /// ステージの出現表。1行に「秒 文字 動き 左右の位置」を書く。[JAZZ] のように囲むと単語レベルの敵、囲まずに続けると文字レベルの敵の横並びになる。
    /// 出現より前の行には「speed 倍率」「shotspeed 倍率」「shotinterval 倍率」で激しさを書ける。
    /// 最後の行には「秒 文字 boss」でボスを書ける。
    /// </summary>
    public sealed class StageScript
    {
        /// <summary>隊列の文字の間隔</summary>
        public const float FormationSpacing = 1.2f;

        private const string BossWord = "boss";
        private const string SpeedWord = "speed";
        private const string ShotSpeedWord = "shotspeed";
        private const string ShotIntervalWord = "shotinterval";

        private StageScript(IReadOnlyList<EnemySpawn> spawns, BossSpawn? boss, StagePace pace)
        {
            Spawns = spawns;
            Boss = boss;
            Pace = pace;
        }

        /// <summary>早い順に並んだ出現</summary>
        public IReadOnlyList<EnemySpawn> Spawns { get; }

        /// <summary>いなければ null</summary>
        public BossSpawn? Boss { get; }

        public StagePace Pace { get; }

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
            var rates = new Dictionary<string, float>();
            var lines = text.Split('\n');
            for (var i = 0; i < lines.Length; i++)
            {
                var words = lines[i].Split('#')[0].Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
                if (words.Length == 0)
                {
                    continue;
                }

                Require(boss == null, i + 1, "ボスは最後の行に書く");
                if (IsRate(words[0]))
                {
                    Require(spawns.Count == 0, i + 1, "倍率は、敵の出現より前に書く");
                    AddRate(words, i + 1, rates);
                }
                else if (words.Length == 3 && words[2].Equals(BossWord, StringComparison.OrdinalIgnoreCase))
                {
                    boss = new BossSpawn(ParseTime(words[0], i + 1, spawns), ParseLetters(words[1], i + 1));
                }
                else
                {
                    AddLine(words, i + 1, spawns);
                }
            }

            var pace = new StagePace(rates.GetValueOrDefault(SpeedWord, 1), rates.GetValueOrDefault(ShotSpeedWord, 1), rates.GetValueOrDefault(ShotIntervalWord, 1));
            return new StageScript(spawns, boss, pace);
        }

        private static bool IsRate(string word)
        {
            return word is SpeedWord or ShotSpeedWord or ShotIntervalWord;
        }

        private static void AddRate(string[] words, int line, Dictionary<string, float> rates)
        {
            Require(words.Length == 2, line, $"「{words[0]} 倍率」の2つを書く");
            Require(TryParse(words[1], out var rate) && rate >= 0.1 && rate <= 10, line, $"倍率は0.1から10にする: {words[1]}");
            Require(rates.TryAdd(words[0], (float)rate), line, $"{words[0]} を2回書いている");
        }

        private static void AddLine(string[] words, int line, List<EnemySpawn> spawns)
        {
            Require(words.Length == 4, line, "「秒 文字 動き 左右の位置」の4つを書く");
            var time = ParseTime(words[0], line, spawns);
            Require(TryParse(words[3], out var position) && position >= 0 && position <= 1, line, $"左右の位置は0から1にする: {words[3]}");

            var isMotion = Enum.TryParse<EnemyMotion>(words[2], true, out var motion) && !char.IsDigit(words[2][0]);
            Require(isMotion, line, $"知らない動き: {words[2]}。使える動き: {string.Join(", ", Enum.GetNames(typeof(EnemyMotion)))}");

            var isWord = words[1].Length > 2 && words[1][0] == '[' && words[1][^1] == ']';
            var letters = ParseLetters(isWord ? words[1][1..^1] : words[1], line);
            Require(!isWord || letters.Length > 1, line, $"単語は2文字以上にする: {words[1]}");
            Require(!isWord || motion != EnemyMotion.Shooter, line, "単語の動きは straight か weave にする");
            for (var i = 0; i < letters.Length; i++)
            {
                spawns.Add(new EnemySpawn(time, letters[i], motion, (float)position, FormationOffset(i, letters.Length), letters.Length > 1, isWord ? letters : null));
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
