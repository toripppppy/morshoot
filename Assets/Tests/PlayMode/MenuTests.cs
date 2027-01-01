using System.Collections;
using System.Linq;
using Morshoot.Core;
using Morshoot.Game;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Morshoot.Tests
{
    /// <summary>タイトル、難易度選択、ステージ選択を、実際のシーンで操作して確かめる。</summary>
    public class MenuTests : SteadyInputTestFixture
    {
        private Keyboard _keyboard;
        private Gamepad _gamepad;
        private Mouse _mouse;

        public override void Setup()
        {
            base.Setup();
            SeparateRecords.Clear();
        }

        public override void TearDown()
        {
            StageChoice.Index = 0;
            StageChoice.ChosenMode = null;
            SeparateRecords.Clear();
            base.TearDown();
        }

        [UnityTest]
        public IEnumerator 最初のシーンはタイトルでゲームも含まれる()
        {
            Assert.That(SceneUtility.GetScenePathByBuildIndex(0), Is.EqualTo("Assets/Scenes/Menu.unity"));
            Assert.That(SceneUtility.GetScenePathByBuildIndex(1), Is.EqualTo("Assets/Scenes/Game.unity"));
            yield return OpenMenu();
            Assert.That(Labels(), Is.EquivalentTo(new[] { "START", "TUTORIAL", "SETTINGS" }));

            // 題名は、回りながら現れた後、画面の中に線の文字で並ぶ
            var logo = Object.FindAnyObjectByType<LineWord>();
            var tuning = Resources.FindObjectsOfTypeAll<GameTuning>().Single();
            yield return Frames(Mathf.CeilToInt((tuning.TitlePause + tuning.BossChangeTime) * 60));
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
        public IEnumerator ステージのボタンは左半分に5行2列で番号順に並び画面に収まる()
        {
            yield return OpenStages(GameMode.Learn);
            var buttons = Object.FindObjectsByType<MenuButton>();
            Assert.That(buttons.OrderBy(button => button.transform.position.y).First().Label, Is.EqualTo("MODE SELECT"));
            var ordered = buttons.Where(button => button.Label != "MODE SELECT")
                .OrderBy(button => Mathf.Round(button.transform.position.x)).ThenByDescending(button => button.transform.position.y).ToArray();
            Assert.That(ordered.Select(button => button.Label), Is.EqualTo(Enumerable.Range(1, 10).Select(number => $"STAGE {number}")));
            Assert.That(ordered.Take(5).Select(button => Mathf.Round(button.transform.position.x)).Distinct().Count(), Is.EqualTo(1));
            Assert.That(ordered.Skip(5).Select(button => Mathf.Round(button.transform.position.x)).Distinct().Count(), Is.EqualTo(1));
            Assert.That(ordered.Select(button => Mathf.Round(button.transform.position.y)).Distinct().Count(), Is.EqualTo(5));

            var corners = new Vector3[4];
            foreach (var button in buttons)
            {
                ((RectTransform)button.transform).GetWorldCorners(corners);
                Assert.That(corners[0].x >= 0 && corners[0].y >= 0 && corners[2].x <= Screen.width / 2f && corners[2].y <= Screen.height, Is.True, button.Label);
            }
        }

        [UnityTest]
        public IEnumerator どのボタンもその番号のステージを始める([NUnit.Framework.Range(1, 10)] int number)
        {
            yield return OpenStages(GameMode.Learn);
            Object.FindObjectsByType<MenuButton>().Single(button => button.Label == $"STAGE {number}").Select();
            yield return Tap(_keyboard.enterKey);
            yield return AssertPlaying(number);
        }

        [UnityTest]
        public IEnumerator キーボードで選んで始めEscで戻れる()
        {
            yield return OpenMenu();
            yield return Tap(_keyboard.spaceKey);
            Assert.That(Selected(), Is.EqualTo("LEARN"));
            yield return Tap(_keyboard.spaceKey);
            Assert.That(Selected(), Is.EqualTo("STAGE 1"));
            yield return Tap(_keyboard.escapeKey);
            Assert.That(Selected(), Is.EqualTo("LEARN"));
            yield return Tap(_keyboard.escapeKey);
            Assert.That(Selected(), Is.EqualTo("START"));

            yield return Tap(_keyboard.enterKey);
            yield return Tap(_keyboard.enterKey);
            yield return Tap(_keyboard.downArrowKey);
            yield return Tap(_keyboard.sKey);
            yield return Tap(_keyboard.dKey);
            Assert.That(Selected(), Is.EqualTo("STAGE 8"));
            yield return Tap(_keyboard.downArrowKey);
            yield return Tap(_keyboard.downArrowKey);
            yield return Tap(_keyboard.sKey);
            Assert.That(Selected(), Is.EqualTo("MODE SELECT"));
            yield return Tap(_keyboard.wKey);
            yield return Tap(_keyboard.leftArrowKey);
            Assert.That(Selected(), Is.EqualTo("STAGE 5"));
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
                yield return Tap(_gamepad.startButton);
                Assert.That(Selected(), Is.EqualTo("STAGE 1"));
                yield return Tap(back);
                Assert.That(Selected(), Is.EqualTo("LEARN"));
                yield return Tap(back);
                Assert.That(Selected(), Is.EqualTo("START"));
            }

            yield return Tap(_gamepad.buttonSouth);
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
            yield return Click(ButtonOf("START").transform.position);
            yield return Click(ButtonOf("LEARN").transform.position);
            Set(_mouse.position, ButtonOf("STAGE 4").transform.position);
            yield return Frames(3);
            Assert.That(Selected(), Is.EqualTo("STAGE 4"));

            yield return Click(new Vector2(2, 2));
            Assert.That(Selected(), Is.EqualTo("STAGE 4"));
            yield return Click(ButtonOf("MODE SELECT").transform.position);
            yield return Click(ButtonOf("TITLE").transform.position);
            Assert.That(Labels(), Is.EquivalentTo(new[] { "START", "TUTORIAL", "SETTINGS" }));

            yield return Click(ButtonOf("START").transform.position);
            yield return Click(ButtonOf("LEARN").transform.position);
            yield return Click(ButtonOf("STAGE 9").transform.position);
            yield return AssertPlaying(9);
        }

        [UnityTest]
        public IEnumerator 止まっているマウスの下にボタンが現れても選択は移らず動かすと移る()
        {
            yield return OpenStages(GameMode.Learn);
            var at = (Vector2)ButtonOf("STAGE 10").transform.position;
            yield return Tap(_keyboard.escapeKey);
            yield return Tap(_keyboard.escapeKey);
            Set(_mouse.position, at);
            yield return Frames(3);
            Assert.That(Selected(), Is.EqualTo("START"));

            yield return Tap(_keyboard.enterKey);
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
            yield return OpenStages(GameMode.Learn);
            yield return Tap(_keyboard.downArrowKey);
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
            StageChoice.ChosenMode = GameMode.Learn;
            StageChoice.Index = 5;
            Menu.OpenSelection();
            yield return Frames(3);
            Assert.That(Selected(), Is.EqualTo("STAGE 6"));

            yield return SceneManager.LoadSceneAsync("Menu");
            yield return Frames(2);
            Assert.That(Selected(), Is.EqualTo("START"));
        }

        [UnityTest]
        public IEnumerator 難易度は上から順に説明つきで並び選んだモードで始まる([Values] GameMode mode)
        {
            RecordStore.Add(GameMode.Operator, 9, new ScoreEntry(100, true));
            yield return OpenMenu();
            yield return Tap(_keyboard.enterKey);
            var buttons = Object.FindObjectsByType<MenuButton>().OrderByDescending(button => button.transform.position.y).ToArray();
            Assert.That(buttons.Select(button => button.Label), Is.EqualTo(new[] { "LEARN", "NORMAL", "OPERATOR", "OVERLOAD", "TITLE" }));
            Assert.That(Shown(), Does.Contain("THE CODE IS ALWAYS SHOWN").And.Contain("DISAPPEARS AS YOU LEARN").And.Contain("NEVER SHOWN").And.Contain("QRM...QRM..."));

            for (var i = 0; i < (int)mode; i++)
            {
                yield return Tap(_keyboard.downArrowKey);
            }

            yield return Tap(_keyboard.enterKey);
            Assert.That(Shown(), Does.Contain(mode.ToString().ToUpperInvariant()));
            yield return Tap(_keyboard.enterKey);
            yield return AssertPlaying(1);
            Assert.That(StageChoice.Mode, Is.EqualTo(mode));

            // 戻ると同じモードのステージ選択が開き、その前の画面でも同じモードを選んでいる
            yield return Tap(_keyboard.escapeKey);
            yield return Frames(3);
            Assert.That(Selected(), Is.EqualTo("STAGE 1"));
            yield return Tap(_keyboard.escapeKey);
            Assert.That(Selected(), Is.EqualTo(mode.ToString().ToUpperInvariant()));
        }

        [UnityTest]
        public IEnumerator 難易度は上下で1つずつ移りタイトルのボタンからも飛ばさずに戻る()
        {
            yield return OpenMenu();
            yield return Tap(_keyboard.enterKey);
            foreach (var next in new[] { "NORMAL", "OPERATOR", "OVERLOAD\n<size=28>LOCKED</size>", "TITLE" })
            {
                yield return Tap(_keyboard.downArrowKey);
                Assert.That(Selected(), Is.EqualTo(next));
            }

            foreach (var next in new[] { "OVERLOAD\n<size=28>LOCKED</size>", "OPERATOR", "NORMAL", "LEARN" })
            {
                yield return Tap(_keyboard.upArrowKey);
                Assert.That(Selected(), Is.EqualTo(next));
            }
        }

        [UnityTest]
        public IEnumerator OVERLOADは解禁するまで条件を見せて進ませない()
        {
            yield return OpenStages(GameMode.Overload);
            Assert.That(Selected(), Does.StartWith("OVERLOAD").And.Contain("LOCKED"), "解禁前に進んだ");
            Assert.That(Shown(), Does.Contain("CLEAR OPERATOR STAGE 10").And.Not.Contain("QRM"));
            Assert.That(Brightness("OVERLOAD").Label, Is.LessThan(Brightness("OPERATOR").Label * 0.8f), "文字が暗くない");

            // 記録が増えた後に開き直すと、選べる
            RecordStore.Add(GameMode.Operator, 9, new ScoreEntry(100, true));
            yield return Tap(_keyboard.escapeKey);
            yield return Tap(_keyboard.enterKey);
            Assert.That(Shown(), Does.Contain("QRM...QRM...").And.Not.Contain("CLEAR OPERATOR"));
            Assert.That(Brightness("OVERLOAD"), Is.EqualTo(Brightness("OPERATOR")));
            ButtonOf("OVERLOAD").Select();
            yield return Tap(_keyboard.enterKey);
            Assert.That(StageChoice.Mode, Is.EqualTo(GameMode.Overload));
            Assert.That(Labels().Count(label => label.Contains("LOCKED")), Is.EqualTo(9));
        }

        [UnityTest]
        public IEnumerator 未解禁のステージは情報だけ見られて始められずクリアすると始められる([Values(GameMode.Normal, GameMode.Operator, GameMode.Overload)] GameMode mode)
        {
            RecordStore.Add(GameMode.Operator, 9, new ScoreEntry(100, true));
            yield return OpenStages(mode);
            Assert.That(Labels().Count(label => label.Contains("LOCKED")), Is.EqualTo(9));
            var (openFrame, openLabel) = Brightness("STAGE 1");
            Assert.That(Brightness("STAGE 2").Frame, Is.LessThan(openFrame * 0.8f), "枠が暗くない");
            Assert.That(Brightness("STAGE 2").Label, Is.LessThan(openLabel * 0.8f), "文字が暗くない");
            yield return Tap(_keyboard.downArrowKey);
            Assert.That(Selected(), Does.StartWith("STAGE 2").And.Contain("LOCKED"));
            Assert.That(TextOf("Name"), Is.EqualTo("STAGE 2"));
            yield return Tap(_keyboard.enterKey);
            yield return Click(Object.FindObjectsByType<MenuButton>().Single(button => button.Label.StartsWith("STAGE 3")).transform.position);
            yield return Frames(3);
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("Menu"), "未解禁のステージが始まった");

            var other = mode == GameMode.Normal ? GameMode.Operator : GameMode.Normal;
            RecordStore.Add(other, 1, new ScoreEntry(100, true));
            RecordStore.Add(mode, 0, new ScoreEntry(100, true));
            yield return Tap(_keyboard.escapeKey);
            yield return Tap(_keyboard.enterKey);
            Assert.That(Labels().Count(label => label.Contains("LOCKED")), Is.EqualTo(8));
            Assert.That(Brightness("STAGE 2"), Is.EqualTo((openFrame, openLabel)), "解禁しても暗いまま");
            yield return Tap(_keyboard.downArrowKey);
            Assert.That(Selected(), Is.EqualTo("STAGE 2"));
            yield return Tap(_keyboard.enterKey);
            yield return AssertPlaying(2);
        }

        [UnityTest]
        public IEnumerator 最後に選んだステージが未解禁なら解禁した一番先を選んで開く()
        {
            RecordStore.Add(GameMode.Normal, 0, new ScoreEntry(100, true));
            StageChoice.Index = 6;
            yield return OpenStages(GameMode.Normal);
            Assert.That(Selected(), Is.EqualTo("STAGE 2"));
        }

        [UnityTest]
        public IEnumerator 選んだステージのスコア表と登場する文字を右半分に見せる()
        {
            RecordStore.Add(GameMode.Learn, 1, new ScoreEntry(1200, false));
            RecordStore.Add(GameMode.Learn, 1, new ScoreEntry(3400, true));
            RecordStore.Add(GameMode.Normal, 1, new ScoreEntry(9900, true));
            yield return OpenStages(GameMode.Learn);
            Assert.That(TextOf("Name"), Is.EqualTo("STAGE 1"));
            Assert.That(TextOf("Points"), Is.EqualTo("-\n-\n-\n-\n-"));

            yield return Tap(_keyboard.downArrowKey);
            Assert.That(TextOf("Name"), Is.EqualTo("STAGE 2"));
            Assert.That(TextOf("Points"), Is.EqualTo("3400\n1200\n-\n-\n-"));
            Assert.That(TextOf("Marks").Split('\n'), Is.EqualTo(new[] { "CLEAR", "", "", "", "" }));

            // STAGE 2 で初めて出るのは D K R U。色を付けた文字だけを取り出す
            var letters = TextOf("Letters");
            var added = System.Text.RegularExpressions.Regex.Matches(letters, ">(.)</color>").Select(match => match.Groups[1].Value);
            Assert.That(added, Is.EqualTo(new[] { "D", "K", "R", "U" }));
            var stages = Resources.FindObjectsOfTypeAll<StageList>().Single();
            var plain = System.Text.RegularExpressions.Regex.Replace(letters, "<[^>]*>", "");
            Assert.That(plain, Is.EqualTo(string.Join(" ", stages.Load(1).Letters.OrderBy(letter => letter))));
        }

        [UnityTest]
        public IEnumerator どのステージの情報も画面の右半分に収まる()
        {
            for (var stage = 0; stage < 10; stage++)
            {
                for (var i = 0; i < PlayRecords.TableSize; i++)
                {
                    RecordStore.Records.Add(GameMode.Learn, stage, new ScoreEntry(99999999, true));
                }
            }

            yield return OpenStages(GameMode.Learn);
            var corners = new Vector3[4];
            foreach (var button in Object.FindObjectsByType<MenuButton>().Where(button => button.Label.StartsWith("STAGE")))
            {
                button.Select();
                yield return Frames(2);
                foreach (var text in Object.FindAnyObjectByType<StageInfo>().GetComponentsInChildren<TMP_Text>())
                {
                    text.rectTransform.GetWorldCorners(corners);
                    Assert.That(corners[0].x >= Screen.width / 2f && corners[0].y >= 0 && corners[2].x <= Screen.width && corners[2].y <= Screen.height, Is.True, $"{button.Label} の {text.name}");
                    Assert.That(text.preferredHeight, Is.LessThanOrEqualTo(text.rectTransform.rect.height), $"{button.Label} の {text.name} が枠に収まらない");
                }
            }
        }

        private static (float Frame, float Label) Brightness(string stage)
        {
            var button = Object.FindObjectsByType<MenuButton>().Single(button => button.Label.Split('\n')[0] == stage);
            return (button.GetComponent<UnityEngine.UI.Image>().color.grayscale, button.GetComponentInChildren<TMP_Text>().color.grayscale);
        }

        private static string Shown()
        {
            return string.Join("\n", Object.FindObjectsByType<TMP_Text>().Select(text => text.text));
        }

        private static string TextOf(string objectName)
        {
            return Object.FindAnyObjectByType<StageInfo>().GetComponentsInChildren<TMP_Text>().Single(text => text.name == objectName).text;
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
            Assert.That(Object.FindObjectsByType<TMP_Text>().Any(text => text.text.StartsWith($"STAGE {number}\n")), Is.True);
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

        /// <summary>タイトルから難易度を選び、ステージ選択を開く。</summary>
        private IEnumerator OpenStages(GameMode mode)
        {
            yield return OpenMenu();
            yield return Tap(_keyboard.enterKey);
            for (var i = 0; i < (int)mode; i++)
            {
                yield return Tap(_keyboard.downArrowKey);
            }

            yield return Tap(_keyboard.enterKey);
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
