using System;
using System.Collections;
using System.Linq;
using Morshoot.Core;
using Morshoot.EditorTools;
using Morshoot.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Morshoot.Tests
{
    public class MorsePerformerTests : InputTestFixture
    {
        private PlayerGun _gun;
        private EnemySpawner _spawner;
        private MorsePerformer _performer;
        private bool _runInBackground;

        public override void Setup()
        {
            base.Setup();
            _runInBackground = Application.runInBackground;
        }

        public override void TearDown()
        {
            _performer?.Dispose();
            _performer = null;
            Application.runInBackground = _runInBackground;
            base.TearDown();
        }

        [UnityTest]
        public IEnumerator 譜面どおりの長短で発射される()
        {
            yield return LoadGame();
            var score = new MorseScore("TITAN", _gun.DashThreshold / 2);

            yield return Perform(score, 0.01);

            Assert.That(_performer.Shots.Select(shot => shot.Symbol), Is.EqualTo(score.Strokes.Select(stroke => stroke.Symbol)));
        }

        [UnityTest]
        public IEnumerator フレームが飛んでも長短は変わらない()
        {
            yield return LoadGame();
            var score = new MorseScore("TITAN MOON", _gun.DashThreshold / 2);

            // 短点と間隔の両方より長く、1フレームに何打も入る
            yield return Perform(score, _gun.DashThreshold * 2.3);

            Assert.That(_performer.Shots.Select(shot => shot.Symbol), Is.EqualTo(score.Strokes.Select(stroke => stroke.Symbol)));
        }

        [UnityTest]
        public IEnumerator 演奏中にフォーカスや機器が変わっても長短は変わらない()
        {
            yield return LoadGame();
            var keyboard = InputSystem.AddDevice<Keyboard>();
            var score = new MorseScore("TITAN MOON SOS", _gun.DashThreshold / 2);

            yield return Perform(score, 0.01, frame =>
            {
                InputSystem.QueueConfigChangeEvent(keyboard);
                _gun.SendMessage("OnApplicationFocus", frame % 2 == 0);
                if (frame % 2 == 0)
                {
                    Press(keyboard.spaceKey, queueEventOnly: true);
                }
                else
                {
                    Release(keyboard.spaceKey, queueEventOnly: true);
                }
            });

            Assert.That(_performer.Shots.Select(shot => shot.Symbol), Is.EqualTo(score.Strokes.Select(stroke => stroke.Symbol)));
        }

        [UnityTest]
        public IEnumerator 出ている敵をその文字の符号で倒す()
        {
            yield return LoadGame();
            var enemy = _spawner.Spawn('A', _gun.transform.position + (Vector3.up * 5));
            yield return null;

            yield return Perform(new MorseScore("A", _gun.DashThreshold / 2), 0.01);

            Assert.That(_performer.Shots.Select(shot => shot.Result), Is.EqualTo(new StrikeResult?[] { StrikeResult.Hit, StrikeResult.Defeated }));
            Assert.That(enemy == null || enemy.Target.IsDefeated, Is.True);
        }

        [UnityTest]
        public IEnumerator 途中でやめると押しかけの1打は消えて実際のボタンに戻る()
        {
            yield return LoadGame();
            var keyboard = InputSystem.AddDevice<Keyboard>();
            Application.runInBackground = false;
            var time = currentTime;

            _performer = new MorsePerformer(new MorseScore("T", _gun.DashThreshold / 2), _gun);
            Assert.That(Application.runInBackground, Is.True, "背面にあると演奏が進まない");
            yield return null;
            _performer.Dispose();

            Assert.That(Application.runInBackground, Is.False);

            currentTime = time + (_gun.DashThreshold * 4);
            yield return null;
            yield return null;
            Assert.That(Object.FindObjectsByType<Bullet>(), Is.Empty);

            Press(keyboard.spaceKey);
            yield return null;
            Release(keyboard.spaceKey);
            yield return null;
            yield return null;
            Assert.That(Object.FindObjectsByType<Bullet>().Length, Is.EqualTo(1));
        }

        private IEnumerator Perform(MorseScore score, double frame, Action<int> disturb = null)
        {
            _performer = new MorsePerformer(score, _gun);
            for (var i = 0; i < 1000 && !_performer.IsFinished; i++)
            {
                currentTime += frame;
                disturb?.Invoke(i);
                yield return null;
            }

            Assert.That(_performer.IsFinished, Is.True);
            yield return null;
        }

        private IEnumerator LoadGame()
        {
            yield return SceneManager.LoadSceneAsync("Game");
            yield return null;
            _gun = Object.FindAnyObjectByType<PlayerGun>();
            _spawner = Object.FindAnyObjectByType<EnemySpawner>();
            _spawner.enabled = false;
            foreach (var enemy in _spawner.Enemies)
            {
                Object.Destroy(enemy.gameObject);
            }

            yield return null;
        }
    }
}
