using System.Linq;
using Morshoot.Core;
using Morshoot.Game;
using NUnit.Framework;
using UnityEngine;

namespace Morshoot.Tests
{
    /// <summary>タイトルの自動の演出の時間割を、画面を動かさずに確かめる。</summary>
    public class TitleTimelineTests
    {
        private const string Word = "MORSHOOT";
        private const float Flight = 0.25f;

        private GameTuning _tuning;
        private TitleTimeline _timeline;

        [SetUp]
        public void SetUp()
        {
            _tuning = ScriptableObject.CreateInstance<GameTuning>();
            _timeline = new TitleTimeline(Word, _tuning, Flight);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_tuning);
        }

        [Test]
        public void 左の文字から順に符号どおりに撃つ()
        {
            for (var i = 0; i < Word.Length; i++)
            {
                var shots = _timeline.Shots.Where(shot => shot.Letter == i).ToArray();
                Assert.That(MorseCode.TryGet(Word[i], out var code), Is.True);
                Assert.That(shots.Select(shot => shot.Symbol), Is.EqualTo(code), $"{i} 番目の {Word[i]}");
                Assert.That(shots.Select(shot => shot.IsLast), Is.EqualTo(Enumerable.Range(1, code.Count).Select(n => n == code.Count)));
            }

            Assert.That(_timeline.Shots.Count, Is.EqualTo(22));
            Assert.That(_timeline.Shots.Select(shot => shot.Letter), Is.Ordered);
            Assert.That(_timeline.Shots.Zip(_timeline.Shots.Skip(1), (a, b) => b.FiredAt - a.FiredAt), Is.All.GreaterThan(0.05f));
        }

        [Test]
        public void 並び終わってから撃ち決めた時間で倒し終え決めた時間で復活する()
        {
            Assert.That(_timeline.Shots[0].FiredAt, Is.GreaterThan(_timeline.FormedAt));
            Assert.That(_timeline.Shots.Select(shot => shot.HitAt - shot.FiredAt), Is.All.EqualTo(Flight).Within(0.001f));
            Assert.That(_timeline.DownAt, Is.EqualTo(_tuning.TitleDefeatTime).Within(0.001f));

            // 次の周で現れ始めるまでの時間
            Assert.That(_timeline.EndsAt + _timeline.AppearsAt - _timeline.DownAt, Is.EqualTo(_tuning.TitleRestTime).Within(0.001f));
        }

        [Test]
        public void 撃つときは狙う文字の真下にいて途中で飛ばない()
        {
            foreach (var shot in _timeline.Shots)
            {
                Assert.That(_timeline.Aim(shot.FiredAt), Is.EqualTo(shot.Letter).Within(0.001f));
            }

            // 1/60秒ごとに見ても、文字の間隔の4分の1より大きくは動かない。次の周にも続く
            const float step = 1 / 60f;
            var last = _timeline.Aim(0);
            for (var time = step; time < _timeline.EndsAt; time += step)
            {
                var now = _timeline.Aim(time);
                Assert.That(Mathf.Abs(now - last), Is.LessThan(0.25f), $"{time:0.00}秒");
                last = now;
            }

            Assert.That(last, Is.EqualTo(_timeline.Aim(0)).Within(0.25f));
        }

        [Test]
        public void 現れる動きは始まりと終わりの時刻に合う()
        {
            Assert.That(_timeline.Formation(_timeline.AppearsAt), Is.Zero);
            Assert.That(_timeline.Formation((_timeline.AppearsAt + _timeline.FormedAt) / 2), Is.EqualTo(0.5f).Within(0.001f));
            Assert.That(_timeline.Formation(_timeline.FormedAt), Is.EqualTo(1));
        }
    }
}
