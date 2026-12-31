using System.Collections;
using System.Linq;
using Morshoot.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Morshoot.Tests
{
    /// <summary>実際のシーンを、実際のキーとスティックの入力で動かす。</summary>
    public class PlayerMoverTests : SteadyInputTestFixture
    {
        private Keyboard _keyboard;
        private Transform _player;
        private GameTuning _tuning;

        [UnityTest]
        public IEnumerator 押している間だけその方向へ動く()
        {
            yield return LoadGame();
            var start = _player.position;

            Press(_keyboard.dKey);
            yield return Frames(10);
            Release(_keyboard.dKey);
            yield return null;
            var moved = _player.position;
            yield return Frames(10);

            Assert.That(moved.x, Is.GreaterThan(start.x));
            Assert.That(moved.y, Is.EqualTo(start.y));
            Assert.That(_player.position, Is.EqualTo(moved));
        }

        [UnityTest]
        public IEnumerator まっすぐでも斜めでも設定の速さで動く()
        {
            yield return LoadGame();

            Press(_keyboard.wKey);
            yield return Frames(10);
            var straight = 0f;
            yield return MeasureSpeed(speed => straight = speed);

            Press(_keyboard.dKey);
            yield return null;
            var diagonal = 0f;
            yield return MeasureSpeed(speed => diagonal = speed);

            Assert.That(straight, Is.EqualTo(_tuning.PlayerSpeed).Within(1).Percent);
            Assert.That(diagonal, Is.EqualTo(_tuning.PlayerSpeed).Within(1).Percent);
        }

        [UnityTest]
        public IEnumerator Shiftを押している間だけゆっくり動く([Values(Key.LeftShift, Key.RightShift)] Key shift)
        {
            yield return LoadGame();
            Press(_keyboard[shift]);
            yield return null;
            Press(_keyboard.dKey);
            yield return null;
            var slow = 0f;
            yield return MeasureSpeed(speed => slow = speed);

            Release(_keyboard[shift]);
            yield return null;
            var normal = 0f;
            yield return MeasureSpeed(speed => normal = speed);

            Assert.That(slow, Is.EqualTo(_tuning.PlayerSlowSpeed).Within(1).Percent);
            Assert.That(normal, Is.EqualTo(_tuning.PlayerSpeed).Within(1).Percent);
            Assert.That(slow, Is.LessThan(normal / 2));
        }

        [UnityTest]
        public IEnumerator 矢印キーとスティックでも動く()
        {
            yield return LoadGame();
            var start = _player.position;

            Press(_keyboard.leftArrowKey);
            yield return Frames(5);
            Release(_keyboard.leftArrowKey);
            yield return null;
            var byKey = _player.position;
            Assert.That(byKey.x, Is.LessThan(start.x));

            Set(InputSystem.AddDevice<Gamepad>().leftStick, Vector2.right);
            yield return Frames(5);
            Assert.That(_player.position.x, Is.GreaterThan(byKey.x));
        }

        [UnityTest]
        public IEnumerator 自機の端がプレイ領域の端に着いたところで止まる()
        {
            yield return LoadGame();
            var field = _tuning.Field;
            var radius = _tuning.PlayerRadius;
            var untilEdge = new WaitForSeconds(5);
            Time.timeScale = 20;

            // 同じフレームに複数のキーを操作すると、模擬入力が互いを上書きするため、1つずつ送る
            Press(_keyboard.wKey);
            yield return null;
            Press(_keyboard.dKey);
            yield return null;
            yield return untilEdge;
            Assert.That(_player.position.x, Is.EqualTo(field.xMax - radius).Within(0.001f));
            Assert.That(_player.position.y, Is.EqualTo(field.yMax - radius).Within(0.001f));
            Release(_keyboard.wKey);
            yield return null;
            Release(_keyboard.dKey);
            yield return null;

            Press(_keyboard.sKey);
            yield return null;
            Press(_keyboard.aKey);
            yield return null;
            yield return untilEdge;
            Assert.That(_player.position.x, Is.EqualTo(field.xMin + radius).Within(0.001f));
            Assert.That(_player.position.y, Is.EqualTo(field.yMin + radius).Within(0.001f));
        }

        public override void TearDown()
        {
            Time.timeScale = 1;
            base.TearDown();
        }

        private IEnumerator LoadGame()
        {
            _keyboard = InputSystem.AddDevice<Keyboard>();
            yield return SceneManager.LoadSceneAsync("Game");
            yield return null;
            _player = Object.FindAnyObjectByType<PlayerMover>().transform;
            _tuning = Resources.FindObjectsOfTypeAll<GameTuning>().Single();
        }

        private IEnumerator MeasureSpeed(System.Action<float> report)
        {
            var (from, elapsed) = (_player.position, 0f);
            for (var i = 0; i < 10; i++)
            {
                yield return null;
                elapsed += Time.deltaTime;
            }

            report(Vector3.Distance(from, _player.position) / elapsed);
        }

        private static IEnumerator Frames(int count)
        {
            for (var i = 0; i < count; i++)
            {
                yield return null;
            }
        }
    }
}
