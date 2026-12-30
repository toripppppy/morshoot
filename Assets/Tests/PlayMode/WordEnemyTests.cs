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
    /// <summary>単語レベルの敵が、縮む、まとめて散る、抜けて消えることを、実際のシーンで確かめる。</summary>
    public class WordEnemyTests : SteadyInputTestFixture
    {
        private PlayerBody _player;
        private EnemySpawner _spawner;
        private GameSession _session;
        private GameTuning _tuning;

        public override void TearDown()
        {
            Time.timeScale = 1;
            StageChoice.ChosenMode = null;
            base.TearDown();
        }

        [UnityTest]
        public IEnumerator 倒した文字は縮んで残り単語と一緒に下りる([Values("0 [SOS] straight 0.5", "0 SOS boss")] string script)
        {
            yield return Open(script);
            var parts = _spawner.Enemies.ToArray();
            var word = Object.FindAnyObjectByType<WordEnemy>();
            var lines = parts[0].GetComponentsInChildren<LineRenderer>();
            var widths = lines.Select(line => line.widthMultiplier).ToArray();
            Defeat(parts[0]);
            yield return Frames(3);
            Assert.That(parts[0].transform.localScale.x, Is.EqualTo(1), "弾が着く前に縮んだ");

            parts[0].Shatter();
            yield return Seconds(_tuning.ShrinkTime + 0.05f);
            Assert.That(parts[0] != null, Is.True, "縮まずに消えた");
            Assert.That(parts[0].transform.localScale.x, Is.EqualTo(_tuning.FallenScale).Within(0.001f));
            Assert.That(lines.Select(line => line.widthMultiplier), Is.All.GreaterThanOrEqualTo(0.029f), "細すぎて欠ける");
            Assert.That(lines.Zip(widths, (line, width) => line.widthMultiplier < width), Is.All.True, "線の太さが縮んでいない");
            Assert.That(Object.FindObjectsByType<DefeatEffect>(), Is.Empty, "1文字だけで散った");
            Assert.That(parts.Skip(1).Select(part => part.transform.localScale.x), Is.All.EqualTo(1));

            var y = parts[0].transform.position.y;
            yield return Frames(5);
            Assert.That(parts[0].transform.position.y, Is.EqualTo(parts[1].transform.position.y).Within(0.001f));
            Assert.That(parts[0].transform.position.y, Is.LessThan(y));
            Assert.That(word.StandingCount, Is.EqualTo(2));
        }

        [UnityTest]
        public IEnumerator どの文字からでも倒せて縮んだ文字には当たらず触れても被弾しない()
        {
            yield return Open("0 [TEA] straight 0.5");
            var parts = _spawner.Enemies.ToArray();
            Assert.That(parts.Select(part => part.IsTargetable), Is.All.True);

            Defeat(parts[1]);
            parts[1].Shatter();
            yield return Frames(2);
            Assert.That(parts[0].IsTargetable && parts[2].IsTargetable, Is.True);
            Assert.That(parts[1].Touches(parts[1].transform.position, 0.2f), Is.False);
            Assert.That(parts[0].Touches(parts[0].transform.position, 0.2f), Is.True);

            _player.GetComponent<PlayerMover>().enabled = false;
            _player.transform.position = parts[1].transform.position;
            yield return Frames(3);
            Assert.That(_player.Life.Remaining, Is.EqualTo(_tuning.MaxLife));
        }

        [UnityTest]
        public IEnumerator すべてに弾が着くとまとめて散り打った符号は浮かばない()
        {
            StageChoice.ChosenMode = GameMode.Learn;
            yield return Open("0 [TEA] straight 0.5");
            var parts = _spawner.Enemies.ToArray();
            foreach (var part in parts)
            {
                Defeat(part);
            }

            // 撃破が確定しても、弾が着くまでは待つ
            parts[2].Shatter();
            parts[0].Shatter();
            yield return Frames(3);
            Assert.That(Object.FindObjectsByType<DefeatEffect>(), Is.Empty);
            Assert.That(_spawner.Enemies.Count, Is.EqualTo(3));

            parts[1].Shatter();
            yield return Frames(2);
            var effects = Object.FindObjectsByType<DefeatEffect>();
            Assert.That(effects.Length, Is.EqualTo(3));
            Assert.That(effects.SelectMany(effect => effect.GetComponentsInChildren<CodeLabel>()), Is.Empty);
            Assert.That(effects.Select(effect => effect.transform.localScale.x), Is.All.EqualTo(1), "縮んだ大きさのまま散った");
            Assert.That(_spawner.Enemies, Is.Empty);
            Assert.That(Object.FindObjectsByType<WordEnemy>(), Is.Empty);

            yield return Seconds(_tuning.ShatterTime + 0.1f);
            Assert.That(Object.FindObjectsByType<DefeatEffect>(), Is.Empty);
        }

        [UnityTest]
        public IEnumerator 残したまま下へ抜けると縮んだ文字も一緒に消える()
        {
            yield return Open("0 [TEA] straight 0.5\n1000 E straight 0.5");
            var word = Object.FindAnyObjectByType<WordEnemy>();
            var part = _spawner.Enemies[0];
            Defeat(part);
            part.Shatter();

            // 飛び込みが終わり、普段の速さになってから動かす
            yield return Seconds(_tuning.EntranceTime + 0.1f);
            word.transform.position = new Vector3(0, _tuning.Field.yMin - 0.9f);
            yield return Frames(1);
            Assert.That(_spawner.Enemies.Count, Is.EqualTo(3), "見えているうちに消えた");
            yield return Seconds(0.2f);
            Assert.That(_spawner.Enemies, Is.Empty);
            Assert.That(Object.FindObjectsByType<DefeatEffect>(), Is.Empty);
            Assert.That(_session.IsOver, Is.False);
        }

        [UnityTest]
        public IEnumerator すべての撃破が確定すれば下へ抜けても弾が着くまで残る()
        {
            yield return Open("0 [TEA] straight 0.5\n1000 E straight 0.5");
            var parts = _spawner.Enemies.ToArray();
            foreach (var part in parts)
            {
                Defeat(part);
            }

            Object.FindAnyObjectByType<WordEnemy>().transform.position = new Vector3(0, _tuning.Field.yMin - 1.5f);
            yield return Seconds(0.2f);
            Assert.That(_spawner.Enemies.Count, Is.EqualTo(3), "弾が着く前に消えた");

            foreach (var part in parts)
            {
                part.Shatter();
            }

            yield return Frames(2);
            Assert.That(_spawner.Enemies, Is.Empty);
            Assert.That(Object.FindObjectsByType<DefeatEffect>().Length, Is.EqualTo(3));
        }

        [UnityTest]
        public IEnumerator 単語は素早く入り倍率の速さで下りて蛇行では揺れる()
        {
            yield return Open("speed 1.5\n0 [TEA] weave 0.5");
            var word = Object.FindAnyObjectByType<WordEnemy>().transform;
            var top = _tuning.Field.yMax + Enemy.HalfHeight;
            var start = Time.time;
            var from = word.position;

            // 出た最初のフレームでも、もう動いている
            var first = Time.deltaTime;
            yield return Seconds(1);
            var elapsed = Time.time - start + first;
            Assert.That(top - word.position.y, Is.EqualTo(_tuning.EntranceDistance + (_tuning.EnemySpeed * 1.5f * (elapsed - _tuning.EntranceTime))).Within(0.12f));
            Assert.That(from.y, Is.GreaterThan(top - 0.3f));
            Assert.That(word.position.x, Is.EqualTo(_tuning.WeaveWidth * Mathf.Sin(2 * Mathf.PI * elapsed / _tuning.WeavePeriod)).Within(0.06f));
        }

        private static void Defeat(Enemy enemy)
        {
            foreach (var symbol in enemy.Target.Code)
            {
                enemy.Target.Strike(symbol);
            }
        }

        private static IEnumerator Frames(int count)
        {
            for (var i = 0; i < count; i++)
            {
                yield return null;
            }
        }

        private static IEnumerator Seconds(float seconds)
        {
            var start = Time.time;
            while (Time.time - start < seconds)
            {
                yield return null;
            }
        }

        /// <summary>この出現表でゲームを始め、最初の敵が出るまで待つ。</summary>
        private IEnumerator Open(string script)
        {
            yield return SceneManager.LoadSceneAsync("Game");
            _player = Object.FindAnyObjectByType<PlayerBody>();
            _spawner = Object.FindAnyObjectByType<EnemySpawner>();
            _session = Object.FindAnyObjectByType<GameSession>();
            _tuning = Resources.FindObjectsOfTypeAll<GameTuning>().Single();
            foreach (var enemy in _spawner.Enemies)
            {
                Object.Destroy(enemy.gameObject);
            }

            _spawner.Begin(StageScript.Parse(script));
            for (var i = 0; i < 60 && _spawner.Enemies.Count == 0; i++)
            {
                yield return null;
            }

            Assert.That(_spawner.Enemies, Is.Not.Empty);
        }
    }
}
