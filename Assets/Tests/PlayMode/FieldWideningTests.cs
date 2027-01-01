using System.Collections;
using System.Linq;
using Morshoot.Core;
using Morshoot.Game;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Morshoot.Tests
{
    /// <summary>長い単語のボスが現れるとき、枠が広がって収まり、左右の表示も外側へ動くことを、実際のシーンで確かめる。</summary>
    public class FieldWideningTests : SteadyInputTestFixture
    {
        private EnemySpawner _spawner;
        private PlayerBody _player;
        private GameTuning _tuning;
        private LineRenderer _frame;

        public override void TearDown()
        {
            StageChoice.ChosenMode = null;
            base.TearDown();
        }

        [UnityTest]
        public IEnumerator 長い単語に組み変わる間に枠が広がり揺れても収まりシーンを読み直すと戻る()
        {
            var keyboard = InputSystem.AddDevice<Keyboard>();
            yield return LoadGame();
            var width = _tuning.Field.width;
            Assert.That(FrameWidth(), Is.EqualTo(width).Within(0.001f));
            _player.enabled = false;
            Object.FindAnyObjectByType<EnemyShots>().enabled = false;
            _spawner.Begin(StageScript.Parse("0 T boss\nMORSHOOT next"));
            _spawner.enabled = true;
            yield return Until(() => _spawner.Enemies.Count == 1);
            var boss = Object.FindAnyObjectByType<Boss>();
            yield return Until(() => boss.transform.position.y <= _tuning.BossStop);
            Assert.That(FrameWidth(), Is.EqualTo(width).Within(0.001f), "短い単語では広がらない");

            _spawner.Enemies.Single().Target.Strike(MorseSymbol.Dash);
            _spawner.Enemies.Single().Shatter();
            var word = boss.GetComponent<WordEnemy>();
            var last = width;
            var widest = 0f;
            while (word.IsChanging)
            {
                yield return null;
                Assert.That(FrameWidth(), Is.GreaterThanOrEqualTo(last));
                widest = Mathf.Max(widest, FrameWidth() - last);
                last = FrameWidth();
            }

            yield return null;
            var wide = _tuning.Field;
            Assert.That(widest, Is.LessThan(0.1f), "一気に広がった");
            Assert.That(wide.width, Is.GreaterThan(width + 1));
            Assert.That(wide.height, Is.EqualTo(12).Within(0.001f), "高さは変えない");
            Assert.That(FrameWidth(), Is.EqualTo(wide.width).Within(0.001f));

            // 右端まで揺れても、文字が枠に収まる。その間に、自機は広がった端まで動ける
            Press(keyboard.rightArrowKey);
            var (right, sway) = (0f, 0f);
            for (var end = Time.time + (_tuning.BossSwayPeriod / 4) + 0.1f; Time.time < end;)
            {
                yield return null;
                right = Mathf.Max(right, word.Parts[^1].transform.position.x + Enemy.HalfHeight);
                sway = Mathf.Max(sway, boss.transform.position.x);
            }

            Assert.That(right, Is.LessThanOrEqualTo(wide.xMax + 0.001f));
            Assert.That(sway, Is.EqualTo(_tuning.BossWideSwayWidth).Within(0.01f));
            Assert.That(_player.transform.position.x, Is.EqualTo(wide.xMax - _tuning.PlayerRadius).Within(0.001f));
            Release(keyboard.rightArrowKey);

            yield return SceneManager.LoadSceneAsync("Menu");
            Assert.That(_tuning.Field.width, Is.EqualTo(width), "メニューに移っても戻らない");
            yield return LoadGame();
            Assert.That(_tuning.Field.width, Is.EqualTo(width), "次の挑戦に持ち越した");
            Assert.That(FrameWidth(), Is.EqualTo(width).Within(0.001f));
        }

        [UnityTest]
        public IEnumerator 枠が広がると左右の表示も外へ動き枠と重ならず画面に収まる(
            [Values(21f / 9, 16f / 9, 4f / 3)] float aspect, [Values(GameMode.Learn, GameMode.Normal)] GameMode mode)
        {
            StageChoice.ChosenMode = mode;
            yield return LoadGame();
            var buddy = Object.FindAnyObjectByType<Buddy>().GetComponent<Image>();
            var board = (RectTransform)Object.FindAnyObjectByType<RunBoard>().transform;
            var status = Object.FindObjectsByType<TMP_Text>().Single(text => text.name == "Status");
            var canvas = buddy.canvas.rootCanvas;
            canvas.GetComponent<CanvasScaler>().enabled = false;
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.transform.localScale = Vector3.one;
            var screen = (RectTransform)canvas.transform;
            screen.sizeDelta = new Vector2(1080 * aspect, 1080);
            Camera.main.aspect = aspect;
            yield return Frames(3);
            var before = (Board: Side(board, screen), Buddy: Side(buddy.rectTransform, screen), Status: Side(status.rectTransform, screen));

            _spawner.WidenField(Boss.Widening(8, _tuning));
            yield return Until(() => _tuning.Widening >= 1.8f);
            yield return Frames(3);
            var after = (Board: Side(board, screen), Buddy: Side(buddy.rectTransform, screen), Status: Side(status.rectTransform, screen));
            var field = FieldCamera.SizeOnCanvas(_tuning.Field.size, Camera.main, screen).x / 2;
            Assert.That(buddy.enabled, Is.True);
            Assert.That(after.Buddy.Left > field && after.Buddy.Right <= screen.rect.xMax, Is.True, $"バディ {after.Buddy} 枠 {field}");
            Assert.That(after.Board.Right < -field && after.Board.Left >= screen.rect.xMin, Is.True, $"得点表 {after.Board} 枠 {field}");
            Assert.That(after.Status.Left + status.preferredWidth, Is.LessThanOrEqualTo(screen.rect.xMax), "得点の表示が画面からはみ出している");

            Assert.That(before.Status.Left, Is.GreaterThan(FieldCamera.SizeOnCanvas(new Vector2(9, 12), Camera.main, screen).x / 2), "広がる前から、得点の表示が枠に重なっている");
            Assert.That(after.Status.Left, Is.GreaterThan(field), "得点の表示が枠に重なっている");
            Assert.That(after.Buddy.Left, Is.GreaterThan(before.Buddy.Left));
            Assert.That(after.Status.Left, Is.GreaterThan(before.Status.Left));
            Assert.That(after.Board.Left, Is.LessThan(before.Board.Left));
            if (aspect > 1.5f)
            {
                // 場所があれば、どれも枠と同じだけ動く
                var moved = FieldCamera.OutwardOnCanvas(_tuning, Camera.main, screen);
                Assert.That(moved, Is.GreaterThan(50));
                Assert.That(after.Buddy.Left - before.Buddy.Left, Is.EqualTo(moved).Within(1));
                Assert.That(after.Status.Left - before.Status.Left, Is.EqualTo(moved).Within(1));
                Assert.That(before.Board.Left - after.Board.Left, Is.EqualTo(moved).Within(1));
            }
        }

        private static (float Left, float Right) Side(RectTransform rect, RectTransform screen)
        {
            var corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            return (screen.InverseTransformPoint(corners[0]).x, screen.InverseTransformPoint(corners[2]).x);
        }

        private float FrameWidth()
        {
            return _frame.GetPosition(2).x - _frame.GetPosition(1).x;
        }

        private static IEnumerator Until(System.Func<bool> condition)
        {
            var start = Time.time;
            while (!condition())
            {
                Assert.That(Time.time - start, Is.LessThan(10), "待っても起きない");
                yield return null;
            }
        }

        private static IEnumerator Frames(int count)
        {
            for (var i = 0; i < count; i++)
            {
                yield return null;
            }
        }

        private IEnumerator LoadGame()
        {
            yield return SceneManager.LoadSceneAsync("Game");
            yield return null;
            _spawner = Object.FindAnyObjectByType<EnemySpawner>();
            _player = Object.FindAnyObjectByType<PlayerBody>();
            _tuning = Resources.FindObjectsOfTypeAll<GameTuning>().Single();
            _frame = Object.FindAnyObjectByType<FieldFrame>().GetComponent<LineRenderer>();
            _spawner.enabled = false;
            foreach (var enemy in _spawner.Enemies)
            {
                Object.Destroy(enemy.gameObject);
            }

            yield return null;
        }
    }
}
