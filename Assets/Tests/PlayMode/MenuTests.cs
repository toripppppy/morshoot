using System.Collections;
using System.Linq;
using Morshoot.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Morshoot.Tests
{
    /// <summary>タイトルとステージ選択を、実際のシーンで操作して確かめる。</summary>
    public class MenuTests : SteadyInputTestFixture
    {
        private Keyboard _keyboard;
        private Gamepad _gamepad;
        private Mouse _mouse;

        public override void TearDown()
        {
            StageChoice.Index = 0;
            base.TearDown();
        }

        [UnityTest]
        public IEnumerator 最初のシーンはタイトルでゲームも含まれる()
        {
            Assert.That(SceneUtility.GetScenePathByBuildIndex(0), Is.EqualTo("Assets/Scenes/Menu.unity"));
            Assert.That(SceneUtility.GetScenePathByBuildIndex(1), Is.EqualTo("Assets/Scenes/Game.unity"));
            yield return OpenMenu();
            Assert.That(Labels(), Is.EquivalentTo(new[] { "STAGE SELECT", "TUTORIAL" }));

            // 題名は、画面の中に線の文字で並ぶ
            var logo = Object.FindAnyObjectByType<LineWord>();
            Assert.That(string.Concat(logo.transform.Cast<Transform>().Select(letter => letter.name)), Is.EqualTo("MORSHOOT"));
            foreach (var aspect in new[] { 21f / 9, 16f / 9, 1, 9f / 16 })
            {
                Camera.main.aspect = aspect;
                yield return Frames(2);
                foreach (var line in logo.GetComponentsInChildren<LineRenderer>())
                {
                    var (min, max) = (Camera.main.WorldToViewportPoint(line.bounds.min), Camera.main.WorldToViewportPoint(line.bounds.max));
                    Assert.That(min.x > 0 && min.y > 0 && max.x < 1 && max.y < 1, Is.True, $"画面比 {aspect}");
                }
            }
        }

        [UnityTest]
        public IEnumerator ステージのボタンは2行5列に番号順で並び画面に収まる()
        {
            yield return OpenMenu();
            yield return Tap(_keyboard.enterKey);
            var buttons = Object.FindObjectsByType<MenuButton>();
            var ordered = buttons.OrderByDescending(button => Mathf.Round(button.transform.position.y)).ThenBy(button => button.transform.position.x).ToArray();
            Assert.That(ordered.Select(button => button.Label), Is.EqualTo(Enumerable.Range(1, 10).Select(number => $"STAGE {number}").Append("TITLE")));
            Assert.That(ordered.Take(5).Select(button => Mathf.Round(button.transform.position.y)).Distinct().Count(), Is.EqualTo(1));
            Assert.That(ordered.Skip(5).Take(5).Select(button => Mathf.Round(button.transform.position.y)).Distinct().Count(), Is.EqualTo(1));

            var corners = new Vector3[4];
            foreach (var button in buttons)
            {
                ((RectTransform)button.transform).GetWorldCorners(corners);
                Assert.That(corners[0].x >= 0 && corners[0].y >= 0 && corners[2].x <= Screen.width && corners[2].y <= Screen.height, Is.True, button.Label);
            }
        }

        [UnityTest]
        public IEnumerator どのボタンもその番号のステージを始める([NUnit.Framework.Range(1, 10)] int number)
        {
            yield return OpenMenu();
            yield return Tap(_keyboard.enterKey);
            Object.FindObjectsByType<MenuButton>().Single(button => button.Label == $"STAGE {number}").Select();
            yield return Tap(_keyboard.enterKey);
            yield return AssertPlaying(number);
        }

        [UnityTest]
        public IEnumerator キーボードで選んで始めEscで戻れる()
        {
            yield return OpenMenu();
            yield return Tap(_keyboard.spaceKey);
            Assert.That(Selected(), Is.EqualTo("STAGE 1"));
            yield return Tap(_keyboard.escapeKey);
            Assert.That(Selected(), Is.EqualTo("STAGE SELECT"));

            yield return Tap(_keyboard.enterKey);
            yield return Tap(_keyboard.rightArrowKey);
            yield return Tap(_keyboard.dKey);
            yield return Tap(_keyboard.downArrowKey);
            Assert.That(Selected(), Is.EqualTo("STAGE 8"));
            yield return Tap(_keyboard.sKey);
            Assert.That(Selected(), Is.EqualTo("TITLE"));
            yield return Tap(_keyboard.wKey);
            yield return Tap(_keyboard.upArrowKey);
            yield return Tap(_keyboard.spaceKey);
            yield return AssertPlaying(3);
        }

        [UnityTest]
        public IEnumerator ゲームパッドで選んで始め東ボタンとセレクトで戻れる()
        {
            yield return OpenMenu();
            foreach (var back in new[] { _gamepad.buttonEast, _gamepad.selectButton })
            {
                yield return Tap(_gamepad.startButton);
                Assert.That(Selected(), Is.EqualTo("STAGE 1"));
                yield return Tap(back);
                Assert.That(Selected(), Is.EqualTo("STAGE SELECT"));
            }

            yield return Tap(_gamepad.buttonSouth);
            yield return Tap(_gamepad.dpad.right);
            Set(_gamepad.leftStick, Vector2.down);
            yield return Frames(2);
            Set(_gamepad.leftStick, Vector2.zero);
            yield return Frames(2);
            Assert.That(Selected(), Is.EqualTo("STAGE 7"));
            yield return Tap(_gamepad.buttonSouth);
            yield return AssertPlaying(7);
        }

        [UnityTest]
        public IEnumerator マウスは乗せると選びクリックで始まり何もない場所を押しても選択は消えない()
        {
            yield return OpenMenu();
            yield return Click(ButtonOf("STAGE SELECT").transform.position);
            Set(_mouse.position, ButtonOf("STAGE 4").transform.position);
            yield return Frames(3);
            Assert.That(Selected(), Is.EqualTo("STAGE 4"));

            yield return Click(new Vector2(2, 2));
            Assert.That(Selected(), Is.EqualTo("STAGE 4"));
            yield return Click(ButtonOf("TITLE").transform.position);
            Assert.That(Labels(), Is.EquivalentTo(new[] { "STAGE SELECT", "TUTORIAL" }));

            yield return Click(ButtonOf("STAGE SELECT").transform.position);
            yield return Click(ButtonOf("STAGE 9").transform.position);
            yield return AssertPlaying(9);
        }

        [UnityTest]
        public IEnumerator 止まっているマウスの下にボタンが現れても選択は移らず動かすと移る()
        {
            yield return OpenMenu();
            yield return Tap(_keyboard.enterKey);
            var at = (Vector2)ButtonOf("STAGE 10").transform.position;
            yield return Tap(_keyboard.escapeKey);
            Set(_mouse.position, at);
            yield return Frames(3);
            Assert.That(Selected(), Is.EqualTo("STAGE SELECT"));

            yield return Tap(_keyboard.enterKey);
            yield return Frames(3);
            Assert.That(Selected(), Is.EqualTo("STAGE 1"));

            Set(_mouse.position, at + Vector2.right);
            yield return Frames(3);
            Assert.That(Selected(), Is.EqualTo("STAGE 10"));
        }

        [UnityTest]
        public IEnumerator 選んでいるボタンだけ枠が太い()
        {
            yield return OpenMenu();
            yield return Tap(_keyboard.enterKey);
            yield return Tap(_keyboard.rightArrowKey);
            var thin = ButtonOf("STAGE 1").Frame;
            Assert.That(ButtonOf("STAGE 2").Frame, Is.GreaterThan(thin * 2));
            Assert.That(Object.FindObjectsByType<MenuButton>().Count(button => button.Frame > thin), Is.EqualTo(1));

            // 画面を切り替えて戻っても、前に選んだボタンの枠は残らない
            yield return Tap(_keyboard.escapeKey);
            yield return Tap(_keyboard.enterKey);
            Assert.That(ButtonOf("STAGE 2").Frame, Is.EqualTo(thin));
            Assert.That(ButtonOf("STAGE 1").Frame, Is.GreaterThan(thin));
        }

        [UnityTest]
        public IEnumerator ゲームから戻るとステージ選択が開き次はタイトルに戻る()
        {
            yield return OpenMenu();
            StageChoice.Index = 5;
            Menu.OpenSelection();
            yield return Frames(3);
            Assert.That(Selected(), Is.EqualTo("STAGE 6"));

            yield return SceneManager.LoadSceneAsync("Menu");
            yield return Frames(2);
            Assert.That(Selected(), Is.EqualTo("STAGE SELECT"));
        }

        private static string Selected()
        {
            var selected = EventSystem.current.currentSelectedGameObject;
            return selected == null ? null : selected.GetComponent<MenuButton>().Label;
        }

        private static string[] Labels()
        {
            return Object.FindObjectsByType<MenuButton>().Select(button => button.Label).ToArray();
        }

        private static MenuButton ButtonOf(string label)
        {
            return Object.FindObjectsByType<MenuButton>().Single(button => button.Label == label);
        }

        private static IEnumerator AssertPlaying(int number)
        {
            yield return Frames(3);
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("Game"));
            Assert.That(StageChoice.Index, Is.EqualTo(number - 1));
            Assert.That(Object.FindObjectsByType<UnityEngine.UI.Text>().Any(text => text.text.StartsWith($"STAGE {number}\n")), Is.True);
        }

        private static IEnumerator Frames(int count)
        {
            for (var i = 0; i < count; i++)
            {
                yield return null;
            }
        }

        private IEnumerator Tap(ButtonControl button)
        {
            Press(button);
            yield return Frames(2);
            Release(button);
            yield return Frames(2);
        }

        private IEnumerator Click(Vector2 at)
        {
            Set(_mouse.position, at);
            yield return Frames(2);
            yield return Tap(_mouse.leftButton);
        }

        private IEnumerator OpenMenu()
        {
            _keyboard = InputSystem.AddDevice<Keyboard>();
            _gamepad = InputSystem.AddDevice<Gamepad>();
            _mouse = InputSystem.AddDevice<Mouse>();
            yield return SceneManager.LoadSceneAsync("Menu");
            yield return Frames(3);
        }
    }
}
