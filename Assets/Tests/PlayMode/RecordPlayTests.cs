using System.Collections;
using System.Linq;
using Morshoot.Core;
using Morshoot.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Morshoot.Tests
{
    /// <summary>挑戦の結果が、いつ、どのモードとステージに記録されるかを、実際のシーンで確かめる。</summary>
    public class RecordPlayTests : SteadyInputTestFixture
    {
        private EnemySpawner _spawner;
        private GameSession _session;

        public override void Setup()
        {
            base.Setup();
            SeparateRecords.Clear();
        }

        public override void TearDown()
        {
            Time.timeScale = 1;
            StageChoice.Index = 0;
            StageChoice.ChosenMode = null;
            SeparateRecords.Clear();
            base.TearDown();
        }

        [UnityTest]
        public IEnumerator 結果が決まると遊んだモードとステージに1回だけ記録する([Values] GameMode mode, [Values] bool cleared)
        {
            yield return Play(mode, 3);
            AddPoints();
            var points = Object.FindAnyObjectByType<ScoreKeeper>().Score.Points;
            yield return Finish(cleared);
            yield return Frames(10);

            var entry = RecordStore.Records.Scores(mode, 3).Single();
            Assert.That(entry.Points, Is.EqualTo(points).And.GreaterThan(0));
            Assert.That(entry.IsCleared, Is.EqualTo(cleared));
            Assert.That(RecordStore.Records.Played, Is.EqualTo(new[] { (mode, 3) }));
            Assert.That(PlayerPrefs.GetString(SeparateRecords.Key), Is.Not.Empty, "保存していない");
        }

        [UnityTest]
        public IEnumerator 途中で抜けた挑戦とチュートリアルは記録しない([Values] bool tutorial)
        {
            yield return Play(GameMode.Normal, tutorial ? StageChoice.Tutorial : 0);
            AddPoints();
            if (tutorial)
            {
                _session.CompleteTutorial();
                yield return Frames(4);
                _session.LeaveToTitle();
            }
            else
            {
                _session.LeaveToSelection();
            }

            yield return Frames(4);
            Assert.That(RecordStore.Records.Played, Is.Empty);
        }

        [UnityTest]
        public IEnumerator 勝ちが決まれば結果画面の前に抜けても記録する()
        {
            yield return Play(GameMode.Normal, 0);
            AddPoints();
            _spawner.Begin(StageScript.Parse(""));
            var last = _spawner.Spawn('E', new Vector2(3, 2));
            last.enabled = false;
            yield return Frames(3);
            Assert.That(RecordStore.Records.Played, Is.Empty, "敵が残っているのに記録した");

            // 最後の1打を撃っただけでは決まらず、弾が着くと決まる
            last.Target.Strike(MorseSymbol.Dot);
            yield return Frames(3);
            Assert.That(RecordStore.Records.Played, Is.Empty, "着弾の前に記録した");
            last.Shatter();
            yield return null;
            yield return null;
            Assert.That(_session.IsOver, Is.False, "結果画面が先に出た");
            _session.LeaveToSelection();
            yield return Frames(3);
            Assert.That(RecordStore.Records.IsOpen(GameMode.Normal, 1), Is.True);
            Assert.That(RecordStore.Records.Scores(GameMode.Normal, 0).Count, Is.EqualTo(1));
        }

        private static IEnumerator Frames(int count)
        {
            for (var i = 0; i < count; i++)
            {
                yield return null;
            }
        }

        private static void AddPoints()
        {
            MorseCode.TryGet('E', out var code);
            Object.FindAnyObjectByType<ScoreKeeper>().Score.Record(new Shot(MorseSymbol.Dot, new CodedTarget(code), StrikeResult.Defeated), new ScoreRules(100, 10, 5));
        }

        private IEnumerator Play(GameMode mode, int stage)
        {
            StageChoice.ChosenMode = mode;
            StageChoice.Index = stage;
            yield return SceneManager.LoadSceneAsync("Game");
            yield return Frames(2);
            _spawner = Object.FindAnyObjectByType<EnemySpawner>();
            _session = Object.FindAnyObjectByType<GameSession>();
            foreach (var enemy in _spawner.Enemies)
            {
                Object.Destroy(enemy.gameObject);
            }

            yield return null;
        }

        private IEnumerator Finish(bool cleared)
        {
            if (cleared)
            {
                _spawner.Begin(StageScript.Parse(""));
            }
            else
            {
                var life = Object.FindAnyObjectByType<PlayerBody>().Life;
                for (var i = 0; !life.IsGone; i++)
                {
                    life.TakeHit(Time.time + (i * 100));
                }
            }

            yield return Frames(4);
            if (cleared && StageChoice.Mode != GameMode.Learn)
            {
                // 結果画面を出さずに、ひと呼吸おいて次のステージへ進む
                for (var start = Time.time; StageChoice.Index == 3 && Time.time - start < 5;)
                {
                    yield return null;
                }

                yield return Frames(4);
                Assert.That(StageChoice.Index, Is.EqualTo(4));
                yield break;
            }

            Assert.That(_session.IsOver, Is.True);
            Assert.That(_session.IsCleared, Is.EqualTo(cleared));
        }
    }
}
