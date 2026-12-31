using System.Collections;
using System.Collections.Generic;
using System.IO;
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
    /// <summary>バディが打鍵と結果に合わせて動き、案内の横や画面の右上に収まることを確かめる。</summary>
    public class BuddyTests : SteadyInputTestFixture
    {
        private Keyboard _keyboard;
        private Image _buddy;
        private PlayerBody _player;
        private EnemySpawner _spawner;
        private GameSession _session;
        private GameTuning _tuning;

        public override void TearDown()
        {
            StageChoice.Index = 0;
            StageChoice.ChosenMode = null;
            base.TearDown();
        }

        [UnityTest]
        public IEnumerator 押すと沈み境界を過ぎると震え離すと戻る([Values] bool automated)
        {
            yield return Open();
            yield return Wait(_tuning.BuddyCallTime);
            Assert.That(Idle(), Does.Contain(Shown()));
            Press(automated, true);
            yield return Frames(2);
            Assert.That(Shown(), Is.EqualTo("press"));
            var seen = new HashSet<string>();
            yield return Wait(_tuning.DashThreshold);
            yield return Watch(0.4f, seen);
            Assert.That(seen, Is.EquivalentTo(new[] { "press", "hold" }));
            Press(automated, false);
            yield return Frames(2);
            Assert.That(new[] { "press", "hold" }, Does.Not.Contain(Shown()));
        }

        [UnityTest]
        public IEnumerator ごく短い1打でも沈んだことが見える()
        {
            yield return Open();
            Press(true, true);
            Press(true, false);
            yield return Frames(2);
            Assert.That(Shown(), Is.EqualTo("press"));
        }

        [UnityTest]
        public IEnumerator 倒すと跳ねて喜び次の案内に移りいつでも打鍵を優先する()
        {
            yield return Open();
            yield return Under();
            yield return Tap();
            yield return Wait(0.1f);
            var seen = new HashSet<string>();
            yield return Watch(0.5f, seen);
            Assert.That(seen, Is.EquivalentTo(new[] { "happy", "jump" }));
            Press(_keyboard.spaceKey);
            yield return Frames(2);
            Assert.That(Shown(), Is.EqualTo("press"));
            Release(_keyboard.spaceKey);

            yield return Wait(_tuning.BuddyJoyTime);
            seen.Clear();
            yield return Watch(_tuning.BuddyCallTime / 2, seen);
            Assert.That(seen, Is.EquivalentTo(new[] { "call", "look" }), "喜んだ後に、次の案内を知らせない");
        }

        [UnityTest]
        public IEnumerator 誤ると驚いてからふだんに戻る()
        {
            yield return Open();
            yield return Under();
            yield return Wait(_tuning.BuddyCallTime);
            Press(_keyboard.spaceKey);
            yield return Wait(_tuning.DashThreshold + 0.05f);
            Release(_keyboard.spaceKey);
            yield return Wait(0.1f);
            Assert.That(Shown(), Is.EqualTo("oops"));
            yield return Wait(_tuning.BuddyOopsTime);
            Assert.That(Idle(), Does.Contain(Shown()));
        }

        [UnityTest]
        public IEnumerator 長く押し続けても結果は離してから見せる()
        {
            yield return Open();
            yield return Under();
            Press(_keyboard.spaceKey);
            yield return Wait(_tuning.DashThreshold + _tuning.BuddyOopsTime + 0.2f);
            Release(_keyboard.spaceKey);
            yield return Wait(0.1f);
            Assert.That(Shown(), Is.EqualTo("oops"));
        }

        [UnityTest]
        public IEnumerator 長く押し続けて倒しても喜んでから次の案内を知らせる()
        {
            yield return Open();
            yield return Under();
            yield return Tap();
            yield return Wait(_tuning.BuddyJoyTime + _tuning.BuddyCallTime);
            yield return Under();
            Assert.That(_spawner.Enemies.First().Letter, Is.EqualTo('T'));
            Press(_keyboard.spaceKey);
            yield return Wait(_tuning.DashThreshold + _tuning.BuddyJoyTime + _tuning.BuddyCallTime + 0.2f);
            Release(_keyboard.spaceKey);
            yield return Wait(0.1f);
            var seen = new HashSet<string>();
            yield return Watch(0.5f, seen);
            Assert.That(seen, Is.EquivalentTo(new[] { "happy", "jump" }));
            yield return Wait(_tuning.BuddyJoyTime - 0.5f);
            seen.Clear();
            yield return Watch(_tuning.BuddyCallTime / 2, seen);
            Assert.That(seen, Is.EquivalentTo(new[] { "call", "look" }));
        }

        [UnityTest]
        public IEnumerator 押している途中で取り消されるとつまみが戻る()
        {
            yield return Open();
            Press(true, true);
            yield return Frames(2);
            Assert.That(Shown(), Is.EqualTo("press"));
            _player.GetComponent<KeyInput>().IsAutomated = false;
            yield return Wait(_tuning.DashThreshold + 0.1f);
            var seen = new HashSet<string>();
            yield return Watch(0.3f, seen);
            Assert.That(seen, Does.Not.Contain("press").And.Not.Contain("hold"));
        }

        [UnityTest]
        public IEnumerator 画面の解像度が変わってもドットは整数ピクセルにそろう([Values(0.42f, 0.7f, 1.33f)] float scale)
        {
            yield return Open();
            Resize(16f / 9, scale);
            yield return Frames(3);

            var dot = _buddy.rectTransform.lossyScale.x;
            Assert.That(dot, Is.GreaterThan(0.99f).And.EqualTo(Mathf.Round(dot)).Within(0.001f), "ドットの太さがそろわない");
            var corners = new Vector3[4];
            _buddy.rectTransform.GetWorldCorners(corners);
            foreach (var corner in corners)
            {
                Assert.That(corner.x, Is.EqualTo(Mathf.Round(corner.x)).Within(0.01f), "横の位置がピクセルに合わない");
                Assert.That(corner.y, Is.EqualTo(Mathf.Round(corner.y)).Within(0.01f), "縦の位置がピクセルに合わない");
            }
        }

        [UnityTest]
        public IEnumerator 何もしないと息とまばたきをする()
        {
            yield return Open();
            yield return Wait(_tuning.BuddyCallTime);
            var seen = new HashSet<string>();
            yield return Watch(4, seen);
            Assert.That(seen, Is.EquivalentTo(Idle()));
        }

        [UnityTest]
        public IEnumerator どの画面比でも案内と図と敵と枠に重ならずドットがそろう([Values(21f / 9, 16f / 9, 1, 9f / 16)] float aspect)
        {
            yield return Open();
            Resize(aspect, 1);
            yield return Under();
            yield return Frames(3);

            var buddy = InField(_buddy.rectTransform);
            var guide = InField(Object.FindObjectsByType<TMP_Text>().Single(text => text.name == "Guide").rectTransform);
            Assert.That(buddy.Overlaps(guide), Is.False, "案内と重なる");
            Assert.That(buddy.xMin, Is.GreaterThanOrEqualTo(guide.xMax), "案内の右にいない");
            var field = _tuning.Field;
            Assert.That(buddy.xMax <= field.xMax && buddy.yMax <= field.yMax, Is.True, "枠からはみ出す");
            Assert.That(buddy.yMin, Is.GreaterThan(2 + Enemy.HalfHeight), "敵と重なる");
            foreach (var line in GameObject.Find("Tutorial Diagram").GetComponentsInChildren<LineRenderer>())
            {
                Assert.That(line.bounds.max.x < buddy.xMin || line.bounds.max.y < buddy.yMin, Is.True, "図と重なる");
            }

            var dot = _buddy.rectTransform.lossyScale.x;
            Assert.That(dot, Is.GreaterThanOrEqualTo(1).And.EqualTo(Mathf.Round(dot)).Within(0.001f), "ドットの太さがそろわない");
        }

        [UnityTest]
        public IEnumerator チュートリアルでも本編でも出て結果画面では隠れる([Values(StageChoice.Tutorial, 0)] int stage)
        {
            yield return Open(stage);
            Assert.That(_buddy.enabled, Is.True);
            if (stage == StageChoice.Tutorial)
            {
                _session.CompleteTutorial();
            }
            else
            {
                var life = _player.Life;
                for (var start = Time.time; !_session.IsOver && Time.time - start < 5;)
                {
                    life.TakeHit(Time.time + ((10 - life.Remaining) * 100));
                    yield return null;
                }
            }

            yield return Frames(3);
            Assert.That(_session.IsOver, Is.True);
            Assert.That(_buddy.enabled, Is.False, "結果画面に残っている");
        }

        [UnityTest]
        public IEnumerator 本編でも始まりを知らせ打鍵と撃破と誤りに同じように反応する()
        {
            yield return Open(0);
            var seen = new HashSet<string>();
            yield return Watch(_tuning.BuddyCallTime / 2, seen);
            Assert.That(seen, Is.EquivalentTo(new[] { "call", "look" }), "ステージの始まりを知らせない");
            yield return Wait(_tuning.BuddyCallTime / 2);
            Assert.That(Idle(), Does.Contain(Shown()));

            _spawner.Begin(StageScript.Parse("speed 0.1\n60 E straight 0.5"));
            _spawner.Spawn('E', new Vector2(0, 2));
            _player.transform.position = new Vector3(0, -4);
            yield return Frames(3);
            Press(_keyboard.spaceKey);
            yield return Frames(2);
            Assert.That(Shown(), Is.EqualTo("press"));
            seen.Clear();
            yield return Wait(_tuning.DashThreshold);
            yield return Watch(0.3f, seen);
            Assert.That(seen, Is.EquivalentTo(new[] { "press", "hold" }));
            Release(_keyboard.spaceKey);
            yield return Wait(0.1f);
            Assert.That(Shown(), Is.EqualTo("oops"));

            yield return Tap();
            yield return Wait(0.1f);
            seen.Clear();
            yield return Watch(0.5f, seen);
            Assert.That(seen, Is.EquivalentTo(new[] { "happy", "jump" }));
        }

        [UnityTest]
        public IEnumerator ボスを倒した演出の間も背景に溶けず終わると白に戻る()
        {
            yield return Open(0);
            _spawner.Begin(StageScript.Parse("speed 0.1\n60 E straight 0.5"));
            var finale = Object.FindAnyObjectByType<Finale>();
            finale.Begin();
            yield return null;
            Assert.That(finale.IsPlaying, Is.True);
            Assert.That(Camera.main.backgroundColor.grayscale, Is.GreaterThan(0.9f), "背景が白くなっていない");
            Assert.That(_buddy.color.grayscale, Is.LessThan(0.5f), "白い背景に溶けている");
            Assert.That(_buddy.color.a, Is.EqualTo(1));

            yield return Wait(_tuning.ShatterTime + 0.1f);
            Assert.That(finale.IsDone, Is.True);
            Assert.That(_buddy.color, Is.EqualTo(Color.white));
        }

        [UnityTest]
        public IEnumerator 本編では右上にいて得点の表示がその下に並び縦長では隠れる(
            [Values(21f / 9, 16f / 9, 4f / 3, 9f / 16)] float aspect, [Values(0.42f, 1)] float scale)
        {
            yield return Open(0);
            Resize(aspect, scale);
            yield return Frames(3);
            Assert.That(_buddy.enabled, Is.EqualTo(aspect > 1));
            if (aspect < 1)
            {
                yield break;
            }

            var screen = (RectTransform)_buddy.canvas.rootCanvas.transform;
            var field = FieldCamera.SizeOnCanvas(_tuning.Field.size, Camera.main, screen).x / 2;
            var corners = new Vector3[4];
            _buddy.rectTransform.GetWorldCorners(corners);
            var (min, max) = (screen.InverseTransformPoint(corners[0]), screen.InverseTransformPoint(corners[2]));
            Assert.That(min.x, Is.GreaterThan(field), "枠に重なっている");
            Assert.That(min.y, Is.GreaterThan(0), "画面の上半分にいない");
            Assert.That(max.x <= screen.rect.xMax && max.y <= screen.rect.yMax, Is.True, "画面からはみ出している");

            var status = Object.FindObjectsByType<TMP_Text>().Single(text => text.name == "Status");
            status.rectTransform.GetWorldCorners(corners);
            var top = screen.InverseTransformPoint(corners[1]).y;
            Assert.That(top, Is.LessThan(min.y), "得点の表示に重なっている");
            Assert.That(top - status.preferredHeight, Is.GreaterThan(screen.rect.yMin), "得点の表示が画面の下にはみ出している");
            if (aspect > 1.5f)
            {
                var pixels = (min.x - screen.InverseTransformPoint(corners[0]).x) * scale;
                Assert.That(pixels, Is.EqualTo(0).Within(1), "得点の表示と左端がそろわない");
            }

            var dot = _buddy.rectTransform.lossyScale.x;
            Assert.That(dot, Is.GreaterThan(0.99f).And.EqualTo(Mathf.Round(dot)).Within(0.001f), "ドットの太さがそろわない");
        }

        [Test]
        public void どのコマも同じ大きさの白1色の絵でぼかさずに出す()
        {
            var paths = Directory.GetFiles("Assets/Sprites/Buddy", "*.png");
            Assert.That(paths, Has.Length.EqualTo(10));
            var contents = new HashSet<string>();
            foreach (var path in paths)
            {
                var image = new Texture2D(2, 2);
                Assert.That(image.LoadImage(File.ReadAllBytes(path)), Is.True);
                Assert.That((image.width, image.height), Is.EqualTo((32, 32)), path);
                Assert.That(image.GetPixels32().All(dot => dot.a == 0 || (dot.r == 255 && dot.g == 255 && dot.b == 255 && dot.a == 255)), Is.True, path);
                contents.Add(string.Concat(image.GetPixels32().Select(dot => dot.a == 0 ? '.' : '#')));
                Object.DestroyImmediate(image);
                Assert.That(UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(path).texture.filterMode, Is.EqualTo(FilterMode.Point), path);
            }

            Assert.That(contents, Has.Count.EqualTo(10), "同じ絵のコマがある");
        }

        private static string[] Idle()
        {
            return new[] { "open", "breathe", "closed" };
        }

        private static IEnumerator Frames(int count)
        {
            for (var i = 0; i < count; i++)
            {
                yield return null;
            }
        }

        private static IEnumerator Wait(float seconds)
        {
            for (var end = Time.time + seconds; Time.time <= end;)
            {
                yield return null;
            }
        }

        private static Rect InField(RectTransform area)
        {
            var corners = new Vector3[4];
            area.GetWorldCorners(corners);
            var canvas = (RectTransform)area.GetComponentInParent<Canvas>().rootCanvas.transform;

            // ViewportToWorldPoint は、エディタの窓の大きさで丸めの誤差が変わり、接しているだけの枠が重なって見えることがある
            var camera = Camera.main;
            var half = new Vector2(camera.orthographicSize * camera.aspect, camera.orthographicSize);
            var points = new[] { corners[0], corners[2] }.Select(corner => (Vector2)camera.transform.position
                + ((Vector2)canvas.InverseTransformPoint(corner) / (canvas.rect.size / 2) * half)).ToArray();
            return Rect.MinMaxRect(points[0].x, points[0].y, points[1].x, points[1].y);
        }

        private void Resize(float aspect, float scale)
        {
            var canvas = _buddy.canvas.rootCanvas;
            canvas.GetComponent<CanvasScaler>().enabled = false;
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.transform.localScale = Vector3.one * scale;
            ((RectTransform)canvas.transform).sizeDelta = new Vector2(1080 * aspect, 1080);
            Camera.main.aspect = aspect;
        }

        private string Shown()
        {
            return _buddy.sprite.name;
        }

        private IEnumerator Watch(float seconds, HashSet<string> seen)
        {
            for (var end = Time.time + seconds; Time.time <= end;)
            {
                seen.Add(Shown());
                yield return null;
            }
        }

        private void Press(bool automated, bool pressed)
        {
            var key = _player.GetComponent<KeyInput>();
            if (automated)
            {
                if (pressed)
                {
                    key.IsAutomated = true;
                    key.Press(Time.realtimeSinceStartupAsDouble);
                }
                else
                {
                    key.Release(Time.realtimeSinceStartupAsDouble);
                }
            }
            else if (pressed)
            {
                Press(_keyboard.spaceKey);
            }
            else
            {
                Release(_keyboard.spaceKey);
            }
        }

        private IEnumerator Tap()
        {
            Press(_keyboard.spaceKey);
            yield return Frames(2);
            Release(_keyboard.spaceKey);
            yield return Frames(2);
        }

        private IEnumerator Under()
        {
            for (var i = 0; _spawner.Enemies.Count == 0 && i < 100; i++)
            {
                yield return null;
            }

            _player.transform.position = new Vector3(_spawner.Enemies.First().transform.position.x, -4);
            yield return Frames(3);
        }

        private IEnumerator Open(int stage = StageChoice.Tutorial)
        {
            _keyboard = InputSystem.AddDevice<Keyboard>();
            StageChoice.Index = stage;
            yield return SceneManager.LoadSceneAsync("Game");
            yield return Frames(2);
            _buddy = Object.FindAnyObjectByType<Buddy>().GetComponent<Image>();
            _player = Object.FindAnyObjectByType<PlayerBody>();
            _spawner = Object.FindAnyObjectByType<EnemySpawner>();
            _session = Object.FindAnyObjectByType<GameSession>();
            _tuning = Resources.FindObjectsOfTypeAll<GameTuning>().Single();
        }
    }
}
