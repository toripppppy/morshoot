using System.Linq;
using Morshoot.Core;
using Morshoot.Game;
using NUnit.Framework;
using UnityEngine;

namespace Morshoot.Tests
{
    /// <summary>理論値の計算と、獲得したかの判定、その保存を確かめる。</summary>
    public class PerfectTests
    {
        private const string TemporaryKey = "Records PerfectTests";
        private static readonly ScoreRules _rules = new(100, 10, 5, 2, 1.5);

        [TearDown]
        public void TearDown()
        {
            PlayerPrefs.DeleteKey(TemporaryKey);
            RecordStore.Key = null;
        }

        [Test]
        public void 理論値は敵と単語と壁とボスの得点の合計になる()
        {
            var script = StageScript.Parse("1 E straight 0.5\n2 [AN] straight 0.5\n3 ****X*** wall\n10 TI boss");
            Assert.That(script.EnemyCount, Is.EqualTo(6));

            // E 100、AN 400とボーナス800、X 600、TI 300とボーナス600
            Assert.That(script.BestScore(_rules), Is.EqualTo(2800));
        }

        [Test]
        public void 理論値には途中で上がるコンボの倍率を掛ける()
        {
            var nine = string.Concat(Enumerable.Range(1, 9).Select(time => $"{time} E straight 0.5\n"));

            // E が900、A は1倍で200、N は11体目で2倍の400、ボーナスも2倍で1600
            Assert.That(StageScript.Parse(nine + "20 [AN] straight 0.5").BestScore(_rules), Is.EqualTo(3100));
        }

        [Test]
        public void 倒す順番が違ってもすべてを誤りなしで倒せば獲得になる()
        {
            var script = StageScript.Parse(string.Concat(Enumerable.Range(1, 10).Select(time => $"{time} E straight 0.5\n")) + "11 X straight 0.5");
            var (score, keying) = Play("XEEEEEEEEEE");
            Assert.That(score.Points, Is.LessThan(script.BestScore(_rules)));
            Assert.That(script.IsPerfect(score, keying), Is.True);
        }

        [Test]
        public void 倒し残しか誤入力があれば獲得にならない()
        {
            var script = StageScript.Parse("1 E straight 0.5\n2 E straight 0.5\n3 E straight 0.5");
            var (score, keying) = Play("EE");
            Assert.That(script.IsPerfect(score, keying), Is.False, "倒し残した");

            var longer = StageScript.Parse(string.Concat(Enumerable.Range(1, 12).Select(time => $"{time} E straight 0.5\n")));
            (score, keying) = Play("EEEEEEEEEEEE", mistakeBefore: 5);
            Assert.That(longer.IsPerfect(score, keying), Is.False, "途中で誤った");
        }

        [Test]
        public void 得点が理論値に届いても誤っていれば獲得にならない()
        {
            // コンボが0のうちに誤っても、得点は減らない
            var script = StageScript.Parse("1 E straight 0.5\n2 E straight 0.5\n3 E straight 0.5");
            var (score, keying) = Play("EEE", mistakeBefore: 0);
            Assert.That(score.Points, Is.EqualTo(script.BestScore(_rules)));
            Assert.That(script.IsPerfect(score, keying), Is.False);
        }

        [Test]
        public void ボスの全段階の文字を数えボーナスは最後に全部の打数で1回だけ入る()
        {
            // T 100、I 200、A 200、T 100 とボーナス (1+2+2+1)×100×2
            var script = StageScript.Parse("1 TI boss\nAT next");
            Assert.That(script.EnemyCount, Is.EqualTo(4));
            Assert.That(script.Letters, Is.EquivalentTo("TIA"));
            Assert.That(script.BestScore(_rules), Is.EqualTo(1800));

            var (score, keying) = Play("TI");
            Assert.That(script.IsPerfect(score, keying), Is.False, "最初の段階だけ倒した");
            (score, keying) = Play("TIAT");
            Assert.That(script.IsPerfect(score, keying), Is.True);
        }

        [Test]
        public void 敵のいない出現表では獲得にならない()
        {
            var (score, keying) = Play("E");
            Assert.That(StageScript.Parse("").IsPerfect(score, keying), Is.False);
        }

        [Test]
        public void 獲得したことは保存しても残る()
        {
            RecordStore.Key = TemporaryKey;
            RecordStore.Add(GameMode.Normal, 0, new ScoreEntry(200, true, true));
            RecordStore.Add(GameMode.Normal, 0, new ScoreEntry(100, true));
            RecordStore.Key = TemporaryKey;
            Assert.That(RecordStore.Records.Scores(GameMode.Normal, 0).Select(entry => entry.IsPerfect), Is.EqualTo(new[] { true, false }));
        }

        [Test]
        public void 一点五倍のころの記録は解禁とLEARNの得点だけを残す()
        {
            PlayerPrefs.SetString(TemporaryKey, "{\"version\":1,\"stages\":["
                + "{\"mode\":\"Normal\",\"stage\":1,\"isCleared\":true,\"scores\":[{\"points\":83950,\"isCleared\":true}]},"
                + "{\"mode\":\"Operator\",\"stage\":1,\"isCleared\":true,\"scores\":[{\"points\":500,\"isCleared\":true}]},"
                + "{\"mode\":\"Learn\",\"stage\":10,\"isCleared\":false,\"scores\":[{\"points\":21400,\"isCleared\":false}]}]}");
            RecordStore.Key = TemporaryKey;
            foreach (var mode in new[] { GameMode.Normal, GameMode.Operator })
            {
                Assert.That(RecordStore.Records.Scores(mode, 0), Is.Empty);
                Assert.That(RecordStore.Records.IsOpen(mode, 1), Is.True, "解禁まで消えた");
            }

            Assert.That(RecordStore.Records.Scores(GameMode.Learn, 9).Single().Points, Is.EqualTo(21400));

            // 新しい形式で保存した後は、NORMAL の得点も残る
            RecordStore.Add(GameMode.Normal, 0, new ScoreEntry(300, true));
            RecordStore.Key = TemporaryKey;
            Assert.That(RecordStore.Records.Scores(GameMode.Normal, 0).Single().Points, Is.EqualTo(300));
            Assert.That(RecordStore.Records.Scores(GameMode.Learn, 9).Single().Points, Is.EqualTo(21400));
        }

        /// <summary>文字を順に倒す。mistakeBefore 体目を倒す前に、1回誤る。</summary>
        private static (Score Score, KeyingRecord Keying) Play(string letters, int mistakeBefore = -1)
        {
            var (score, keying) = (new Score(), new KeyingRecord());
            for (var i = 0; i < letters.Length; i++)
            {
                MorseCode.TryGet(letters[i], out var code);
                if (i == mistakeBefore)
                {
                    Record(new Shot(MorseSymbol.Dash, new CodedTarget(code), StrikeResult.Rejected));
                }

                Record(new Shot(code[^1], new CodedTarget(code), StrikeResult.Defeated));
            }

            return (score, keying);

            void Record(Shot shot)
            {
                score.Record(shot, _rules);
                keying.Record(shot);
            }
        }
    }
}
