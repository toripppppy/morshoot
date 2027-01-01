using System;
using System.Collections.Generic;
using System.Linq;
using Morshoot.Core;
using Morshoot.Game;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Morshoot.Tests
{
    public class StageScriptTests
    {
        private const string FirstLetters = "ETIANMSO";
        private const int StageCount = 10;

        private static readonly string[] _newLetters = { FirstLetters, "DKRU", "FGHLW", "BCPVY", "JQXZ", "", "", "", "", "" };

        [Test]
        public void 行ごとに出現を読みコメントと空行は飛ばす()
        {
            var spawns = StageScript.Parse("# 説明\n\n1.5 E straight 0.25 # 最初\r\n3 T WEAVE 1\n").Spawns;

            Assert.That(spawns.Count, Is.EqualTo(2));
            Assert.That(spawns[0], Is.EqualTo(new EnemySpawn(1.5, 'E', EnemyMotion.Straight, 0.25f, 0)));
            Assert.That(spawns[1], Is.EqualTo(new EnemySpawn(3, 'T', EnemyMotion.Weave, 1, 0)));
        }

        [Test]
        public void 単語は同時に出て中心から左右に並ぶ()
        {
            var spawns = StageScript.Parse("2 SOS straight 0.5\n2 TE straight 0.5").Spawns;

            Assert.That(new string(spawns.Select(s => s.Letter).ToArray()), Is.EqualTo("SOSTE"));
            Assert.That(spawns.Select(s => s.Time), Is.All.EqualTo(2));
            const float gap = StageScript.FormationSpacing;
            Assert.That(spawns.Select(s => s.Offset), Is.EqualTo(new[] { -gap, 0, gap, -gap / 2, gap / 2 }).Within(0.0001f));
        }

        [Test]
        public void 隣に文字が並ぶのは単語の隊列だけ()
        {
            var spawns = StageScript.Parse("1 E straight 0.5\n2 SOS straight 0.5\n3 TITAN boss").Spawns;

            Assert.That(spawns.Select(s => s.IsInFormation), Is.EqualTo(new[] { false, true, true, true }));
        }

        [Test]
        public void 囲んだ文字はまとめて1つの単語になる()
        {
            var spawns = StageScript.Parse("1 [JAZZ] weave 0.5\n2 SO straight 0.5\n3 E straight 0.5").Spawns;

            Assert.That(spawns.Select(s => s.Letter), Is.EqualTo("JAZZSOE"));
            Assert.That(spawns.Take(4).Select(s => s.Word), Is.All.EqualTo("JAZZ"));
            Assert.That(spawns.Skip(4).Select(s => s.Word), Is.All.Null);
            Assert.That(spawns.Take(4).Select(s => s.Offset), Is.EqualTo(Enumerable.Range(0, 4).Select(i => StageScript.FormationOffset(i, 4))));
            Assert.That(spawns.Take(4).Select(s => s.IsInFormation), Is.All.True);
        }

        [TestCase("[JAZZ straight 0.5")]
        [TestCase("JAZZ] straight 0.5")]
        [TestCase("[] straight 0.5")]
        [TestCase("[J] straight 0.5")]
        [TestCase("[J1] straight 0.5")]
        [TestCase("[JAZZ] shooter 0.5")]
        [TestCase("[JAZZ] boss")]
        public void 単語の書き方の誤りは行番号で知らせる(string text)
        {
            Assert.That(() => StageScript.Parse("1 E straight 0.5\n2 " + text), Throws.TypeOf<FormatException>().With.Message.Contains("2行目"));
        }

        [Test]
        public void ステージで横に並ぶ文字はどれも単語としてまとまっている()
        {
            for (var number = 1; number <= StageCount; number++)
            {
                var rows = Stage(number).Spawns.Where(s => s.IsInFormation && !s.IsWall).ToArray();
                Assert.That(rows, Is.Not.Empty, $"STAGE {number}");
                Assert.That(rows.Select(s => s.Word), Is.All.Not.Null, $"STAGE {number}");
            }
        }

        [Test]
        public void 壁は横幅いっぱいを8つに分けて並び空きには出ない()
        {
            var spawns = StageScript.Parse("1 **W**___ wall\n2 *******X wall").Spawns;

            Assert.That(spawns.Select(s => s.Letter), Is.EqualTo("WX"));
            Assert.That(spawns.Select(s => s.Wall), Is.EqualTo(new[] { "**W**___", "*******X" }));
            Assert.That(spawns.All(s => s.Motion == EnemyMotion.Straight && s.IsWall && !s.IsInFormation && s.Word == null), Is.True);
            Assert.That(spawns.Select(s => s.Offset), Is.EqualTo(new[] { -1.5f, 3.5f }.Select(i => i * StageScript.WallSpacing)).Within(0.0001f));
            Assert.That(StageScript.WallSlots * StageScript.WallSpacing, Is.EqualTo(9), "横幅いっぱいにならない");
            Assert.That(StageScript.Parse("1 [TEA] straight 0.5").Spawns.Select(s => s.IsWall), Is.All.False);
        }

        [TestCase("***X*** wall")]
        [TestCase("****X**** wall")]
        [TestCase("******** wall")]
        [TestCase("***XX*** wall")]
        [TestCase("**_X**** wall")]
        [TestCase("***1**** wall")]
        [TestCase("****X*** wall 0.5")]
        [TestCase("****X*** straight 0.5")]
        [TestCase("NNNNNNN wall")]
        [TestCase("NNNNNNNNN wall")]
        [TestCase("________ wall")]
        [TestCase("NNNN1NNN wall")]
        [TestCase("NNNNNNNN wall 0.5")]
        [TestCase("NNN_ straight 0.5")]
        public void 壁の書き方の誤りは行番号で知らせる(string text)
        {
            Assert.That(() => StageScript.Parse("1 E straight 0.5\n2 " + text), Throws.TypeOf<FormatException>().With.Message.Contains("2行目"));
        }

        [Test]
        public void 出る文字にはボスの文字も入り重複しない()
        {
            Assert.That(StageScript.Parse("1 E straight 0.5\n2 SOS straight 0.5\n3 TITAN boss").Letters, Is.EquivalentTo("ESOTIAN"));
            Assert.That(StageScript.Parse("1 E straight 0.5").Letters, Is.EqualTo("E"));
        }

        [Test]
        public void 激しさの倍率を出現より前に書け省くと1倍になる()
        {
            var pace = StageScript.Parse("speed 1.5 # 速い\nshotspeed 2\nshotinterval 0.5\n1 E straight 0.5").Pace;
            Assert.That((pace.EnemySpeed, pace.ShotSpeed, pace.ShotInterval), Is.EqualTo((1.5f, 2f, 0.5f)));

            Assert.That(StageScript.Parse("speed 1.5\n1 E straight 0.5").Pace.ShotSpeed, Is.EqualTo(1));
            Assert.That(StageScript.Parse("").Pace, Is.EqualTo(StagePace.Normal));
        }

        [TestCase("1 E straight 0.5\nspeed 2", 2)]
        [TestCase("speed 2\nspeed 2", 2)]
        [TestCase("speed", 1)]
        [TestCase("speed 0", 1)]
        [TestCase("shotspeed -1", 1)]
        [TestCase("shotinterval x", 1)]
        [TestCase("shotinterval 1 2", 1)]
        public void 倍率の書き方の誤りは行番号で知らせる(string text, int line)
        {
            Assert.That(() => StageScript.Parse(text), Throws.TypeOf<FormatException>().With.Message.Contains($"{line}行目"));
        }

        [TestCase(5, 1.2f)]
        [TestCase(6, 1f)]
        [TestCase(7, 0.4f)]
        public void 長い単語のボスは領域からはみ出さない幅だけ揺れる(int letters, float width)
        {
            var tuning = AssetDatabase.LoadAssetAtPath<GameTuning>("Assets/Settings/GameTuning.asset");
            Assert.That(Boss.SwayWidth(letters, tuning), Is.EqualTo(width).Within(0.001f));
        }

        [Test]
        public void 一覧から前のステージまでに出た文字が分かる()
        {
            var stages = ScriptableObject.CreateInstance<StageList>();
            try
            {
                var data = new SerializedObject(stages);
                var list = data.FindProperty("_stages");
                var texts = new[] { "1 E straight 0.5\n2 T boss", "1 A straight 0.5\n2 TEN boss", "1 K straight 0.5" };
                list.arraySize = texts.Length;
                for (var i = 0; i < texts.Length; i++)
                {
                    list.GetArrayElementAtIndex(i).objectReferenceValue = new TextAsset(texts[i]);
                }

                data.ApplyModifiedPropertiesWithoutUndo();

                Assert.That(stages.Count, Is.EqualTo(3));
                Assert.That(stages.Load(2).Letters, Is.EqualTo("K"));
                Assert.That(stages.LettersBefore(0), Is.Empty);
                Assert.That(stages.LettersBefore(2), Is.EquivalentTo("ETAN"));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(stages);
            }
        }

        // 弾幕を作り終えたステージの数
        private const int OverloadStages = 10;

        private const string Base = "speed 1.5\nshotspeed 1.1\nshotinterval 0.9\n1 E straight 0.5\n2 T shooter 1\n3 TITAN boss circle\nfan 2 3\nNATION next reverse\nrain 2 3";

        [Test]
        public void 弾幕だけを替え敵の出方とボスの並びは変えない()
        {
            var old = StageScript.Parse(Base);
            var script = old.WithBarrage("# 説明\nshotspeed 2\nshooter ring 1.4 12 # 射手\nshooter fan 1.2 5\nenemy fan 2 1\n\nTITAN\n  fan 0.8 5\n  ring 1 20\nNATION\n  wall 4 ****X***");
            Assert.That(script.Spawns, Is.EqualTo(old.Spawns));
            Assert.That(script.Pace, Is.EqualTo(new StagePace(1.5f, 2, 0.9f)));
            Assert.That(script.ShooterAttacks.Select(a => (a.Kind, a.Interval, a.Amount)), Is.EqualTo(new[] { (BossAttackKind.Ring, 1.4f, 12f), (BossAttackKind.Fan, 1.2f, 5f) }));
            Assert.That(script.EnemyAttacks.Select(a => (a.Kind, a.Interval, a.Amount)), Is.EqualTo(new[] { (BossAttackKind.Fan, 2f, 1f) }));
            var phases = script.Boss.Value.Phases;
            Assert.That(phases.Select(p => (p.Letters, p.IsCircle, p.IsReversed)), Is.EqualTo(old.Boss.Value.Phases.Select(p => (p.Letters, p.IsCircle, p.IsReversed))));
            Assert.That(phases[0].Attacks.Select(a => a.Kind), Is.EqualTo(new[] { BossAttackKind.Fan, BossAttackKind.Ring }));
            Assert.That(phases[1].Attacks.Single().Letters, Is.EqualTo(new[] { "****X***" }));
            Assert.That(old.WithBarrage("TITAN\nfan 1 1\nNATION\nfan 1 1").Pace, Is.EqualTo(old.Pace), "省いた弾の速さが変わった");
            Assert.That(old.ShooterAttacks.Concat(old.EnemyAttacks), Is.Empty);
        }

        [TestCase("shooter rain 1 2\nTITAN\nfan 1 1\nNATION\nfan 1 1", 1)]
        [TestCase("enemy snake 1 2\nTITAN\nfan 1 1\nNATION\nfan 1 1", 1)]
        [TestCase("speed 2\nTITAN\nfan 1 1\nNATION\nfan 1 1", 1)]
        [TestCase("NATION\nfan 1 1\nTITAN\nfan 1 1", 1)]
        [TestCase("TITAN\nNATION\nfan 1 1", 2)]
        [TestCase("TITAN\nfan 1 1\nshooter fan 1 1\nNATION\nfan 1 1", 3)]
        [TestCase("TITAN\nfan 1 1", 2)]
        [TestCase("TITAN\nfan 1 1\nNATION\nfan 1 1\nTITAN\nfan 1 1", 5)]
        public void 弾幕の書き方の誤りは行番号で分かる(string text, int line)
        {
            Assert.That(() => StageScript.Parse(Base).WithBarrage(text), Throws.TypeOf<FormatException>().With.Message.Contains($"{line}行目"));
        }

        [Test]
        public void OVERLOADはほかのモードと敵も理論値も同じで弾幕だけが違う()
        {
            var stages = AssetDatabase.LoadAssetAtPath<StageList>("Assets/Settings/StageList.asset");
            var tuning = AssetDatabase.LoadAssetAtPath<GameTuning>("Assets/Settings/GameTuning.asset");
            for (var i = 0; i < OverloadStages; i++)
            {
                var (usual, overload) = (stages.Load(i, GameMode.Operator), stages.Load(i, GameMode.Overload));
                Assert.That(usual.ShooterAttacks.Concat(usual.EnemyAttacks), Is.Empty, $"STAGE {i + 1}");
                Assert.That(overload.ShooterAttacks, Is.Not.Empty, $"STAGE {i + 1}");
                Assert.That(overload.EnemyAttacks, Is.Not.Empty, $"STAGE {i + 1}");
                Assert.That(overload.Spawns, Is.EqualTo(usual.Spawns), $"STAGE {i + 1}");
                Assert.That(overload.Boss.Value.Letters, Is.EqualTo(usual.Boss.Value.Letters), $"STAGE {i + 1}");
                Assert.That(overload.BestScore(tuning.ScoreRules), Is.EqualTo(usual.BestScore(tuning.ScoreRules)), $"STAGE {i + 1}");
                Assert.That(overload.Boss.Value.Phases.Select(p => p.Attacks), Is.Not.EqualTo(usual.Boss.Value.Phases.Select(p => p.Attacks)), $"STAGE {i + 1}");
                Assert.That(StageScript.Parse(AssetDatabase.LoadAssetAtPath<TextAsset>($"Assets/Settings/Stage{i + 1}.txt").text)
                    .WithBarrage(AssetDatabase.LoadAssetAtPath<TextAsset>($"Assets/Settings/Overload{i + 1}.txt").text).Boss.Value.Phases.Select(p => p.Attacks.Count),
                    Is.EqualTo(overload.Boss.Value.Phases.Select(p => p.Attacks.Count)), $"STAGE {i + 1} の並びが違う");
            }
        }

        [Test]
        public void 最後の行にボスを書ける()
        {
            var script = StageScript.Parse("1 E straight 0.5\n2 TITAN boss\n# 終わり");

            var boss = script.Boss.Value;
            Assert.That(boss.Time, Is.EqualTo(2));
            Assert.That(boss.Phases.Select(phase => phase.Letters), Is.EqualTo(new[] { "TITAN" }));
            Assert.That(script.Spawns.Count, Is.EqualTo(1));
            Assert.That(StageScript.Parse("1 E straight 0.5").Boss, Is.Null);
            Assert.That(() => StageScript.Parse("2 TITAN boss\n3 E straight 0.5"), Throws.TypeOf<FormatException>().With.Message.Contains("2行目"));
        }

        [TestCase(1, 0)]
        [TestCase(7, 0)]
        [TestCase(8, 1.8f)]
        public void もとの領域に収まらない単語のときだけ決めた幅で揺れられるまで広げる(int letters, float extra)
        {
            var tuning = ScriptableObject.CreateInstance<GameTuning>();
            try
            {
                Assert.That(Boss.Widening(letters, tuning), Is.EqualTo(extra).Within(0.001f));
                tuning.Widening = Boss.Widening(letters, tuning);
                Assert.That(Boss.Widening(letters, tuning), Is.EqualTo(extra).Within(0.001f), "広げた後に計算しても変わらない");
                Assert.That(extra == 0 || Mathf.Abs(Boss.SwayWidth(letters, tuning) - tuning.BossWideSwayWidth) < 0.001f, Is.True);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(tuning);
            }
        }

        [TestCase("MORSHOOT")]
        [TestCase("PHOENIX")]
        public void ボスの単語は8文字まで書ける(string word)
        {
            Assert.That(StageScript.Parse($"0 {word} boss\n{word} next").Boss.Value.Phases, Has.Count.EqualTo(2));
        }

        [Test]
        public void ボスの後に次の段階の単語を続けて書ける()
        {
            var boss = StageScript.Parse("1 E straight 0.5\n2 GOLEM boss\n  GARAGE next # 2段階目\nSTORAGE next").Boss.Value;
            Assert.That(boss.Phases.Select(phase => phase.Letters), Is.EqualTo(new[] { "GOLEM", "GARAGE", "STORAGE" }));
            Assert.That(boss.Letters, Is.EqualTo("GOLEMGARAGESTORAGE"));
        }

        [TestCase("2 GOLEM boss\n3 GARAGE boss")]
        [TestCase("2 GOLEM boss\n3 E straight 0.5")]
        [TestCase("2 GOLEM boss\nGARAGE")]
        [TestCase("2 GOLEM boss\nGARAG5 next")]
        [TestCase("2 GOLEM boss\nGARAGEGAR next")]
        [TestCase("1 E straight 0.5\nGARAGE next")]
        public void 次の段階の書き方の誤りは行番号で知らせる(string text)
        {
            Assert.That(() => StageScript.Parse(text), Throws.TypeOf<FormatException>().With.Message.Contains("2行目"));
        }

        [Test]
        public void 段階ごとに並びと打つ順と攻撃を書ける()
        {
            var phases = StageScript.Parse("2 GOLEM boss circle\nfan 2.5 3\nwall 4 ****X*** *A**____\nGARAGE next reverse\nrain 2 2.4\nspike 3 SOS\nheads 1.5\nTI next").Boss.Value.Phases;
            Assert.That(phases.Select(phase => (phase.Letters, phase.IsCircle, phase.IsReversed)), Is.EqualTo(new[] { ("GOLEM", true, false), ("GARAGE", false, true), ("TI", false, false) }));
            Assert.That(phases[0].Attacks.Select(attack => (attack.Kind, attack.Interval)), Is.EqualTo(new[] { (BossAttackKind.Fan, 2.5f), (BossAttackKind.Wall, 4f) }));
            Assert.That(phases[0].Attacks[0].Amount, Is.EqualTo(3));
            Assert.That(phases[0].Attacks[1].Letters, Is.EqualTo(new[] { "****X***", "*A**____" }));
            Assert.That(phases[1].Attacks.Select(attack => (attack.Kind, attack.Interval)), Is.EqualTo(new[] { (BossAttackKind.Rain, 2f), (BossAttackKind.Spike, 3f), (BossAttackKind.Heads, 1.5f) }));
            Assert.That(phases[1].Attacks[0].Amount, Is.EqualTo(2.4f));
            Assert.That(phases[1].Attacks[1].Letters, Is.EqualTo(new[] { "SOS" }));
            Assert.That(phases[2].Attacks, Is.Empty);
        }

        [TestCase("laser 2 3")]
        [TestCase("1 2 3")]
        [TestCase("fan")]
        [TestCase("fan 2")]
        [TestCase("fan 0 3")]
        [TestCase("fan 2 0")]
        [TestCase("fan 2 2.5")]
        [TestCase("fan 2 3 4")]
        [TestCase("rain 2 1.4")]
        [TestCase("rain 2 9.1")]
        [TestCase("heads 2 3")]
        [TestCase("wall 4")]
        [TestCase("wall 4 ***X***")]
        [TestCase("wall 4 ***XX***")]
        [TestCase("spike 3")]
        [TestCase("spike 3 5")]
        [TestCase("GARAGE next spin")]
        public void 攻撃の書き方の誤りは行番号で知らせる(string line)
        {
            Assert.That(() => StageScript.Parse("2 GOLEM boss\n" + line), Throws.TypeOf<FormatException>().With.Message.Contains("2行目"));
        }

        [Test]
        public void ボスが出す壁は続けて出ても1枚ずつ打てる間隔が空く()
        {
            var walls = 0;
            for (var number = 1; number <= StageCount; number++)
            {
                foreach (var attack in Stage(number).Boss.Value.Phases.SelectMany(phase => phase.Attacks).Where(attack => attack.Kind == BossAttackKind.Wall))
                {
                    walls++;
                    var longest = attack.Letters.Max(slots => MorseCode.Notation(slots.Single(char.IsLetter)).Length);
                    Assert.That(attack.Interval, Is.GreaterThan((0.35 * longest) + 0.5), $"STAGE {number} の壁");
                }
            }

            Assert.That(walls, Is.GreaterThan(0));
        }

        [Test]
        public void OVERLOADのボスが出す壁と文字も練習した文字だけで打てる間隔が空く()
        {
            var stages = AssetDatabase.LoadAssetAtPath<StageList>("Assets/Settings/StageList.asset");
            var walls = 0;
            for (var i = 0; i < OverloadStages; i++)
            {
                var script = stages.Load(i, GameMode.Overload);
                var practiced = script.Spawns.Select(s => s.Letter).Union(stages.LettersBefore(i)).ToArray();
                foreach (var attack in script.Boss.Value.Phases.SelectMany(phase => phase.Attacks).Where(attack => attack.Letters != null))
                {
                    var letters = string.Concat(attack.Letters).Where(char.IsLetter).ToArray();
                    Assert.That(letters, Is.SubsetOf(practiced), $"STAGE {i + 1}");
                    Assert.That(attack.Interval, Is.GreaterThan((0.35 * letters.Max(letter => MorseCode.Notation(letter).Length)) + 0.5), $"STAGE {i + 1}");
                    walls++;
                }
            }

            Assert.That(walls, Is.GreaterThan(0));
        }

        [TestCase("GOLEM", "GARAGE", new[] { 0, -1, -1, -1, -1, 3 })]
        [TestCase("GARAGE", "STORAGE", new[] { -1, -1, -1, 2, 1, 0, 5 })]
        [TestCase("TITAN", "NATION", new[] { 4, 3, 0, 1, -1, -1 })]
        [TestCase("AB", "CD", new[] { -1, -1 })]
        public void 次の単語へは同じ文字をある数だけ左から順に引き継ぐ(string from, string to, int[] expected)
        {
            Assert.That(BossPhase.Carry(from, to), Is.EqualTo(expected));
        }

        [Test]
        public void ステージの最後はTITANで揺れても領域に収まる()
        {
            var tuning = AssetDatabase.LoadAssetAtPath<GameTuning>("Assets/Settings/GameTuning.asset");
            var boss = Stage().Boss.Value;

            Assert.That(boss.Time, Is.EqualTo(135));
            Assert.That(boss.Phases.Select(phase => phase.Letters), Is.EqualTo(new[] { "TITAN", "NATION" }));
            foreach (var letters in boss.Phases.Select(phase => phase.Letters.Length))
            {
                var reach = StageScript.FormationOffset(letters - 1, letters) + 0.5f + Boss.SwayWidth(letters, tuning);
                Assert.That(reach, Is.LessThanOrEqualTo(tuning.Field.xMax));
            }
        }

        [TestCase("1 E boss 0.5")]
        [TestCase("1 TI5 boss")]
        [TestCase("0.5 E boss")]
        [TestCase("1 E straight")]
        [TestCase("1 E straight 0.5 0.5")]
        [TestCase("-1 E straight 0.5")]
        [TestCase("NaN E straight 0.5")]
        [TestCase("1 5 straight 0.5")]
        [TestCase("1 e straight 0.5")]
        [TestCase("1 E zigzag 0.5")]
        [TestCase("1 E 1 0.5")]
        [TestCase("1 E straight 1.1")]
        [TestCase("1 E straight -0.1")]
        [TestCase("1 E straight 中央")]
        [TestCase("0.5 E straight 0.5")]
        public void 書き方の誤りは行番号を付けて伝える(string line)
        {
            Assert.That(() => StageScript.Parse("1 E straight 0.5\n" + line), Throws.TypeOf<FormatException>().With.Message.Contains("2行目"));
        }

        [TestCase(0, 30, "ET")]
        [TestCase(30, 65, "ETIAN")]
        [TestCase(65, 100, "ETIANMSO")]
        [TestCase(100, 135, "ETIANMSO")]
        public void ステージの区間ごとに決めた文字がすべて出る(double start, double end, string letters)
        {
            var spawns = Stage().Spawns.Where(s => s.Time >= start && s.Time < end).ToArray();

            Assert.That(spawns.Select(s => s.Letter).Distinct(), Is.SubsetOf(letters));
            var appeared = Stage().Spawns.Where(s => s.Time < end).Select(s => s.Letter).Distinct();
            Assert.That(appeared, Is.EquivalentTo(letters));
        }

        [Test]
        public void 最初の区間は直進だけでその後は蛇行も出る()
        {
            var spawns = Stage().Spawns;

            Assert.That(spawns.Where(s => s.Time < 30).Select(s => s.Motion), Is.All.EqualTo(EnemyMotion.Straight));
            Assert.That(spawns.Where(s => s.Time >= 30 && s.Time < 65).Select(s => s.Motion), Does.Contain(EnemyMotion.Weave));
            Assert.That(spawns[^1].Time, Is.LessThan(135));
        }

        [Test]
        public void 射手は3つ目の区間の最後から出る()
        {
            var spawns = Stage().Spawns;

            Assert.That(spawns.Last(s => s.Time < 100).Motion, Is.EqualTo(EnemyMotion.Shooter));
            Assert.That(spawns.Count(s => s.Time < 100 && s.Motion == EnemyMotion.Shooter), Is.EqualTo(1));
            Assert.That(spawns.Where(s => s.Time >= 100).Select(s => s.Motion), Does.Contain(EnemyMotion.Shooter));
        }

        [Test]
        public void 新しい文字は直進で単独で出る()
        {
            for (var number = 1; number <= StageCount; number++)
            {
                var spawns = Stage(number).Spawns;
                foreach (var letter in _newLetters[number - 1])
                {
                    var first = spawns.First(s => s.Letter == letter);
                    Assert.That(first.Motion, Is.EqualTo(EnemyMotion.Straight), $"STAGE {number} の {letter}");
                    Assert.That(first.IsInFormation, Is.False, $"STAGE {number} の {letter}");
                    Assert.That(spawns.Count(s => Math.Abs(s.Time - first.Time) < 3), Is.EqualTo(1), $"STAGE {number} の {letter} の前後3秒に、ほかの敵が出る");
                }
            }
        }

        [Test]
        public void ステージごとに決めた新しい文字が出て5までに26文字が揃う()
        {
            var known = "";
            for (var number = 1; number <= StageCount; number++)
            {
                var letters = Stage(number).Letters.ToArray();
                Assert.That(letters.Except(known), Is.EquivalentTo(_newLetters[number - 1]), $"STAGE {number}");
                known += _newLetters[number - 1];

                // ボスは、それまでの敵で練習した文字だけでできている
                var practiced = Stage(number).Spawns.Select(s => s.Letter).Union(known.Except(_newLetters[number - 1]));
                var boss = Stage(number).Boss.Value;
                Assert.That(boss.Letters.Distinct(), Is.SubsetOf(practiced), $"STAGE {number} のボス");
                var summoned = boss.Phases.SelectMany(phase => phase.Attacks).SelectMany(attack => attack.Letters ?? new string[0]);
                Assert.That(string.Concat(summoned).Where(char.IsLetter).Distinct(), Is.SubsetOf(practiced), $"STAGE {number} のボスが出す壁と文字");
                if (number >= 5)
                {
                    Assert.That(known, Is.EquivalentTo(MorseCode.Letters));
                }

                if (number >= 6)
                {
                    Assert.That(Stage(number).Spawns.Select(s => s.Letter).Distinct(), Is.EquivalentTo(MorseCode.Letters), $"STAGE {number} は全26文字の混成");
                }
            }
        }

        [Test]
        public void ステージが進むほど難しくなる()
        {
            var bosses = new[]
            {
                "TITAN NATION", "STORM MONSTER", "GOLEM GARAGE STORAGE", "VIPER VAMPIRE", "BLITZ BLAZE",
                "HYDRA DRAGON", "CYCLE CYCLONE", "PROXY PARADOX", "GLYPH SPHINX PHARAOH", "PHOENIX ASHES MORSHOOT",
            };
            var paces = new[]
            {
                new StagePace(1, 1, 1), new StagePace(1, 1, 1), new StagePace(1.05f, 1, 0.95f), new StagePace(1.1f, 1.05f, 0.95f), new StagePace(1.15f, 1.1f, 0.9f),
                new StagePace(1.25f, 1.15f, 0.85f), new StagePace(1.35f, 1.2f, 0.8f), new StagePace(1.45f, 1.25f, 0.75f), new StagePace(1.55f, 1.35f, 0.65f), new StagePace(1.7f, 1.5f, 0.6f),
            };
            var lastDemand = 0.0;
            var lastBoss = 0;
            for (var number = 1; number <= StageCount; number++)
            {
                var stage = Stage(number);
                var boss = stage.Boss.Value;
                Assert.That(string.Join(" ", boss.Phases.Select(phase => phase.Letters)), Is.EqualTo(bosses[number - 1]));
                Assert.That(stage.Pace, Is.EqualTo(paces[number - 1]), $"STAGE {number} の倍率");

                // 1秒あたりに求める打数。壁も含めて、すべて倒すとみなす
                var demand = stage.Spawns.Sum(Strokes) / boss.Time;
                Assert.That(demand, Is.GreaterThan(lastDemand * 1.05), $"STAGE {number} の忙しさ");
                var strokes = boss.Phases[0].Letters.Sum(letter => MorseCode.Notation(letter).Length);
                Assert.That(strokes, Is.GreaterThan(lastBoss), $"STAGE {number} のボスの最初の単語の打数");
                (lastDemand, lastBoss) = (demand, strokes);
                if (number > 1)
                {
                    Assert.That(boss.Time, Is.InRange(100, 130), $"STAGE {number} の長さ");
                }
            }
        }

        /// <summary>何列まで重なるか。0なら、一部の壁だけ</summary>
        [Test]
        public void 壁は決めたステージから加わり重なる列が増える()
        {
            var most = new[] { 0, 0, 1, 1, 2, 2, 3, 3, 4 };
            Assert.That(Blocks(Stage(1)), Is.Empty);
            for (var number = 2; number <= StageCount; number++)
            {
                var blocks = Blocks(Stage(number));
                Assert.That(blocks.Count, Is.InRange(2, 4), $"STAGE {number} の回数");
                var layers = blocks.Select(rows => rows.All(IsFull) ? rows.Count : 0);
                Assert.That(layers.Max(), Is.EqualTo(most[number - 2]), $"STAGE {number}");
            }
        }

        [Test]
        public void 壁の文字はそれまでに練習している()
        {
            var known = "";
            for (var number = 1; number <= StageCount; number++)
            {
                var stage = Stage(number);
                foreach (var wall in stage.Spawns.Where(s => s.IsWall))
                {
                    var practiced = known.Contains(wall.Letter) || stage.Spawns.Any(s => !s.IsWall && s.Letter == wall.Letter && s.Time <= wall.Time - 3);
                    Assert.That(practiced, Is.True, $"STAGE {number} の{wall.Time}秒の {wall.Letter}");
                }

                known += _newLetters[number - 1];
            }
        }

        /// <summary>1打0.35秒と、狙いを合わせる0.5秒で、どの壁も自機の高さに届くまでに壊せる。</summary>
        [Test]
        public void 全面の壁は届くまでに打てる時間があり射手と一緒に出ない()
        {
            var tuning = AssetDatabase.LoadAssetAtPath<GameTuning>("Assets/Settings/GameTuning.asset");
            const float playerY = -4;
            for (var number = 2; number <= StageCount; number++)
            {
                var stage = Stage(number);
                var speed = tuning.EnemySpeed * stage.Pace.EnemySpeed;
                var fall = tuning.EntranceTime + ((tuning.Field.yMax - Enemy.HalfHeight - playerY - Enemy.HalfHeight - tuning.HitRadius) / speed);
                var shooterStay = tuning.EntranceTime + ((tuning.Field.yMax - Enemy.HalfHeight - tuning.ShooterStop) / speed) + tuning.ShooterStay;
                foreach (var rows in Blocks(stage))
                {
                    var broken = 0.0;
                    foreach (var row in rows)
                    {
                        var time = row.Time;
                        Assert.That(time, Is.GreaterThanOrEqualTo(broken - 0.001), $"STAGE {number} の{time}秒の壁は、前の列との間が短い");
                        broken = time + (Strokes(row) * 0.35) + 0.5;
                        Assert.That(broken, Is.LessThan(time + fall), $"STAGE {number} の{time}秒の壁は打ち終わらない");
                    }

                    var (first, last) = (rows[0].Time, rows[^1].Time);
                    var together = stage.Spawns.Where(s => s.Motion == EnemyMotion.Shooter && s.Time + shooterStay > first && s.Time < last + fall);
                    Assert.That(together, Is.Empty, $"STAGE {number} の{first}秒の壁");
                }
            }
        }

        [Test]
        public void 射手が2体同時に出るのは8から()
        {
            for (var number = 1; number <= StageCount; number++)
            {
                var pairs = Stage(number).Spawns.Where(s => s.Motion == EnemyMotion.Shooter).GroupBy(s => s.Time).Count(group => group.Count() > 1);
                Assert.That(pairs > 0, Is.EqualTo(number >= 8), $"STAGE {number}");
            }
        }

        [Test]
        public void 一覧にはSTAGE1から10までの出現表が順に並ぶ()
        {
            var stages = AssetDatabase.LoadAssetAtPath<StageList>("Assets/Settings/StageList.asset");
            Assert.That(stages.Count, Is.EqualTo(StageCount));
            for (var number = 1; number <= StageCount; number++)
            {
                Assert.That(stages.Load(number - 1).Boss.Value.Letters, Is.EqualTo(Stage(number).Boss.Value.Letters));
            }
        }

        [Test]
        public void 最初の7体はゆっくり出て8体目からは間隔が詰まる()
        {
            var spawns = Stage().Spawns;
            for (var i = 1; i < 7; i++)
            {
                Assert.That(spawns[i].Time - spawns[i - 1].Time, Is.GreaterThanOrEqualTo(2), $"{spawns[i].Time}秒");
            }

            Assert.That(spawns[7].Time, Is.EqualTo(20));
            var newLetters = FirstLetters.Select(letter => spawns.First(s => s.Letter == letter).Time).ToArray();
            var checkedCount = 0;
            for (var i = 8; i < spawns.Count; i++)
            {
                // 新しい文字と隊列の前後、射手の前は、わざと空けている
                var (last, next) = (spawns[i - 1], spawns[i]);
                if (newLetters.Contains(last.Time) || newLetters.Contains(next.Time)
                    || last.Offset != 0 || next.Offset != 0 || next.Motion == EnemyMotion.Shooter)
                {
                    continue;
                }

                Assert.That(next.Time - last.Time, Is.InRange(0.9, 1.4), $"{next.Time}秒の {next.Letter}");
                checkedCount++;
            }

            Assert.That(checkedCount, Is.GreaterThan(30));
        }

        [Test]
        public void ステージの敵はどれもプレイ領域に収まる()
        {
            var tuning = AssetDatabase.LoadAssetAtPath<GameTuning>("Assets/Settings/GameTuning.asset");
            for (var number = 1; number <= StageCount; number++)
            {
                foreach (var spawn in Stage(number).Spawns)
                {
                    var x = Mathf.Lerp(tuning.Field.xMin + 1, tuning.Field.xMax - 1, spawn.Position) + spawn.Offset;
                    var reach = Mathf.Abs(x) + 0.5f + (spawn.Motion == EnemyMotion.Weave ? tuning.WeaveWidth : 0);
                    Assert.That(reach, Is.LessThanOrEqualTo(tuning.Field.xMax), $"STAGE {number} の{spawn.Time}秒の {spawn.Letter}");
                }
            }
        }

        /// <summary>どの敵も倒さなくても、文字と符号がほかの敵に重ならず読めることを確かめる。</summary>
        [Test]
        public void 敵どうしが重ならず文字と符号を読める()
        {
            var tuning = AssetDatabase.LoadAssetAtPath<GameTuning>("Assets/Settings/GameTuning.asset");
            var overlaps = new SortedSet<string>();
            for (var number = 1; number <= StageCount; number++)
            {
                var stage = Stage(number);
                var spawns = stage.Spawns;
                for (var time = 0.0; time < spawns[^1].Time + 20; time += 0.1)
                {
                    var shown = spawns.Where(s => s.Time <= time)
                        .Select(s => (Spawn: s, At: PositionAt(s, (float)(time - s.Time), tuning, stage.Pace)))
                        .Where(e => e.At.y > tuning.Field.yMin - Enemy.HalfHeight).ToArray();
                    for (var i = 0; i < shown.Length; i++)
                    {
                        for (var j = i + 1; j < shown.Length; j++)
                        {
                            var (one, other) = (shown[i], shown[j]);
                            var gap = one.At - other.At;

                            // 文字は幅0.8、高さ1。符号は文字の中心から0.85下に並ぶ
                            var width = (0.8f + Mathf.Max(CodeWidth(one.Spawn), CodeWidth(other.Spawn))) / 2;
                            var isOver = one.Spawn.IsWall || other.Spawn.IsWall
                                ? Bounds(one.Spawn, one.At).Overlaps(Bounds(other.Spawn, other.At))
                                : Mathf.Abs(gap.x) < width && Mathf.Abs(gap.y) < 0.5f + 1;
                            if (isOver)
                            {
                                overlaps.Add($"STAGE {number}: {one.Spawn.Time}秒の {one.Spawn.Letter} と {other.Spawn.Time}秒の {other.Spawn.Letter}");
                            }
                        }
                    }
                }
            }

            Assert.That(overlaps, Is.Empty);
        }

        /// <summary>符号の幅。短い符号も、O の約1.4はあるとみなす。隊列では、隣と重ならない幅まで縮む。</summary>
        private static float CodeWidth(EnemySpawn spawn)
        {
            var code = MorseCode.Notation(spawn.Letter);
            return spawn.IsInFormation ? 1.4f : Mathf.Max(1.4f, code.Sum(symbol => symbol == '.' ? 0.16f : 0.36f) + ((code.Length - 1) * 0.16f));
        }

        /// <summary>文字か壁と、その下の符号を合わせた範囲</summary>
        private static Rect Bounds(EnemySpawn spawn, Vector2 at)
        {
            var code = CodeWidth(spawn) / 2;
            if (!spawn.IsWall)
            {
                return Rect.MinMaxRect(at.x - Mathf.Max(0.4f, code), at.y - 1, at.x + Mathf.Max(0.4f, code), at.y + Enemy.HalfHeight);
            }

            // 壁の符号は窓の幅に収まる
            var window = spawn.Wall.IndexOf(spawn.Letter);
            var left = (spawn.Wall.Length - spawn.Wall.TrimStart('_').Length - window - 0.5f) * StageScript.WallSpacing;
            var right = (spawn.Wall.TrimEnd('_').Length - window - 0.5f) * StageScript.WallSpacing;
            return Rect.MinMaxRect(at.x + left, at.y + Wall.CodeHeight - 0.07f, at.x + right, at.y + Wall.HalfHeight);
        }

        /// <summary>仕様どおりに動いたときの、出現から age 秒後の位置</summary>
        private static Vector2 PositionAt(EnemySpawn spawn, float age, GameTuning tuning, StagePace pace)
        {
            var field = tuning.Field;
            var speed = tuning.EnemySpeed * pace.EnemySpeed;

            // 一瞬で飛び込む分だけ、先に下りている
            var left = 1 - Mathf.Clamp01(age / tuning.EntranceTime);
            var top = field.yMax + Enemy.HalfHeight - ((tuning.EntranceDistance - (speed * tuning.EntranceTime)) * (1 - (left * left)));
            var moving = age;
            if (spawn.Motion == EnemyMotion.Shooter)
            {
                var untilStop = tuning.EntranceTime + ((field.yMax + Enemy.HalfHeight - tuning.EntranceDistance - tuning.ShooterStop) / speed);
                moving = age - Mathf.Clamp(age - untilStop, 0, tuning.ShooterStay);
            }

            var sway = spawn.Motion == EnemyMotion.Weave ? tuning.WeaveWidth * Mathf.Sin(2 * Mathf.PI * age / tuning.WeavePeriod) : 0;
            var x = Mathf.Lerp(field.xMin + 1, field.xMax - 1, spawn.Position) + spawn.Offset + sway;
            return new Vector2(x, top - (speed * moving));
        }

        private static int Strokes(EnemySpawn spawn)
        {
            return MorseCode.Notation(spawn.Letter).Length;
        }

        /// <summary>横幅いっぱいの壁なら true</summary>
        private static bool IsFull(EnemySpawn wall)
        {
            return !wall.Wall.Contains('_');
        }

        /// <summary>続けて下りてくる壁を、1回にまとめる。</summary>
        private static List<List<EnemySpawn>> Blocks(StageScript stage)
        {
            var blocks = new List<List<EnemySpawn>>();
            foreach (var row in stage.Spawns.Where(s => s.IsWall))
            {
                if (blocks.Count == 0 || row.Time - blocks[^1][^1].Time > 4)
                {
                    blocks.Add(new List<EnemySpawn>());
                }

                blocks[^1].Add(row);
            }

            return blocks;
        }

        private static StageScript Stage(int number = 1)
        {
            return StageScript.Parse(AssetDatabase.LoadAssetAtPath<TextAsset>($"Assets/Settings/Stage{number}.txt").text);
        }
    }
}
