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
using UnityEngine.UI;

namespace Morshoot.Tests
{
    /// <summary>結果画面のボタンと、ステージの移動を確かめる。</summary>
    public class ResultMenuTests : SteadyInputTestFixture
    {
        private Keyboard _keyboard;
        private Gamepad _gamepad;
        private Mouse _mouse;
        private GameSession _session;

        public override void TearDown()
        {
            Time.timeScale = 1;
            StageChoice.Index = 0;
            StageChoice.ChosenMode = null;
            _keyboard = null;
            _gamepad = null;
            _mouse = null;
            base.TearDown();
        }

        [UnityTest]
        public IEnumerator クリアでは次と再挑戦と選択が並び最後のステージとゲームオーバーでは次が出ない()
        {
            yield return Play(0);
            Assert.That(Labels(), Is.Empty, "プレイ中にボタンが出ている");
            yield return Finish(true);
            Assert.That(Labels(), Is.EqualTo(new[] { "NEXT STAGE", "RETRY", "STAGE SELECT" }));
            Assert.That(Selected(), Is.EqualTo("NEXT STAGE"));

            yield return Play(9);
            yield return Finish(true);
            Assert.That(Labels(), Is.EqualTo(new[] { "RETRY", "STAGE SELECT" }));
            Assert.That(Selected(), Is.EqualTo("RETRY"));

            yield return Play(0);
            yield return Finish(false);
            Assert.That(Labels(), Is.EqualTo(new[] { "RETRY", "STAGE SELECT" }));
            Assert.That(Selected(), Is.EqualTo("RETRY"));
        }

        [UnityTest]
        public IEnumerator 決定はEnterとスタートだけで符号のボタンでは進まない([Values] bool gamepad)
        {
            yield return Play(3);
            yield return Finish(true);
            for (var i = 0; i < 3; i++)
            {
                yield return Tap(_keyboard.spaceKey);
                yield return Tap(_gamepad.buttonSouth);
                yield return Tap(_gamepad.buttonEast);
            }

            Assert.That(_session != null, Is.True, "符号のボタンで進んだ");
            yield return Tap(gamepad ? _gamepad.startButton : _keyboard.enterKey);
            AssertPlaying(4);
        }

        [UnityTest]
        public IEnumerator 矢印キーかスティックで選びステージ選択へ戻れる([Values] bool gamepad)
        {
            yield return Play(6);
            yield return Finish(true);
            yield return Tap(gamepad ? _gamepad.dpad.right : _keyboard.rightArrowKey);
            Assert.That(Selected(), Is.EqualTo("RETRY"));
            yield return Tap(gamepad ? _gamepad.leftStick.right : _keyboard.dKey);
            Assert.That(Selected(), Is.EqualTo("STAGE SELECT"));
            yield return Tap(_keyboard.enterKey);
            AssertSelecting(7);
        }

        [UnityTest]
        public IEnumerator マウスで押せる()
        {
            yield return Play(1);
            yield return Finish(true);
            var button = Object.FindObjectsByType<MenuButton>().Single(b => b.Label == "RETRY");
            Set(_mouse.position, button.transform.position);
            yield return Frames(3);
            Assert.That(Selected(), Is.EqualTo("RETRY"));
            yield return Tap(_mouse.leftButton);
            AssertPlaying(1);
        }

        [UnityTest]
        public IEnumerator 移動キーを押したまま終わっても選択はずれず離すと動かせる()
        {
            yield return Play(0);
            Press(_keyboard.rightArrowKey);
            yield return Frames(5);
            yield return Finish(true);
            yield return Frames(90);
            Assert.That(Selected(), Is.EqualTo("NEXT STAGE"));

            Release(_keyboard.rightArrowKey);
            yield return Frames(3);
            yield return Tap(_keyboard.rightArrowKey);
            Assert.That(Selected(), Is.EqualTo("RETRY"));
        }

        [UnityTest]
        public IEnumerator 途中でも終わった後でもEscとセレクトでステージ選択へ戻れる([Values] bool gamepad, [Values] bool finished)
        {
            yield return Play(4);
            if (finished)
            {
                yield return Finish(false);
            }

            yield return Tap(gamepad ? _gamepad.selectButton : _keyboard.escapeKey);
            AssertSelecting(5);
        }

        [UnityTest]
        public IEnumerator 同じフレームに重ねて選んでも最初の行き先だけに進む()
        {
            yield return Play(7);
            yield return Finish(true);
            _session.PlayNext();
            _session.PlayNext();
            _session.LeaveToSelection();
            yield return Frames(3);
            AssertPlaying(8);

            // 取り消された行き先が、後に残らない
            yield return SceneManager.LoadSceneAsync("Menu");
            yield return Frames(3);
            Assert.That(Selected(), Is.EqualTo("START"));
        }

