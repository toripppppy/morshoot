using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Morshoot.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Morshoot.Tests
{
    /// <summary>タイトルの設定画面を開き、キーとマウスで音量を変えられることを確かめる。</summary>
    public class SettingsTests : SteadyInputTestFixture
    {
        private readonly List<Sound> _played = new();
        private SoundPlayer _player;
        private Keyboard _keyboard;
        private Mouse _mouse;

        public override void Setup()
        {
            base.Setup();
            SeparateRecords.Clear();
            SeparateVolume.Clear();
            SeparateKeys.Clear();
            StageChoice.Index = 0;
            StageChoice.ChosenMode = null;
            _keyboard = InputSystem.AddDevice<Keyboard>();
            _mouse = InputSystem.AddDevice<Mouse>();
            _played.Clear();
            _player = Object.FindAnyObjectByType<SoundPlayer>();
            _player.Played += _played.Add;
        }

        public override void TearDown()
        {
            _player.Played -= _played.Add;
            SeparateLanguage.Clear();
            SeparateKeys.Clear();
            SeparateVolume.Clear();
            SeparateRecords.Clear();
            base.TearDown();
        }

        [UnityTest]
        public IEnumerator 上から言語と効果音と音楽と打ち方とキーと閉じるが並び閉じるとタイトルの設定ボタンに戻る()
        {
            yield return OpenSettings();
            var order = Object.FindObjectsByType<MenuItem>().OrderByDescending(item => item.transform.position.y).Select(item => item.Label);
            Assert.That(order, Is.EqualTo(new[] { "LANGUAGE: ENGLISH", "SE", "BGM", "KEYING: 1 KEY", "KEY: SPACE", "CLOSE" }));
            foreach (var label in new[] { "LANGUAGE: ENGLISH", "SE", "BGM", "KEYING: 1 KEY", "KEY: SPACE", "CLOSE" })
            {
                Assert.That(Selected(), Is.EqualTo(label));
                Assert.That(Object.FindObjectsByType<MenuItem>().Single(item => item.Frame > 4).Label, Is.EqualTo(label), "選んだものの枠だけを太くする");
                yield return Tap(_keyboard.downArrowKey);
            }

            yield return Tap(_keyboard.enterKey);
            Assert.That(Selected(), Is.EqualTo("SETTINGS"));
            yield return Tap(_keyboard.enterKey);
            Assert.That(Selected(), Is.EqualTo("LANGUAGE: ENGLISH"));
            yield return Tap(_keyboard.escapeKey);
            Assert.That(Selected(), Is.EqualTo("SETTINGS"));
            Assert.That(Object.FindObjectsByType<VolumeSlider>(), Is.Empty);
        }

        [UnityTest]
        public IEnumerator 左右のキーで別々に変わり端で止まり次の起動でも残る()
        {
            yield return OpenSettings();
            yield return Tap(_keyboard.downArrowKey);
            Assert.That((Shown("SE"), Shown("BGM")), Is.EqualTo(("10", "10")), "最初は一番大きい");
            yield return Tap(_keyboard.rightArrowKey);
            Assert.That(Shown("SE"), Is.EqualTo("10"));
            _played.Clear();
            for (var i = 0; i < 3; i++)
            {
                yield return Tap(_keyboard.leftArrowKey);
            }

            Assert.That((Shown("SE"), Shown("BGM")), Is.EqualTo(("7", "10")));
            Assert.That(_played, Is.EqualTo(Enumerable.Repeat(Sound.MenuClick, 3)), "変えるたびに、新しい大きさを聞かせる");
            _played.Clear();
            yield return Tap(_keyboard.downArrowKey);
            for (var i = 0; i < 11; i++)
            {
                yield return Tap(_keyboard.leftArrowKey);
            }

            Assert.That((Shown("SE"), Shown("BGM")), Is.EqualTo(("7", "0")));
            Assert.That(_played, Is.Empty);

            // 保存先を設定し直すと、起動したときと同じく保存から読む
            VolumeStore.Key = SeparateVolume.Key;
            yield return OpenSettings();
            Assert.That((Shown("SE"), Shown("BGM")), Is.EqualTo(("7", "0")));
            Assert.That(SliderOf("SE").value, Is.EqualTo(7));
        }

        [UnityTest]
        public IEnumerator マウスでつまみを引け見出しを押しても音量は変わらず後ろのボタンは押せない()
        {
            yield return SceneManager.LoadSceneAsync("Menu");
            yield return Frames(3);
            var start = Object.FindObjectsByType<MenuButton>().Single(button => button.Label == "START").transform.position;
            yield return Click(Object.FindObjectsByType<MenuButton>().Single(button => button.Label == "SETTINGS").transform.position);
            Assert.That(Selected(), Is.EqualTo("LANGUAGE: ENGLISH"));

            var (left, right) = Ends("BGM");
            Set(_mouse.position, right);
            yield return Frames(2);
            Press(_mouse.leftButton);
            yield return Frames(2);
            Set(_mouse.position, Vector2.Lerp(left, right, 0.5f));
            yield return Frames(2);
            Assert.That(Shown("BGM"), Is.EqualTo("5"));

            // 引いたままほかの行へずれても、つかんだスライダーを動かし続ける
            Set(_mouse.position, new Vector2(left.x, Ends("SE").Left.y));
            yield return Frames(2);
            Assert.That((Shown("SE"), Shown("BGM"), Selected()), Is.EqualTo(("10", "0", "BGM")));
            Release(_mouse.leftButton);
            yield return Frames(2);

            yield return Click(LabelOf("SE"));
            Assert.That(Shown("SE"), Is.EqualTo("10"));
            yield return Click(start);
            yield return Click(new Vector2(2, 2));
            Assert.That(Object.FindObjectsByType<VolumeSlider>(), Has.Length.EqualTo(2), "後ろのボタンを押せている");
            yield return Click(Object.FindObjectsByType<MenuButton>().Single(button => button.Label == "CLOSE").transform.position);
            Assert.That(Selected(), Is.EqualTo("SETTINGS"));
        }

        [UnityTest]
        public IEnumerator 打ち方を切り替えると説明とキーの数が変わり次の起動でも残る()
        {
            yield return OpenKeying();
            Assert.That(Labels(), Is.EqualTo(new[] { "KEY: SPACE" }));
            Assert.That(About(), Is.EqualTo(Words.Get("settings.keying.one_about")));
            yield return Tap(_keyboard.enterKey);
            Assert.That(Selected(), Is.EqualTo("KEYING: 2 KEYS"));
            Assert.That(Labels(), Is.EqualTo(new[] { "DOT: N", "DASH: M" }));
            Assert.That(About(), Is.EqualTo(Words.Get("settings.keying.two_about")));

            // 横に並んだ2つを、どちらも選べる
            yield return Tap(_keyboard.downArrowKey);
            Assert.That(Selected(), Is.EqualTo("DOT: N"));
            yield return Tap(_keyboard.rightArrowKey);
            Assert.That(Selected(), Is.EqualTo("DASH: M"));
            yield return Tap(_keyboard.leftArrowKey);
            Assert.That(Selected(), Is.EqualTo("DOT: N"));
            yield return Tap(_keyboard.downArrowKey);
            Assert.That(Selected(), Is.EqualTo("CLOSE"));

            yield return OpenKeying();
            Assert.That(Selected(), Is.EqualTo("KEYING: 2 KEYS"));
            yield return Tap(_keyboard.enterKey);
            Assert.That(Labels(), Is.EqualTo(new[] { "KEY: SPACE" }));
        }

        [UnityTest]
        public IEnumerator 押したキーに決まり打ち方ごとに次の起動でも残る()
        {
            yield return OpenKeying();
            yield return Tap(_keyboard.downArrowKey);
            yield return Tap(_keyboard.enterKey);
            Assert.That(About(), Is.EqualTo(Words.Get("settings.key.wait")));
            Assert.That(Labels(), Is.EqualTo(new[] { "KEY: SPACE" }), "決定に使ったキーを受け取った");
            _played.Clear();
            yield return Tap(_keyboard.jKey);
            Assert.That(Labels(), Is.EqualTo(new[] { "KEY: J" }));
            Assert.That(About(), Is.EqualTo(Words.Get("settings.keying.one_about")));
            Assert.That(_played, Is.EqualTo(new[] { Sound.MenuClick }));

            yield return OpenKeying();
            yield return Tap(_keyboard.enterKey);
            Assert.That(Labels(), Is.EqualTo(new[] { "DOT: N", "DASH: M" }), "1キーのキーを変えたら、2キーも変わった");
            yield return Tap(_keyboard.downArrowKey);
            yield return Tap(_keyboard.enterKey);
            yield return Tap(_keyboard.mKey);
            Assert.That(Labels(), Is.EqualTo(new[] { "DOT: M", "DASH: N" }), "同じキーを選んでも入れ替わらない");
        }

        [UnityTest]
        public IEnumerator 使えないキーでは待ち続けEscと東ボタンでは変えずにやめる()
        {
            var gamepad = InputSystem.AddDevice<Gamepad>();
            yield return OpenKeying();
            yield return Tap(_keyboard.downArrowKey);
            yield return Tap(_keyboard.enterKey);
            foreach (var key in new[] { _keyboard.upArrowKey, _keyboard.sKey, _keyboard.enterKey, _keyboard.leftShiftKey })
            {
                yield return Tap(key);
                Assert.That(About(), Is.EqualTo(Words.Get("settings.key.refused")), key.name);
                Assert.That(Selected(), Is.EqualTo("KEY: SPACE"), $"{key.name} でメニューが動いた");
            }

            foreach (var cancel in new[] { _keyboard.escapeKey, gamepad.buttonEast })
            {
                yield return Tap(cancel);
                Assert.That(Labels(), Is.EqualTo(new[] { "KEY: SPACE" }), "設定まで閉じた");
                Assert.That(About(), Is.EqualTo(Words.Get("settings.keying.one_about")));
                yield return Tap(_keyboard.upArrowKey);
                Assert.That(Selected(), Is.EqualTo("KEYING: 1 KEY"), "やめた後にメニューが動かない");
                yield return Tap(_keyboard.downArrowKey);
                yield return Tap(_keyboard.enterKey);
                Assert.That(About(), Is.EqualTo(Words.Get("settings.key.wait")));
            }

            yield return Tap(_keyboard.escapeKey);
            yield return Tap(_keyboard.escapeKey);
            Assert.That(Selected(), Is.EqualTo("SETTINGS"));
        }

        [UnityTest]
        public IEnumerator Spaceを選んでも続けて決定されず待つ間はほかのボタンも押せない()
        {
            yield return OpenKeying();
            yield return Tap(_keyboard.downArrowKey);
            yield return Tap(_keyboard.spaceKey);
            yield return Click(Object.FindObjectsByType<MenuButton>().Single(button => button.Label == "CLOSE").transform.position);
            Assert.That((About(), Selected()), Is.EqualTo((Words.Get("settings.key.wait"), "KEY: SPACE")), "待つ間にマウスが効いた");
            Press(_keyboard.spaceKey);
            yield return Frames(20);
            Assert.That(About(), Is.EqualTo(Words.Get("settings.keying.one_about")));
            yield return Tap(_keyboard.upArrowKey);
            Assert.That(Selected(), Is.EqualTo("KEY: SPACE"), "決めたキーを離す前に、メニューが動いた");
            Release(_keyboard.spaceKey);
            yield return Frames(5);
            yield return Tap(_keyboard.upArrowKey);
            Assert.That(Selected(), Is.EqualTo("KEYING: 1 KEY"), "離した後にメニューが動かない");
            Assert.That(About(), Is.EqualTo(Words.Get("settings.keying.one_about")), "もう一度決定された");
            yield return Click(Object.FindObjectsByType<MenuButton>().Single(button => button.Label == "CLOSE").transform.position);
            Assert.That(Selected(), Is.EqualTo("SETTINGS"), "決めた後にマウスが効かない");
        }

        [UnityTest]
        public IEnumerator 言語を切り替えると打ち方とキーの表示も変わる()
        {
            yield return OpenSettings();
            yield return Tap(_keyboard.enterKey);
            Assert.That(Object.FindObjectsByType<MenuButton>().Select(button => button.Label), Does.Contain("入力: 1キー").And.Contain("キー: SPACE"));
            Assert.That(About(), Does.Contain("短く"));
        }

        [UnityTest]
        public IEnumerator 効果音の音量は信号音にも効き音楽の音量とは別々に働く()
        {
            var tuning = Resources.FindObjectsOfTypeAll<GameTuning>().Single();
            VolumeStore.Choose(VolumeKind.Effects, 5);
            VolumeStore.Choose(VolumeKind.Music, 2);
            yield return SceneManager.LoadSceneAsync("Game");
            yield return Frames(3);
            var sources = _player.GetComponents<AudioSource>();
            var effects = sources.Single(source => source.clip == null);
            SoundPlayer.Play(Sound.LetterBreak);
            var tone = Object.FindAnyObjectByType<Sidetone>().GetComponent<AudioSource>();
            Press(_keyboard.spaceKey);
            yield return Frames(3);
            Assert.That(effects.volume, Is.EqualTo(tuning.EffectVolume * 0.5f).Within(0.001f));
            Assert.That(tone.volume, Is.EqualTo(tuning.ToneVolume * 0.5f).Within(0.001f));
            Assert.That(sources.Where(source => source != effects).Select(source => source.volume).ToArray(), Has.Length.EqualTo(2).And.All.EqualTo(tuning.MusicVolume * 0.2f).Within(0.001f));

            VolumeStore.Choose(VolumeKind.Effects, 0);
            SoundPlayer.Play(Sound.LetterBreak);
            yield return Frames(2);
            Assert.That((effects.volume, tone.volume), Is.EqualTo((0f, 0f)));
            Release(_keyboard.spaceKey);
        }

        private static string[] Labels()
        {
            return Object.FindObjectsByType<MenuButton>().Where(button => button.name.EndsWith("Key")).OrderBy(button => button.transform.position.x).Select(button => button.Label).ToArray();
        }

        private static string About()
        {
            return GameObject.Find("About Keying").GetComponent<TMPro.TMP_Text>().text;
        }

        /// <summary>設定画面を開き、打ち方のボタンを選ぶ。</summary>
        private IEnumerator OpenKeying()
        {
            yield return OpenSettings();
            for (var i = 0; i < 3; i++)
            {
                yield return Tap(_keyboard.downArrowKey);
            }
        }

        private static Slider SliderOf(string label)
        {
            return Object.FindObjectsByType<VolumeSlider>().Single(slider => slider.Label == label).GetComponent<Slider>();
        }

        private static string Shown(string label)
        {
            return SliderOf(label).transform.parent.Find("Number").GetComponent<TMPro.TMP_Text>().text;
        }

        private static Vector2 LabelOf(string label)
        {
            return SliderOf(label).transform.parent.Find("Label").position;
        }

        private static (Vector2 Left, Vector2 Right) Ends(string label)
        {
            var corners = new Vector3[4];
            ((RectTransform)SliderOf(label).handleRect.parent).GetWorldCorners(corners);
            return ((corners[0] + corners[1]) / 2, (corners[2] + corners[3]) / 2);
        }

        private static string Selected()
        {
            return EventSystem.current.currentSelectedGameObject.GetComponent<MenuItem>().Label;
        }

        private static IEnumerator Frames(int count)
        {
            for (var i = 0; i < count; i++)
            {
                yield return null;
            }
        }

        private IEnumerator OpenSettings()
        {
            yield return SceneManager.LoadSceneAsync("Menu");
            yield return Frames(3);
            yield return Tap(_keyboard.downArrowKey);
            yield return Tap(_keyboard.downArrowKey);
            yield return Tap(_keyboard.enterKey);
        }

        private IEnumerator Click(Vector2 at)
        {
            Set(_mouse.position, at);
            yield return Frames(2);
            yield return Tap(_mouse.leftButton);
        }

        private IEnumerator Tap(ButtonControl button)
        {
            Press(button);
            yield return Frames(3);
            Release(button);
            yield return Frames(3);
        }
    }
}
