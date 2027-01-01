using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Morshoot.Core;
using Morshoot.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Morshoot.Tests
{
    /// <summary>全ステージのボスと自動で戦い、避けずに打つだけでは勝てず、避けながら打てば勝てることを確かめる。</summary>
    public class BossDuelTests : SteadyInputTestFixture
    {
        private const float TimeLimit = 90;

        // 戦いは、わずかな違いで結果が変わる。次の文字を読む時間(秒)を変えて、続けて挑む
        private static readonly double[] _readTimes = { 0.5, 0.4, 0.6 };

        private static readonly double[] _fastReadTimes = { 0.3, 0.25, 0.35, 0.28, 0.32 };

        private bool _won;
        private bool _lost;
        private string _report;

        public override void Setup()
        {
            base.Setup();

            // 戦いが長いため、フレームの数を半分にして速く終える。弾が自機を飛び越えるほど粗くはない
            Time.captureDeltaTime = 1 / 30f;
        }

        public override void TearDown()
        {
            StageChoice.ChosenMode = null;
            base.TearDown();
        }

        [UnityTest]
        public IEnumerator 避けながら打てば三度のうちにどのボスにも勝てる([NUnit.Framework.Range(1, 10)] int stage)
        {
            _won = false;
            for (var i = 0; i < _readTimes.Length && !_won; i++)
            {
                yield return Fight(stage, true, _readTimes[i]);
            }

            Assert.That(_won, Is.True, _report);
        }

        [UnityTest]
        public IEnumerator 避けずに打つだけでは2以降のボスに勝てない([NUnit.Framework.Range(2, 10)] int stage)
        {
            yield return Fight(stage, false, _readTimes[0]);
            Assert.That(_lost, Is.True, _report);
        }

        // クリアできるのはごく一部の人だけにするが、絶対に勝てないものにはしない
        [UnityTest]
        public IEnumerator OVERLOADのボスにも熟練した速さで避けながら打てば勝てる([NUnit.Framework.Range(1, 10)] int stage)
        {
            _won = false;
            for (var i = 0; i < _fastReadTimes.Length && !_won; i++)
            {
                yield return Fight(stage, true, _fastReadTimes[i], GameMode.Overload, true);
            }

            Assert.That(_won, Is.True, _report);
        }

        [UnityTest]
        public IEnumerator OVERLOADのボスには避けずに打つだけでは勝てない([NUnit.Framework.Range(1, 10)] int stage)
        {
            yield return Fight(stage, false, _readTimes[0], GameMode.Overload);
            Assert.That(_lost, Is.True, _report);
        }

        private IEnumerator Fight(int stage, bool dodges, double readTime, GameMode mode = GameMode.Learn, bool isFast = false)
        {
            StageChoice.ChosenMode = mode;
            yield return SceneManager.LoadSceneAsync("Game");
            yield return null;

            // 勝ち負けだけを見るため、描かずに速く進める
            Camera.main.enabled = false;
            var spawner = Object.FindAnyObjectByType<EnemySpawner>();
            var body = Object.FindAnyObjectByType<PlayerBody>();
            var tuning = Resources.FindObjectsOfTypeAll<GameTuning>().Single();
            var script = StageScript.Parse(BossOnly(File.ReadAllText($"Assets/Settings/Stage{stage}.txt")));
            var isOverload = mode == GameMode.Overload;
            spawner.Begin(isOverload ? script.WithBarrage(File.ReadAllText($"Assets/Settings/Overload{stage}.txt")) : script);
            var player = new BossPlayer(Object.FindAnyObjectByType<PlayerGun>(), spawner, Object.FindAnyObjectByType<EnemyShots>(), tuning, dodges, readTime, isFast);
            var start = Time.time;
            var life = body.Life.Remaining;
            var events = new List<string>();
            while (!spawner.IsWon && !body.Life.IsGone && Time.time - start < TimeLimit)
            {
                currentTime += Time.deltaTime;
                player.Step(currentTime, Time.deltaTime);
                yield return null;
                if (body.Life.Remaining != life)
                {
                    events.Add($"{Time.time - start:0.0}秒 {life}→{body.Life.Remaining}");
                    life = body.Life.Remaining;
                }
            }

            _won = spawner.IsWon;
            _lost = body.Life.IsGone;
            var boss = Object.FindAnyObjectByType<Boss>();
            _report = $"{mode} STAGE {stage} {(dodges ? "避ける" : "避けない")}: {(_won ? "勝ち" : "負け")} {Time.time - start:0.0}秒 残り体力{life} 段階{(boss == null ? 0 : boss.Phase + 1)} [{string.Join("、", events)}]";
            Debug.Log(_report);
        }

        /// <summary>倍率とボスだけを残し、ボスがすぐ出る出現表にする。</summary>
        private static string BossOnly(string text)
        {
            var lines = text.Split('\n');
            var boss = System.Array.FindIndex(lines, line => line.Split('#')[0].Contains(" boss"));
            var rates = lines.Where(line => line.StartsWith("speed") || line.StartsWith("shot"));
            var words = lines[boss].Split((char[])null, 2, System.StringSplitOptions.RemoveEmptyEntries);
            return string.Join("\n", rates.Append("0 " + words[1]).Concat(lines.Skip(boss + 1)));
        }
    }
}
