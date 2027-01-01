using System.Collections;
using System.Globalization;
using System.Linq;
using Morshoot.Core;
using Morshoot.Game;
using NUnit.Framework;
using TMPro;
using Unity.Localization;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Morshoot.Tests
{
    /// <summary>言語の切り替えと、どちらの言語でも文字が収まることを確かめる。</summary>
    public class LanguageTests : SteadyInputTestFixture
    {
        // 枠にちょうど接する文字を、小数の誤差ではみ出しとみなさないための余裕(ピクセル)
        private const float Slack = 0.5f;

        private Keyboard _keyboard;

        public override void Setup()
        {
            base.Setup();
            SeparateRecords.Clear();
            SeparateKeys.Clear();
            SeparateLanguage.Clear();
            _keyboard = InputSystem.AddDevice<Keyboard>();
        }

        public override void TearDown()
        {
            StageChoice.Index = 0;
            StageChoice.ChosenMode = null;
            SeparateLanguage.Clear();
            SeparateRecords.Clear();
            SeparateKeys.Clear();
            base.TearDown();
        }

        [UnityTest]
        public IEnumerator 設定画面のボタンでその場で切り替わり次の起動でも残る()
        {
            yield return Open("Menu");
            yield return Tap(_keyboard.downArrowKey);
            yield return Tap(_keyboard.downArrowKey);
            Assert.That(Selected(), Is.EqualTo("SETTINGS"));
            yield return Tap(_keyboard.enterKey);
            Assert.That(Selected(), Is.EqualTo("LANGUAGE: ENGLISH"));
            yield return Tap(_keyboard.enterKey);
            Assert.That(Selected(), Is.EqualTo("LANGUAGE: 日本語"));
            Assert.That(StartupLanguage(), Is.EqualTo("ja"), "次の起動に残らない");

            yield return Open("Menu");
            yield return Tap(_keyboard.enterKey);
            var japanese = Resources.Load<ResourceTable>($"{Words.Table}_ja").GetEntry<StringEntry>("mode.learn.about").Value;
            Assert.That(Shown(), Does.Contain(japanese).And.Not.Contain("ALWAYS SHOWN"));
            Assert.That(Selected(), Is.EqualTo("LEARN"), "ゲーム用語は英語のまま");

            yield return Tap(_keyboard.escapeKey);
            yield return Tap(_keyboard.downArrowKey);
            yield return Tap(_keyboard.downArrowKey);
            yield return Tap(_keyboard.enterKey);
            Assert.That(Selected(), Is.EqualTo("LANGUAGE: 日本語"));
            yield return Tap(_keyboard.enterKey);
            Assert.That(Selected(), Is.EqualTo("LANGUAGE: ENGLISH"));
            Assert.That(StartupLanguage(), Is.EqualTo("en"));
        }

        // エディタは、再生を止めると言語を元に戻す。その変化で、選んだ言語を消さない
        [Test]
        public void ボタンで選んだときだけ保存する()
        {
            Words.SwitchLanguage();
            Assert.That(StartupLanguage(), Is.EqualTo("ja"));
            SeparateLanguage.Select("en");
            Assert.That(StartupLanguage(), Is.EqualTo("ja"));
        }

        [TestCase("ja-JP", "ja")]
        [TestCase("en-GB", "en")]
        [TestCase("fr-FR", "en")]
        public void 選んでいなければOSの言語に合わせ訳がなければ英語になる(string system, string expected)
        {
            var settings = LocalizationSettings.Instance;
            var order = settings.StartupSelectors.Select(selector => selector.GetType()).ToList();
            Assert.That(order.IndexOf(typeof(ChosenLanguage)), Is.GreaterThanOrEqualTo(0).And.LessThan(order.IndexOf(typeof(SystemLocaleSelector))), "選んだ言語より先に、OS の言語を見ている");
            var chosen = new ChosenLanguage().GetStartupLocale(settings) ?? new FixedSystem(system).GetStartupLocale(settings) ?? settings.ProjectLocale;
            Assert.That(chosen.Code, Is.EqualTo(expected));
        }

        [UnityTest]
        public IEnumerator どちらの言語でも文字がボタンと画面に収まり重ならない([Values("en", "ja")] string language)
        {
            SeparateLanguage.Select(language);
            yield return Open("Menu");
            AssertFits("タイトル");
            yield return Tap(_keyboard.enterKey);
            AssertFits("難易度選択");
            yield return Tap(_keyboard.enterKey);
            AssertFits("ステージ選択");

            StageChoice.Index = StageChoice.Tutorial;
            yield return Open("Game");
            var guide = Object.FindObjectsByType<TMP_Text>().Single(text => text.text == Words.Get("tutorial.move"));
            foreach (var mode in new[] { KeyingMode.OneKey, KeyingMode.TwoKeys })
            {
                KeyBindings.Mode = mode;
                foreach (var chosen in new[] { ("space", "n", "m"), ("numpadMultiply", "printScreen", "backspace") })
                {
                    KeyBindings.Choose(KeyRole.Single, chosen.Item1);
                    KeyBindings.Choose(KeyRole.Dot, chosen.Item2);
                    KeyBindings.Choose(KeyRole.Dash, chosen.Item3);
                    foreach (var key in new[] { "tutorial.move", "tutorial.dot", "tutorial.dash", "tutorial.both", "tutorial.last" })
                    {
                        guide.text = Tutorial.GuideOf(key);
                        AssertFits(key);
                    }
                }
            }

            SeparateKeys.Clear();

            StageChoice.Index = 0;
            StageChoice.ChosenMode = GameMode.Learn;
            yield return Open("Game");
            var life = Object.FindAnyObjectByType<PlayerBody>().Life;
            for (var i = 0; !life.IsGone; i++)
            {
                life.TakeHit(Time.time + (i * 100));
            }

            yield return Frames(4);
            Assert.That(Shown(), Does.Contain(Words.Get("result.accuracy")).And.Contain(Words.Get("result.none")));
            AssertFits("結果");
        }

        [UnityTest]
        public IEnumerator どちらの言語でもOVERLOADを解禁した後の説明が収まる([Values("en", "ja")] string language)
        {
            SeparateRecords.Clear();
            RecordStore.Add(GameMode.Operator, 9, new ScoreEntry(100, true));
            SeparateLanguage.Select(language);
            yield return Open("Menu");
            yield return Tap(_keyboard.enterKey);
            Assert.That(Shown(), Does.Contain(Words.Get("mode.overload.about")));
            AssertFits("難易度選択");
            SeparateRecords.Clear();
        }

        [UnityTest]
        public IEnumerator どちらの言語でも設定画面の文字が収まり重ならない([Values("en", "ja")] string language)
        {
            SeparateLanguage.Select(language);
            yield return Open("Menu");
            yield return Tap(_keyboard.downArrowKey);
            yield return Tap(_keyboard.downArrowKey);
            yield return Tap(_keyboard.enterKey);
            Assert.That(Shown(), Does.Contain(Words.Get("settings.close")));
            AssertFits("設定");
            foreach (var _ in new[] { "SE", "BGM", "打ち方" })
            {
                yield return Tap(_keyboard.downArrowKey);
            }

            yield return Tap(_keyboard.downArrowKey);
            yield return Tap(_keyboard.enterKey);
            Assert.That(Shown(), Does.Contain(Words.Get("settings.key.wait")));
            AssertFits("キーを待つ間");
            yield return Tap(_keyboard.enterKey);
            Assert.That(Shown(), Does.Contain(Words.Get("settings.key.refused")));
            AssertFits("使えないキー");
            yield return Tap(_keyboard.escapeKey);

            // 名前の一番長いキー
            KeyBindings.Choose(KeyRole.Dot, "numpadMultiply");
            KeyBindings.Choose(KeyRole.Dash, "printScreen");
            yield return Tap(_keyboard.upArrowKey);
            yield return Tap(_keyboard.enterKey);
            Assert.That(Shown(), Does.Contain(Words.Get("settings.keying.two_about")).And.Contain("PRINT"));
            AssertFits("2キー");
        }

        private static void AssertFits(string screen)
        {
            Canvas.ForceUpdateCanvases();
            var texts = Object.FindObjectsByType<TMP_Text>().Where(text => text.text.Trim() != "" && text.canvasRenderer.GetAlpha() > 0).ToArray();
            Assert.That(texts, Is.Not.Empty);
            var areas = texts.Select(Area).ToArray();
            for (var i = 0; i < texts.Length; i++)
            {
                var where = $"{screen} の「{texts[i].text}」";
                Assert.That(texts[i].textInfo.lineCount, Is.EqualTo(texts[i].text.Split('\n').Length), $"{where} が途中で折り返す");
                var own = Area(texts[i].rectTransform);
                Assert.That(areas[i].yMin > own.yMin - Slack && areas[i].yMax < own.yMax + Slack, Is.True, $"{where} が枠の上下にはみ出す {areas[i]} 枠 {own}");
                var button = texts[i].GetComponentInParent<MenuButton>();
                var limit = button != null ? Area((RectTransform)button.transform) : new Rect(0, 0, Screen.width, Screen.height);
                Assert.That(limit.Contains(areas[i].min) && limit.Contains(areas[i].max), Is.True, $"{where} がはみ出す {areas[i]} 範囲 {limit}");
                for (var j = 0; j < i; j++)
                {
                    Assert.That(areas[i].Overlaps(areas[j]), Is.False, $"{where} が「{texts[j].text}」と重なる");
                }
            }
        }

        /// <summary>文字が実際に描かれる範囲</summary>
        private static Rect Area(TMP_Text text)
        {
            text.ForceMeshUpdate();
            var min = text.transform.TransformPoint(text.textBounds.min);
            var max = text.transform.TransformPoint(text.textBounds.max);
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        private static Rect Area(RectTransform area)
        {
            var corners = new Vector3[4];
            area.GetWorldCorners(corners);
            return Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
        }

        private static string StartupLanguage()
        {
            return LocalizationSettings.Instance.EvaluateStartupLocale(null).Code;
        }

        private static string Selected()
        {
            return EventSystem.current.currentSelectedGameObject.GetComponent<MenuButton>().Label;
        }

        private static string Shown()
        {
            return string.Join("\n", Object.FindObjectsByType<TMP_Text>().Select(text => text.text));
        }

        private static IEnumerator Open(string scene)
        {
            yield return SceneManager.LoadSceneAsync(scene);
            yield return Frames(3);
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
            yield return Frames(3);
            Release(button);
            yield return Frames(3);
        }

        /// <summary>OS の言語を決めた値にしたもの</summary>
        private sealed class FixedSystem : SystemLocaleSelector
        {
            private readonly string _code;

            public FixedSystem(string code)
            {
                _code = code;
            }

            protected override CultureInfo GetSystemCulture()
            {
                return CultureInfo.GetCultureInfo(_code);
            }
        }
    }
}
