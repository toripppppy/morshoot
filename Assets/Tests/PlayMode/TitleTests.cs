using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Morshoot.Core;
using Morshoot.Game;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Morshoot.Tests
{
    /// <summary>タイトルの見せ方を、実際のシーンで確かめる。ボタンの操作は MenuTests で確かめる。</summary>
    public class TitleTests : SteadyInputTestFixture
    {
        private LineWord _word;
        private GameTuning _tuning;
        private float _opened;

        public override void Setup()
        {
            base.Setup();

            // 1周が長いため、フレームの数を半分にして速く終える
            Time.captureDeltaTime = 1 / 30f;
        }

        [UnityTest]
        public IEnumerator 題名は回って現れ左から倒され散ってまた現れる()
        {
            var sounds = new List<Sound>();
            var player = Object.FindAnyObjectByType<SoundPlayer>();
            player.Played += sounds.Add;
            yield return OpenTitle();
            Assert.That(Shown(), Is.Empty, "始まりは何も出ない");

            // 回る間も画面に収まり、ボタンに隠れない
            var start = Object.FindObjectsByType<MenuButton>().Single(button => button.Label == "START");
            var corners = new Vector3[4];
            ((RectTransform)start.transform).GetWorldCorners(corners);
            while (Age < _tuning.TitlePause + _tuning.BossChangeTime)
            {
                foreach (var line in _word.GetComponentsInChildren<LineRenderer>())
                {
                    var (min, max) = (Camera.main.WorldToScreenPoint(line.bounds.min), Camera.main.WorldToScreenPoint(line.bounds.max));
                    Assert.That(min.x > 0 && min.y > corners[1].y && max.x < Screen.width && max.y < Screen.height, Is.True, $"{Age:0.00}秒 {min} {max}");
                }

                yield return null;
            }

            yield return null;
            Assert.That(Shown(), Is.EqualTo("MORSHOOT"));
            Assert.That(Fallen(), Is.Empty);
            var look = Look();

            // 左から1文字ずつ縮む
            var fallen = "";
            while (Shown() != "")
            {
                Assert.That(Age, Is.LessThan(_tuning.TitleDefeatTime + 0.1f), "時間どおりに倒し終わらない");
                Assert.That(Fallen(), Does.StartWith(fallen));
                fallen = Fallen();
                Assert.That("MORSHOOT", Does.StartWith(fallen), "左から順に倒れる");
                yield return null;
            }

            Assert.That(fallen, Is.EqualTo("MORSHOO"), "最後の文字が倒れると、まとめて散る");
            Assert.That(Age, Is.EqualTo(_tuning.TitleDefeatTime).Within(0.1f));
            Assert.That(Object.FindObjectsByType<DefeatEffect>(), Has.Length.EqualTo(8));

            var scattered = Age;
            while (Shown() != "MORSHOOT")
            {
                Assert.That(Age - scattered, Is.LessThan(_tuning.TitleRestTime + _tuning.BossChangeTime), "復活しない");
                yield return null;
            }

            Assert.That(Age - scattered, Is.GreaterThan(_tuning.TitleRestTime));
            Assert.That(Object.FindObjectsByType<DefeatEffect>(), Is.Empty);
            _opened += _tuning.TitleDefeatTime + _tuning.TitleRestTime - _tuning.TitlePause;
            while (Age < _tuning.TitlePause + _tuning.BossChangeTime + 0.1f)
            {
                yield return null;
            }

            Assert.That(Look(), Is.EqualTo(look), "前の周と同じ姿に戻る");
            player.Played -= sounds.Add;
            Assert.That(sounds, Is.Empty, "音は鳴らさない");
        }

        [UnityTest]
        public IEnumerator 自機は下で狙う文字の真下から撃ち弾は上がって着き符号は撃った分だけ黄色くなる()
        {
            const string word = "MOR";
            var letters = word.Select(MorseCode.Notation).ToArray();
            yield return OpenTitle();
            var ship = GameObject.Find("Ship").transform;
            var corners = new Vector3[4];
            ((RectTransform)Object.FindObjectsByType<MenuButton>().Single(button => button.Label == "TUTORIAL").transform).GetWorldCorners(corners);
            var heights = new Dictionary<Transform, float>();
            var arrived = new HashSet<Transform>();
            while (Fallen() != word)
            {
                Assert.That(Age, Is.LessThan(_tuning.TitleDefeatTime), "進まない");

                // 符号の色は LateUpdate で変わるため、前のフレームまでに撃った数と比べる
                var fired = heights.Count;
                foreach (var line in ship.GetComponentsInChildren<LineRenderer>().Where(line => line.enabled))
                {
                    for (var i = 0; i < line.positionCount; i++)
                    {
                        var at = Camera.main.WorldToScreenPoint(line.transform.TransformPoint(line.GetPosition(i)));
                        Assert.That(at.x > 0 && at.y > 0 && at.x < Screen.width && at.y < corners[0].y, Is.True, $"自機が画面の下にいない {at}");
                    }
                }

                var flying = _word.transform.parent.GetComponentsInChildren<LineRenderer>().Where(line => line.name == "Bullet").Select(line => line.transform).ToArray();
                foreach (var bullet in flying)
                {
                    if (!heights.TryGetValue(bullet, out var last))
                    {
                        // 何発目かから、狙う文字を決める
                        var target = 0;
                        for (var rest = heights.Count; target < word.Length && rest >= letters[target].Length; target++)
                        {
                            rest -= letters[target].Length;
                        }

                        Assert.That(bullet.position.x, Is.EqualTo(_word.Letters[target].position.x).Within(0.001f), $"{heights.Count + 1} 発目の横の位置");
                        Assert.That(ship.position.x, Is.EqualTo(bullet.position.x).Within(0.2f), "自機が真下にいない");
                        Assert.That(bullet.position.y - ship.position.y, Is.InRange(0, _tuning.BulletSpeed * Time.deltaTime * 1.01f), "自機から出ていない");
                    }
                    else
                    {
                        // 着いた弾は、消えるフレームの間だけ同じ高さに残って見える
                        Assert.That(bullet.position.y > last || arrived.Add(bullet), Is.True, "弾が上がらない");
                    }

                    Assert.That(bullet.position.y, Is.LessThan(_word.transform.position.y), "文字を通り抜けた");
                    heights[bullet] = bullet.position.y;
                }

                // 符号は左から順に、撃った数だけ黄色い
                if (Age > _tuning.TitlePause + _tuning.BossChangeTime + 0.1f)
                {
                    var colors = _word.GetComponentsInChildren<CodeLabel>().SelectMany(label => label.GetComponentsInChildren<LineRenderer>().OrderBy(line => line.transform.localPosition.x))
                        .Select(line => line.startColor.b < 0.5f).ToArray();
                    Assert.That(colors, Has.Length.EqualTo(22));
                    Assert.That(colors, Is.EqualTo(Enumerable.Range(0, 22).Select(i => i < fired).ToArray()), $"{fired} 発撃った後の符号");
                }

                yield return null;
            }

            // R が縮みきるまでに、S を撃ち始めていてもよい
            Assert.That(heights.Count, Is.GreaterThanOrEqualTo(letters.Sum(code => code.Length)));
        }

        [UnityTest]
        public IEnumerator 設定の奥では続き難易度選択では消え戻ると始めからになる()
        {
            yield return OpenTitle();
            yield return UntilFallen("M");
            Choose("SETTINGS");
            yield return UntilFallen("MO");

            Choose("CLOSE");
            yield return null;
            Assert.That(Fallen(), Does.StartWith("MO"));
            Choose("START");
            yield return null;
            Assert.That(Object.FindObjectsByType<LineRenderer>(), Is.Empty, "弾や文字が残った");

            Choose("TITLE");
            _opened = Time.time;
            yield return null;
            Assert.That(Shown(), Is.Empty);
            while (Age < _tuning.TitlePause + _tuning.BossChangeTime)
            {
                yield return null;
            }

            yield return null;
            Assert.That(Shown(), Is.EqualTo("MORSHOOT"));
            Assert.That(Fallen(), Is.Empty, "もとの大きさで現れる");
        }

        [UnityTest]
        public IEnumerator バージョンは右下に出てボタンと重ならない()
        {
            yield return SceneManager.LoadSceneAsync("Menu");
            yield return null;
            var text = Object.FindAnyObjectByType<VersionLabel>().GetComponent<TMP_Text>();
            Assert.That(text.text, Is.EqualTo("ver." + Application.version));
            Assert.That(text.text, Does.StartWith("ver.demo."), "Demo 版と分かる");

            text.ForceMeshUpdate();
            Vector2 min = text.transform.TransformPoint(text.textBounds.min);
            Vector2 max = text.transform.TransformPoint(text.textBounds.max);
            Assert.That(min.x > Screen.width * 0.7f && min.y > 0 && max.x < Screen.width && max.y < Screen.height * 0.1f, Is.True, $"{min} {max}");
            var corners = new Vector3[4];
            foreach (var button in Object.FindObjectsByType<MenuButton>())
            {
                ((RectTransform)button.transform).GetWorldCorners(corners);
                Assert.That(corners[2].x < min.x || corners[0].y > max.y, Is.True, button.Label);
            }
        }

        private float Age => Time.time - _opened;

        /// <summary>見えている文字。左から並べる。</summary>
        private string Shown()
        {
            return string.Concat(_word.Letters.Where(letter => letter.gameObject.activeInHierarchy).Select(letter => letter.name));
        }

        /// <summary>並んだ後に、縮みきった文字。左から並べる。</summary>
        private string Fallen()
        {
            var size = _word.Scale * _tuning.FallenScale;
            return Age < _tuning.TitlePause + _tuning.BossChangeTime
                ? ""
                : string.Concat(_word.Letters.Where(letter => letter.gameObject.activeInHierarchy && letter.localScale.x < size + 0.01f).Select(letter => letter.name));
        }

        /// <summary>題名の線の、長さと太さと符号の色</summary>
        private string Look()
        {
            return string.Join("\n", _word.GetComponentsInChildren<LineRenderer>().Select(line => $"{line.bounds.size:0.00} {line.widthMultiplier:0.000} {line.startColor}"));
        }

        private IEnumerator UntilFallen(string letters)
        {
            while (Fallen() != letters)
            {
                Assert.That(Age, Is.LessThan(_tuning.TitleDefeatTime), $"{letters} まで進まない");
                yield return null;
            }
        }

        private static void Choose(string label)
        {
            Object.FindObjectsByType<MenuButton>().Single(button => button.Label == label).GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
        }

        private IEnumerator OpenTitle()
        {
            yield return SceneManager.LoadSceneAsync("Menu");
            _opened = Time.time;
            _word = Object.FindAnyObjectByType<LineWord>();
            _tuning = Resources.FindObjectsOfTypeAll<GameTuning>().Single();
            yield return null;
        }
    }
}
