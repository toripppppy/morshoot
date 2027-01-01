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
        public EnemySpawn(double time, char letter, EnemyMotion motion, float position, float offset, float spacing = 0, string word = null, string wall = null)
        {
            Time = time;
            Letter = letter;
            Motion = motion;
            Position = position;
            Offset = offset;
            Spacing = spacing;
            Word = word;
            Wall = wall;
        }

        /// <summary>ステージの開始からの秒数</summary>
        public double Time { get; }

        public char Letter { get; }

        public EnemyMotion Motion { get; }

        /// <summary>左右の位置。0が左端、1が右端</summary>
        public float Position { get; }

        /// <summary>単語の中や、壁を置く横幅の中で、中心から左右にずれる距離</summary>
        public float Offset { get; }

        /// <summary>隣に並ぶ文字との間隔。1文字だけで出るなら0</summary>
        public float Spacing { get; }

        /// <summary>隣に別の文字が並ぶなら true</summary>
        public bool IsInFormation => Spacing > 0;

        /// <summary>壁なら、「**W**___」のような形。壁でなければ null</summary>
        public string Wall { get; }

        public bool IsWall => Wall != null;

        /// <summary>単語レベルの敵の1文字なら、その単語。文字レベルの敵なら null。同じ単語の文字は、左から続けて並ぶ。</summary>
        public string Word { get; }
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
    /// 「秒 **W**___ wall」は、横幅を8つに分けて置く壁。文字の場所が窓、* がブロック、_ が空き。
    /// 出現より前の行には「speed 倍率」「shotspeed 倍率」「shotinterval 倍率」で激しさを書ける。
    /// 最後には「秒 文字 boss」でボスを書ける。その後に「文字 next」を続けると、倒すたびに次の単語へ組み変わる。
    /// どちらも、行の終わりに circle(輪になって回る)か reverse(右から順に打つ)を付けられる。
    /// その下の行には「攻撃 間隔 数」「wall 間隔 壁の形...」「spike 間隔 文字」で、その段階の攻撃を書ける。
    /// </summary>
    public sealed class StageScript
    {
        /// <summary>隊列の文字の間隔</summary>
        public const float FormationSpacing = 1.2f;

        /// <summary>壁を分ける枠の数</summary>
        public const int WallSlots = 8;

        /// <summary>壁の1枠の幅。8つでプレイ領域の横幅になる</summary>
        public const float WallSpacing = 1.125f;

        /// <summary>壁の空きの印</summary>
        public const char WallGap = '_';

        /// <summary>雨の隙間の幅の下限。自機が余裕を持って通れる幅にする</summary>
        public const float MinRainGap = 1.5f;

        private const char WallBlock = '*';
        private const string WallWord = "wall";
        private const string BossWord = "boss";
        private const string NextPhaseWord = "next";
        private const string CircleWord = "circle";
        private const string ReverseWord = "reverse";
        private const string SpeedWord = "speed";
        private const string ShotSpeedWord = "shotspeed";
        private const string ShotIntervalWord = "shotinterval";
        private const string ShooterWord = "shooter";
        private const string EnemyWord = "enemy";

        private StageScript(IReadOnlyList<EnemySpawn> spawns, BossSpawn? boss, StagePace pace, IReadOnlyList<BossAttack> shooterAttacks = null, IReadOnlyList<BossAttack> enemyAttacks = null)
        {
            EnemyAttacks = enemyAttacks ?? Array.Empty<BossAttack>();
            ShooterAttacks = shooterAttacks ?? Array.Empty<BossAttack>();
            Spawns = spawns;
            Boss = boss;
            Pace = pace;
        }

        /// <summary>早い順に並んだ出現</summary>
        public IReadOnlyList<EnemySpawn> Spawns { get; }

        /// <summary>いなければ null</summary>
        public BossSpawn? Boss { get; }

        public StagePace Pace { get; }

        /// <summary>射手の撃ち方。出た順に使い回す。空なら、自機へ1発ずつ撃つ</summary>
        public IReadOnlyList<BossAttack> ShooterAttacks { get; }

        /// <summary>直進と蛇行の、文字レベルの敵の撃ち方。出た順に使い回す。空なら撃たない。壁と単語は、いつも撃たない</summary>
        public IReadOnlyList<BossAttack> EnemyAttacks { get; }

        /// <summary>ボスを含めて、このステージに出る文字</summary>
        public IEnumerable<char> Letters => Spawns.Select(spawn => spawn.Letter).Concat(Boss?.Letters ?? "").Distinct();

        /// <summary>ボスの文字も含めた、倒せる敵の数</summary>
        public int EnemyCount => Spawns.Count + (Boss?.Letters.Length ?? 0);

        /// <summary>すべての敵を、出現した順に、誤入力なしで倒したときの得点</summary>
        public long BestScore(ScoreRules rules)
        {
            var score = new Score();
            var left = 0;
            foreach (var spawn in Spawns)
            {
                if (spawn.Word == null)
                {
                    Defeat(score, spawn.Letter, rules, spawn.IsWall);
                }
                else if (left > 0)
                {
                    // 単語は、最初の文字のときにまとめて倒した
                    left--;
                }
                else
                {
                    DefeatWord(score, spawn.Word, rules);
                    left = spawn.Word.Length - 1;
                }
            }

            DefeatWord(score, Boss?.Letters ?? "", rules);
            return score.Points;
        }

        /// <summary>すべての敵を誤入力なしで倒し、理論値を獲得したなら true。倒す順番で変わるため、得点は見ない。</summary>
        public bool IsPerfect(Score score, KeyingRecord keying)
        {
            return EnemyCount > 0 && score.Defeats == EnemyCount && !keying.Mistakes.Any();
        }

        private static void DefeatWord(Score score, string word, ScoreRules rules)
        {
            var multiplier = 0;
            var strokes = 0;
            foreach (var letter in word)
            {
                multiplier = score.Multiplier(rules);
                strokes += Defeat(score, letter, rules, false);
            }

            score.AddWordBonus(strokes, multiplier, rules);
        }

        /// <summary>打数を返す。</summary>
        private static int Defeat(Score score, char letter, ScoreRules rules, bool isWall)
        {
            MorseCode.TryGet(letter, out var code);
            score.Record(new Shot(code[^1], new CodedTarget(code), StrikeResult.Defeated), rules, isWall);
            return code.Count;
        }

        /// <summary>隊列の文字が、中心から左右にずれる距離</summary>
        public static float FormationOffset(int index, int count)
        {
            return (index - ((count - 1) / 2f)) * FormationSpacing;
        }

        /// <summary>「#」から行末まではコメント。書き方の誤りは、行番号を付けて FormatException にする。</summary>
        public static StageScript Parse(string text)
        {
            var spawns = new List<EnemySpawn>();
            var bossTime = 0.0;
            var phases = new List<BossPhase>();
            var rates = new Dictionary<string, float>();
            var lines = text.Split('\n');
            for (var i = 0; i < lines.Length; i++)
            {
                var words = lines[i].Split('#')[0].Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
                if (words.Length == 0)
                {
                    continue;
                }

                if (phases.Count > 0)
                {
                    if (words.Length > 1 && words[1].Equals(NextPhaseWord, StringComparison.OrdinalIgnoreCase))
                    {
                        phases.Add(ParsePhase(words[0], words[2..], i + 1));
                    }
                    else
                    {
                        var phase = phases[^1];
                        phases[^1] = new BossPhase(phase.Letters, phase.IsCircle, phase.IsReversed, phase.Attacks.Append(ParseAttack(words, i + 1)).ToArray());
                    }
                }
                else if (IsRate(words[0]))
                {
                    Require(spawns.Count == 0, i + 1, "倍率は、敵の出現より前に書く");
                    AddRate(words, i + 1, rates);
                }
                else if (words.Length >= 3 && words[2].Equals(BossWord, StringComparison.OrdinalIgnoreCase))
                {
                    bossTime = ParseTime(words[0], i + 1, spawns);
                    phases.Add(ParsePhase(words[1], words[3..], i + 1));
                }
                else if (words.Length == 3 && words[2].Equals(WallWord, StringComparison.OrdinalIgnoreCase))
                {
                    AddWall(words, i + 1, spawns);
                }
                else
                {
                    AddLine(words, i + 1, spawns);
                }
            }

            var pace = new StagePace(rates.GetValueOrDefault(SpeedWord, 1), rates.GetValueOrDefault(ShotSpeedWord, 1), rates.GetValueOrDefault(ShotIntervalWord, 1));
            return new StageScript(spawns, phases.Count > 0 ? new BossSpawn(bossTime, phases) : null, pace);
        }

        /// <summary>
        /// 敵の出方はそのままで、弾幕だけを text のものに替えた出現表を返す。「#」から行末まではコメント。
        /// 初めに「shotspeed 倍率」と、射手の撃ち方の「shooter fan 間隔 数」「shooter ring 間隔 数」と、直進と蛇行の敵の撃ち方の「enemy fan 間隔 数」などを書ける。
        /// 続けて、ボスの段階ごとに、単語だけの行と、その下に攻撃を書く。単語は、もとの出現表と同じ順にすべて書く。
        /// </summary>
        public StageScript WithBarrage(string text)
        {
            var old = Boss?.Phases ?? Array.Empty<BossPhase>();
            var rates = new Dictionary<string, float>();
            var shooters = new List<BossAttack>();
            var enemies = new List<BossAttack>();
            var attacks = new List<List<BossAttack>>();
            var lines = text.Split('\n');
            for (var i = 0; i < lines.Length; i++)
            {
                var words = lines[i].Split('#')[0].Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
                if (words.Length == 0)
                {
                    continue;
                }

                if (words.Length == 1)
                {
                    Require(attacks.Count == 0 || attacks[^1].Count > 0, i + 1, "前の段階に攻撃がない");
                    Require(attacks.Count < old.Count && words[0] == old[attacks.Count].Letters, i + 1, $"もとの出現表の段階と合わない: {words[0]}");
                    attacks.Add(new List<BossAttack>());
                }
                else if (attacks.Count > 0)
                {
                    attacks[^1].Add(ParseAttack(words, i + 1));
                }
                else if (words[0] is ShooterWord or EnemyWord)
                {
                    var attack = ParseAttack(words[1..], i + 1);
                    Require(attack.Kind is BossAttackKind.Fan or BossAttackKind.Ring, i + 1, $"道中の敵の撃ち方は fan か ring にする: {words[1]}");
                    (words[0] == ShooterWord ? shooters : enemies).Add(attack);
                }
                else
                {
                    Require(words[0] == ShotSpeedWord, i + 1, $"段階より前に書けるのは {ShotSpeedWord}、{ShooterWord}、{EnemyWord}: {words[0]}");
                    AddRate(words, i + 1, rates);
                }
            }

            Require(attacks.Count == old.Count && attacks.All(phase => phase.Count > 0), lines.Length, "すべての段階の攻撃を書く");
            var phases = old.Select((phase, i) => new BossPhase(phase.Letters, phase.IsCircle, phase.IsReversed, attacks[i])).ToArray();
            var pace = new StagePace(Pace.EnemySpeed, rates.GetValueOrDefault(ShotSpeedWord, Pace.ShotSpeed), Pace.ShotInterval);
            return new StageScript(Spawns, Boss is { } boss ? new BossSpawn(boss.Time, phases) : null, pace, shooters, enemies);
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
                spawns.Add(new EnemySpawn(time, letters[i], motion, (float)position, FormationOffset(i, letters.Length), letters.Length > 1 ? FormationSpacing : 0, isWord ? letters : null));
            }
        }

        private static void AddWall(string[] words, int line, List<EnemySpawn> spawns)
        {
            var time = ParseTime(words[0], line, spawns);
            var slots = words[1];
            var letter = ParseWall(slots, line);
            var offset = (slots.IndexOf(letter) - ((WallSlots - 1) / 2f)) * WallSpacing;
            spawns.Add(new EnemySpawn(time, letter, EnemyMotion.Straight, 0.5f, offset, wall: slots));
        }

        /// <summary>壁の形を確かめ、窓の文字を返す。</summary>
        private static char ParseWall(string slots, int line)
        {
            Require(slots.Length == WallSlots, line, $"壁は{WallSlots}文字で書く。ブロックは {WallBlock}、空きは {WallGap}: {slots}");
            var letters = ParseLetters(slots.Replace(WallGap.ToString(), "").Replace(WallBlock.ToString(), ""), line);
            Require(letters.Length == 1, line, $"壁の文字は1つだけ書く: {slots}");
            Require(!slots.Trim(WallGap).Contains(WallGap), line, $"壁の途中に空きは作れない: {slots}");
            return letters[0];
        }

        private static double ParseTime(string word, int line, List<EnemySpawn> spawns)
        {
            Require(TryParse(word, out var time) && time >= 0, line, $"秒は0以上の数にする: {word}");
            Require(spawns.Count == 0 || time >= spawns[^1].Time, line, "早い順に並べる");
            return time;
        }

        private static BossPhase ParsePhase(string word, string[] options, int line)
        {
            Require(word.Length <= BossPhase.MaxLetters, line, $"ボスの単語は{BossPhase.MaxLetters}文字までにする: {word}");
            Require(options.All(option => option is CircleWord or ReverseWord), line, $"単語の後に書けるのは {CircleWord} か {ReverseWord}: {string.Join(" ", options)}");
            return new BossPhase(ParseLetters(word, line), options.Contains(CircleWord), options.Contains(ReverseWord));
        }

        private static BossAttack ParseAttack(string[] words, int line)
        {
            var isKind = Enum.TryParse<BossAttackKind>(words[0], true, out var kind) && !char.IsDigit(words[0][0]);
            Require(isKind, line, $"ボスの後に書けるのは「文字 {NextPhaseWord}」か攻撃: {words[0]}。使える攻撃: {string.Join(", ", Enum.GetNames(typeof(BossAttackKind)))}");
            Require(words.Length > 1, line, "攻撃の後に、繰り返す間隔を書く");
            var interval = ParseNumber(words[1], 0.05, 60, line);
            var rest = words[2..];
            switch (kind)
            {
                case BossAttackKind.Wall:
                    Require(rest.Length > 0, line, "壁の形を1つ以上書く");
                    foreach (var slots in rest)
                    {
                        ParseWall(slots, line);
                    }

                    return new BossAttack(kind, interval, rest.Length, rest);
                case BossAttackKind.Spike:
                    Require(rest.Length == 1, line, "落とす文字を1つにつなげて書く");
                    return new BossAttack(kind, interval, 1, new[] { ParseLetters(rest[0], line) });
                case BossAttackKind.Heads:
                    Require(rest.Length == 0, line, "heads には間隔だけを書く");
                    return new BossAttack(kind, interval, 1);
                default:
                    Require(rest.Length == 1, line, "間隔の後に、弾の数(雨では隙間の幅)を書く");
                    var amount = kind == BossAttackKind.Rain ? ParseNumber(rest[0], MinRainGap, WallSlots * WallSpacing, line) : ParseNumber(rest[0], 1, 60, line);
                    Require(kind == BossAttackKind.Rain || amount == Math.Floor(amount), line, $"弾の数は整数にする: {rest[0]}");
                    return new BossAttack(kind, interval, amount);
            }
        }

        private static string ParseLetters(string word, int line)
        {
            var unknown = word.Where(letter => !MorseCode.TryGet(letter, out _)).ToArray();
            Require(unknown.Length == 0, line, $"符号表にない文字: {new string(unknown)}。使える文字: {MorseCode.Letters}");
            return word;
        }

        private static float ParseNumber(string word, double min, double max, int line)
        {
            Require(TryParse(word, out var value) && value >= min && value <= max, line, $"{min}から{max}の数にする: {word}");
            return (float)value;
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