        [UnityTest]
        public IEnumerator ボスの撃破の演出の途中で戻ってもスローのまま残らない()
        {
            yield return Play(0);
            Object.FindAnyObjectByType<Finale>().Begin();
            Assert.That(Time.timeScale, Is.LessThan(1));
            yield return Tap(_keyboard.escapeKey);
            AssertSelecting(1);
            Assert.That(Time.timeScale, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator 慣れは次のステージにも選択画面を通っても引き継ぐ([Values] bool throughSelection)
        {
            StageChoice.ChosenMode = GameMode.Normal;

            // 選択画面から次のステージへ進めるよう、解禁しておく
            RecordStore.Add(GameMode.Normal, 0, new ScoreEntry(100, true));
            yield return Play(0);
            var tuning = Resources.FindObjectsOfTypeAll<GameTuning>().Single();
            MorseCode.TryGet('E', out var code);
            var study = (LetterStudy)typeof(ScoreKeeper).GetField("_study", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(Object.FindAnyObjectByType<ScoreKeeper>());
            for (var i = 0; i < tuning.DefeatsToMaster; i++)
            {
                var target = new CodedTarget(code);
                study.Record(new Shot(MorseSymbol.Dot, target, target.Strike(MorseSymbol.Dot)));
            }

            if (throughSelection)
            {
                yield return Tap(_keyboard.escapeKey);
                yield return Tap(_keyboard.downArrowKey);
                yield return Tap(_keyboard.enterKey);
            }
            else
            {
                // NORMAL では、クリアするとそのまま次へ進む
                Object.FindAnyObjectByType<EnemySpawner>().Begin(StageScript.Parse(""));
                foreach (var enemy in Object.FindAnyObjectByType<EnemySpawner>().Enemies)
                {
                    Object.Destroy(enemy.gameObject);
                }

                for (var start = Time.time; StageChoice.Index == 0 && Time.time - start < 5;)
                {
                    yield return null;
                }

                yield return Frames(5);
            }

            AssertPlaying(1);
            Assert.That(Object.FindAnyObjectByType<ScoreKeeper>().IsMastered('E'), Is.True);
            Assert.That(Object.FindAnyObjectByType<ScoreKeeper>().IsMastered('T'), Is.False);
        }

        [UnityTest]
        public IEnumerator どの画面比でもボタンは画面に収まり結果と符号表に重ならない([Values(21f / 9, 16f / 9, 4f / 3, 1, 9f / 16)] float aspect)
        {
            StageChoice.ChosenMode = GameMode.Learn;
            yield return Play(5);
            foreach (var letter in MorseCode.Letters)
            {
                MorseCode.TryGet(letter, out var code);
                Object.FindAnyObjectByType<ScoreKeeper>().Keying.Record(new Shot(MorseSymbol.Dot, new CodedTarget(code), StrikeResult.Rejected));
            }

            var canvas = Object.FindAnyObjectByType<Hud>().GetComponentInParent<Canvas>();
            canvas.GetComponent<CanvasScaler>().enabled = false;
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.transform.localScale = Vector3.one;
            ((RectTransform)canvas.transform).sizeDelta = new Vector2(1080 * aspect, 1080);
            Camera.main.aspect = aspect;
            yield return Finish(true);
            yield return Frames(3);

            var screen = AreaOf((RectTransform)canvas.transform);
            var table = AreaOf((RectTransform)Object.FindAnyObjectByType<CodeTable>().transform);
            var message = Object.FindObjectsByType<TMP_Text>().Single(text => text.text.Contains("STAGE CLEAR"));
            Assert.That(message.preferredHeight, Is.LessThanOrEqualTo(message.rectTransform.rect.height));
            var buttons = Object.FindObjectsByType<MenuButton>().Select(button => (button.Label, Area: AreaOf((RectTransform)button.transform))).ToArray();
            Assert.That(buttons.Length, Is.EqualTo(3));
            foreach (var (label, area) in buttons)
            {
                Assert.That(area.xMin >= screen.xMin && area.xMax <= screen.xMax && area.yMin >= screen.yMin, Is.True, $"{label} がはみ出している");
                Assert.That(area.Overlaps(table), Is.False, $"{label} が符号表に重なっている");
                Assert.That(area.yMax, Is.LessThanOrEqualTo(AreaOf(message.rectTransform).yMin), $"{label} が結果に重なっている");
                Assert.That(buttons.Count(other => other.Area.Overlaps(area)), Is.EqualTo(1), $"{label} がほかのボタンに重なっている");
            }
        }

        private static Rect AreaOf(RectTransform rect)
        {
            var corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            return Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
        }

        private static string[] Labels()
        {
            return Object.FindObjectsByType<MenuButton>().OrderBy(button => button.transform.position.x).Select(button => button.Label).ToArray();
        }

        private static string Selected()
        {
            var selected = EventSystem.current.currentSelectedGameObject;
            return selected == null ? null : selected.GetComponent<MenuButton>().Label;
        }

        private static void AssertPlaying(int index)
        {
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("Game"));
            Assert.That(StageChoice.Index, Is.EqualTo(index));
            Assert.That(Object.FindAnyObjectByType<GameSession>().IsOver, Is.False);
            Assert.That(Object.FindObjectsByType<TMP_Text>().Any(text => text.text.StartsWith($"STAGE {index + 1}\n")), Is.True);
        }

        private static void AssertSelecting(int number)
        {
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("Menu"));
            Assert.That(Selected(), Is.EqualTo($"STAGE {number}"));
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

        private IEnumerator Play(int index)
        {
            _keyboard ??= InputSystem.AddDevice<Keyboard>();
            _gamepad ??= InputSystem.AddDevice<Gamepad>();
            _mouse ??= InputSystem.AddDevice<Mouse>();
            // クリア画面が出るモードで確かめる
            StageChoice.ChosenMode ??= GameMode.Learn;

            // 実際に遊べるのは、前のステージをクリアした後だけ
            for (var stage = 0; stage < index; stage++)
            {
                RecordStore.Records.MarkCleared(StageChoice.Mode, stage);
            }

            StageChoice.Index = index;
            yield return SceneManager.LoadSceneAsync("Game");
            yield return Frames(2);
            _session = Object.FindAnyObjectByType<GameSession>();
        }

        private IEnumerator Finish(bool cleared)
        {
            if (cleared)
            {
                var spawner = Object.FindAnyObjectByType<EnemySpawner>();
                spawner.Begin(StageScript.Parse(""));
                foreach (var enemy in spawner.Enemies)
                {
                    Object.Destroy(enemy.gameObject);
                }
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
            Assert.That(_session.IsOver, Is.True);
            Assert.That(_session.IsCleared, Is.EqualTo(cleared));
        }
    }
}
