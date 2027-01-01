using System.Linq;
using Morshoot.Core;
using NUnit.Framework;

namespace Morshoot.Tests
{
    public class PlayRecordsTests
    {
        [Test]
        public void LEARNは最初からすべて選べほかはSTAGE1だけ選べる()
        {
            var records = new PlayRecords();
            var stages = Enumerable.Range(0, 10).ToArray();
            Assert.That(stages.Where(stage => records.IsOpen(GameMode.Learn, stage)), Is.EqualTo(stages));
            Assert.That(stages.Where(stage => records.IsOpen(GameMode.Normal, stage)), Is.EqualTo(new[] { 0 }));
            Assert.That(stages.Where(stage => records.IsOpen(GameMode.Operator, stage)), Is.EqualTo(new[] { 0 }));
        }

        [TestCase(GameMode.Normal, GameMode.Operator)]
        [TestCase(GameMode.Operator, GameMode.Normal)]
        [TestCase(GameMode.Learn, GameMode.Normal)]
        [TestCase(GameMode.Learn, GameMode.Operator)]
        public void クリアすると同じモードの次のステージだけが開く(GameMode mode, GameMode other)
        {
            var records = new PlayRecords();
            records.Add(mode, 0, new ScoreEntry(100, true));
            Assert.That(records.IsOpen(mode, 1), Is.True);
            Assert.That(records.IsOpen(other, 1), Is.False, "ほかのモードまで開いた");
            Assert.That(records.IsOpen(GameMode.Normal, 2) || records.IsOpen(GameMode.Operator, 2), Is.False, "2つ先まで開いた");
        }

        [Test]
        public void OVERLOADはOPERATORのSTAGE10をクリアしたときだけ開く()
        {
            var records = new PlayRecords();
            foreach (var mode in new[] { GameMode.Learn, GameMode.Normal })
            {
                records.Add(mode, 9, new ScoreEntry(100, true));
            }

            records.Add(GameMode.Operator, 8, new ScoreEntry(100, true));
            records.Add(GameMode.Operator, 9, new ScoreEntry(100, false));
            Assert.That(records.IsOpen(GameMode.Overload) || records.IsOpen(GameMode.Overload, 0), Is.False, "早く開いた");
            Assert.That(new[] { GameMode.Learn, GameMode.Normal, GameMode.Operator }.All(records.IsOpen), Is.True);

            records.Add(GameMode.Operator, 9, new ScoreEntry(100, true));
            Assert.That(records.IsOpen(GameMode.Overload), Is.True);
            Assert.That(Enumerable.Range(0, 10).Where(stage => records.IsOpen(GameMode.Overload, stage)), Is.EqualTo(new[] { 0 }));
            records.Add(GameMode.Overload, 0, new ScoreEntry(100, true));
            Assert.That(records.IsOpen(GameMode.Overload, 1), Is.True);
        }

        [Test]
        public void ゲームオーバーでは開かずクリアした後に負けても閉じない()
        {
            var records = new PlayRecords();
            records.Add(GameMode.Normal, 0, new ScoreEntry(100, false));
            Assert.That(records.IsOpen(GameMode.Normal, 1), Is.False);

            records.Add(GameMode.Normal, 0, new ScoreEntry(10, true));
            for (var i = 0; i < PlayRecords.TableSize; i++)
            {
                records.Add(GameMode.Normal, 0, new ScoreEntry(1000, false));
            }

            Assert.That(records.Scores(GameMode.Normal, 0).Any(entry => entry.IsCleared), Is.False);
            Assert.That(records.IsOpen(GameMode.Normal, 1), Is.True, "クリアの記録が順位から落ちて、閉じた");
        }

        [Test]
        public void 得点の高い順に上位5件だけを残し0点は記録しない()
        {
            var records = new PlayRecords();
            foreach (var points in new[] { 300, 0, 100, 600, 200, 500, 400 })
            {
                records.Add(GameMode.Normal, 2, new ScoreEntry(points, false));
            }

            Assert.That(records.Scores(GameMode.Normal, 2).Select(entry => entry.Points), Is.EqualTo(new[] { 600, 500, 400, 300, 200 }));
            Assert.That(records.Scores(GameMode.Normal, 1), Is.Empty, "ほかのステージに入った");
            Assert.That(records.Scores(GameMode.Operator, 2), Is.Empty, "ほかのモードに入った");
        }

        [Test]
        public void 同じ得点なら先の記録を上にし6件目は入らない()
        {
            var records = new PlayRecords();
            records.Add(GameMode.Learn, 0, new ScoreEntry(100, true));
            for (var i = 0; i < PlayRecords.TableSize; i++)
            {
                records.Add(GameMode.Learn, 0, new ScoreEntry(100, false));
            }

            Assert.That(records.Scores(GameMode.Learn, 0).Select(entry => entry.IsCleared), Is.EqualTo(new[] { true, false, false, false, false }));
        }

        [Test]
        public void 点がなくてもクリアは記録する()
        {
            var records = new PlayRecords();
            records.Add(GameMode.Operator, 0, new ScoreEntry(0, true));
            Assert.That(records.Scores(GameMode.Operator, 0), Is.Empty);
            Assert.That(records.IsOpen(GameMode.Operator, 1), Is.True);
        }
    }
}
