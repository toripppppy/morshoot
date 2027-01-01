using System.Collections;
using System.Linq;
using Morshoot.Core;
using Morshoot.EditorTools;
using Morshoot.Game;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Morshoot.Tests
{
    /// <summary>単語をすべて倒したときの得点と表示を、実際に打って確かめる。</summary>
    public class WordBonusTests : SteadyInputTestFixture
    {
        private PlayerGun _gun;
        private EnemySpawner _spawner;
        private ScoreKeeper _score;
        private GameSession _session;
        private GameTuning _tuning;
        private MorsePerformer _performer;

        public override void TearDown()
        {
            Time.timeScale = 1;
            StageChoice.ChosenMode = null;
            _performer?.Dispose();
            _performer = null;
            base.TearDown();
        }

        [UnityTest]
        public IEnumerator 最後の1打で一度だけ入り着弾すると場所を示して消える()
        {
            yield return Open("0 [TEA] straight 0.5\n1000 E straight 0.5");
            var parts = _spawner.Enemies.ToArray();
            yield return Shoot(parts[2]);
            yield return Shoot(parts[0]);
            yield return Seconds(1);
            Assert.That(_score.Score.Points, Is.EqualTo(300), "全部倒す前に入った");
            Assert.That(Bonus(), Is.Null);

            yield return Shoot(parts[1]);
            Assert.That(_score.Score.Points, Is.EqualTo(400 + 800));

            // 散る瞬間に単語がいた場所に出る
            var word = Object.FindAnyObjectByType<WordEnemy>().transform;
            var last = word.position;
            yield return Until(() =>
            {
                last = word != null ? word.position : last;
                return Bonus() != null;
            });
            var start = Time.time;
            Assert.That(Bonus().text, Is.EqualTo("WORD BONUS\n+800"));
            Assert.That(Area().center.x, Is.EqualTo(last.x).Within(0.1f));
            Assert.That(Area().center.y, Is.EqualTo(last.y).Within(0.15f));

            yield return Until(() => Bonus() == null);
            Assert.That(Time.time - start, Is.EqualTo(_tuning.WordBonusTime).Within(0.1f));
            Assert.That(_score.Score.Points, Is.EqualTo(1200));
        }

        [UnityTest]
        public IEnumerator 倒した敵の周りに得点が薄い白で落ちて消え倍率があれば黄色で添える([Values(0, 20)] int combo)
        {
            yield return Open("0 I straight 0.5\n1000 E straight 0.5");
            Defeat(combo);
            var enemy = _spawner.Enemies[0];
            var last = enemy.transform.position;
            yield return Shoot(enemy);
            yield return Until(() =>
            {
                last = enemy != null ? enemy.transform.position : last;
                return Text("Score Drop") != null;
            });
            var start = Time.time;
            var points = Text("Score Drop");
            Assert.That(points.text, Is.EqualTo(combo == 0 ? "200" : "600"));
            Assert.That(points.color, Is.EqualTo(Color.white));
            Assert.That(points.canvasRenderer.GetAlpha(), Is.InRange(0.4f, 0.7f));
            var multiplier = Text("Multiplier Drop");
            Assert.That(multiplier == null ? "" : multiplier.text, Is.EqualTo(combo == 0 ? "" : "x3"));
            if (multiplier != null)
            {
                Assert.That(multiplier.color.b, Is.LessThan(0.3f), "黄色でない");
                Assert.That(Area(multiplier).xMin, Is.GreaterThan(Area(points).xMax), "得点に重なる");
            }

            var from = Area(points).center.y;
            yield return Seconds(_tuning.ScoreDropTime / 2);
            Assert.That(Area(points).center.y, Is.LessThan(from - 0.3f), "落ちていない");
            Assert.That(Vector2.Distance(Area(points).center, last), Is.InRange(0.5f, 2.1f), "敵の周りにない");
            var alpha = points.canvasRenderer.GetAlpha();
            yield return Seconds(_tuning.ScoreDropTime / 4);
            Assert.That(points.canvasRenderer.GetAlpha(), Is.LessThan(alpha * 0.7f), "薄くなっていない");
            yield return Until(() => Text("Score Drop") == null && Text("Multiplier Drop") == null);
            Assert.That(Time.time - start, Is.EqualTo(_tuning.ScoreDropTime).Within(0.1f));
        }

        [UnityTest]
        public IEnumerator 枠の隅で倒しても得点と倍率は枠に収まる([Values(-1, 1)] int side)
        {
            yield return Open("1000 E straight 0.5", false);
            var field = _tuning.Field;
            for (var i = 0; i < 10; i++)
            {
                var enemy = _spawner.Spawn('E', new Vector2(side * field.xMax, side * field.yMax));
                (enemy.Points, enemy.Multiplier) = (2000, 5);
                enemy.Shatter();
            }

            yield return null;
            while (Drops().Length > 0)
            {
                foreach (var area in Drops().Select(Area))
                {
                    Assert.That(area.xMin, Is.GreaterThanOrEqualTo(field.xMin - 0.01f));
                    Assert.That(area.xMax, Is.LessThanOrEqualTo(field.xMax + 0.01f));
                    Assert.That(area.center.y - 0.2f, Is.GreaterThanOrEqualTo(field.yMin - 0.03f));
                    Assert.That(area.center.y + 0.2f, Is.LessThanOrEqualTo(field.yMax + 0.03f));
                }

                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator どの高さで倒しても得点は浮かぶ符号と重ならず毎回同じ場所には落ちない([Values(-5.5f, 0, 5.5f)] float height)
        {
            yield return Open("1000 E straight 0.5", false);
            for (var i = 0; i < 20; i++)
            {
                var enemy = _spawner.Spawn('Y', new Vector2(0, height));
                enemy.Points = 400;
                enemy.Shatter();
            }

            // 弾み終わった後。符号は、文字の下から中心へ、太くなりながら浮かぶ
            yield return Seconds(_tuning.ScoreDropTime / 2);
            var centers = Drops().Select(text => Area(text).center).ToArray();
            Assert.That(centers, Has.Length.EqualTo(20));
            foreach (var center in centers)
            {
                Assert.That(center.y - 0.23f > height + 0.2f || center.y + 0.23f < height - 1.05f, Is.True, $"符号に重なる {center.y - height}");
            }

            Assert.That(centers.Max(center => center.x) - centers.Min(center => center.x), Is.GreaterThan(0.3f));
        }

        [UnityTest]
        public IEnumerator 単語の文字は倒すたびに上へ得点が落ちボーナスと壁には倍率を添える()
        {
            yield return Open("0 [TE] straight 0.5\n1000 E straight 0.5");
            Defeat(10);
            var parts = _spawner.Enemies.ToArray();
            yield return Shoot(parts[0]);
            yield return Until(() => Text("Score Drop") != null);
            Assert.That(Text("Score Drop").text, Is.EqualTo("200"));
            yield return Seconds(_tuning.ScoreDropTime / 2);
            Assert.That(Area(Text("Score Drop")).yMin, Is.GreaterThan(parts[0].transform.position.y + Enemy.HalfHeight), "隣の文字に重なる");
            yield return Shoot(parts[1]);
            yield return Until(() => Bonus() != null);
            Assert.That(Bonus().text, Is.EqualTo("WORD BONUS\n+800 x2"));

            yield return Open("0 ****E*** wall\n1000 E straight 0.5");
            Defeat(10);
            yield return Shoot(_spawner.Enemies[0]);
            yield return Until(() => Bonus() != null);
            Assert.That(Bonus().text, Is.EqualTo("WALL BREAK\n+300 x2"));
            Assert.That(Drops(), Is.Empty, "壁の得点を二重に出した");
        }

        [UnityTest]
        public IEnumerator 渡した場所に出て少し上がりながら薄くなる()
        {
            yield return Open("1000 E straight 0.5", false);
            var display = Object.FindAnyObjectByType<WordBonusDisplay>();
            foreach (var at in new[] { new Vector2(1.5f, 2), new Vector2(-1, -2) })
            {
                display.Show(at, 100);
                yield return null;
                var from = Area().center;
                Assert.That(Vector2.Distance(from, at), Is.LessThan(0.1f), $"{at} に出ていない");
                Assert.That(Bonus().canvasRenderer.GetAlpha(), Is.GreaterThan(0.95f));

                yield return Seconds(_tuning.WordBonusTime * 0.9f);
                Assert.That(Bonus().canvasRenderer.GetAlpha(), Is.LessThan(0.3f), "薄くなっていない");
                Assert.That(Area().center.y, Is.GreaterThan(from.y + 0.3f), "上がっていない");
                Assert.That(Area().center.x, Is.EqualTo(from.x).Within(0.01f));
                yield return Until(() => Bonus() == null);
            }

            display.Show(Vector2.zero, 0);
            Assert.That(Bonus(), Is.Null, "0点を出した");
        }

        [UnityTest]
        public IEnumerator 左右の端の壁を壊しても枠に収まる([Values(-1, 1)] int side)
        {
            yield return Open("1000 E straight 0.5", false);
            Object.FindAnyObjectByType<WordBonusDisplay>().Show(new Vector2(side * 3.94f, 0), 100, "WALL BREAK");
            yield return null;
            Assert.That(Bonus().text, Is.EqualTo("WALL BREAK\n+100"));
            Assert.That(Area().xMin, Is.GreaterThanOrEqualTo(_tuning.Field.xMin - 0.01f));
            Assert.That(Area().xMax, Is.LessThanOrEqualTo(_tuning.Field.xMax + 0.01f));
        }

        [UnityTest]
        public IEnumerator 枠の上端で倒しても消えるまで枠に収まる()
        {
            yield return Open("1000 E straight 0.5", false);
            Object.FindAnyObjectByType<WordBonusDisplay>().Show(new Vector2(0, _tuning.Field.yMax), 100);
            yield return null;
            while (Bonus() != null)
            {
                Assert.That(Area().yMax, Is.LessThanOrEqualTo(_tuning.Field.yMax));
                Assert.That(Area().width, Is.LessThan(_tuning.Field.width));
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator 最後の文字を倒したときのコンボの倍率が掛かり誤入力しても入る()
        {
            yield return Open("0 [TEA] straight 0.5\n1000 E straight 0.5");
            var parts = _spawner.Enemies.ToArray();
            yield return Shoot(parts[0], "E");
            Assert.That(_score.Keying.AccuracyPercent, Is.LessThan(100), "誤入力になっていない");
            Defeat(8);

            // T と E は1倍、11体目の A から2倍
            var before = _score.Score.Points;
            yield return Shoot(parts[0]);
            yield return Shoot(parts[1]);
            yield return Shoot(parts[2]);
            Assert.That(_score.Score.Points - before, Is.EqualTo(100 + 100 + 400 + 1600));
        }

        [UnityTest]
        public IEnumerator 残したまま下へ抜けると入らない()
        {
            yield return Open("0 [TEA] straight 0.5\n1000 E straight 0.5");
            var parts = _spawner.Enemies.ToArray();
            yield return Shoot(parts[0]);
            yield return Shoot(parts[1]);
            Object.FindAnyObjectByType<WordEnemy>().transform.position = new Vector3(0, _tuning.Field.yMin - 2);
            yield return Seconds(0.3f);
            Assert.That(_spawner.Enemies, Is.Empty);
            Assert.That(_score.Score.Points, Is.EqualTo(200));
            Assert.That(Bonus(), Is.Null);
        }

        [UnityTest]
        public IEnumerator ボスでも入り反転した画面で読めて結果が出ると消える()
        {
            StageChoice.ChosenMode = GameMode.Learn;
            yield return Open("0 TE boss");
            var parts = _spawner.Enemies.ToArray();
            var yellow = Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include).Single(text => text.name == "Word Bonus Template").color;
            yield return Until(() => parts[0].IsTargetable);
            yield return Shoot(parts[0]);
            yield return Shoot(parts[1]);
            Assert.That(_score.Score.Points, Is.EqualTo(200 + 400));

            yield return Until(() => Time.timeScale < 1);
            yield return null;
            Assert.That(Bonus().text, Does.EndWith("+400"));
            Assert.That(Bonus().canvasRenderer.GetAlpha(), Is.GreaterThan(0.9f));
            Assert.That(Camera.main.backgroundColor.r, Is.GreaterThan(0.9f));
            Assert.That(Bonus().color.g, Is.LessThan(yellow.g * 0.8f), "白い背景に溶ける");

            yield return Until(() => _session.IsOver);
            yield return null;
            yield return null;
            Assert.That(Bonus(), Is.Null, "結果の文字に重なる");
        }

        /// <summary>1打の敵を、続けて倒したことにする。</summary>
        private void Defeat(int count)
        {
            for (var i = 0; i < count; i++)
            {
                var target = new CodedTarget(new[] { MorseSymbol.Dot });
                _score.Score.Record(new Shot(MorseSymbol.Dot, target, target.Strike(MorseSymbol.Dot)), _tuning.ScoreRules);
            }
        }

        private static TMP_Text Bonus()
        {
            return Text("Word Bonus");
        }

        private static TMP_Text Text(string label)
        {
            return Object.FindObjectsByType<TMP_Text>().SingleOrDefault(text => text.name == label);
        }

        private static TMP_Text[] Drops()
        {
            return Object.FindObjectsByType<TMP_Text>().Where(text => text.name is "Score Drop" or "Multiplier Drop").ToArray();
        }

        /// <summary>出ている文字の、戦場の上での範囲</summary>
        private static Rect Area()
        {
            return Area(Bonus());
        }

        private static Rect Area(TMP_Text text)
        {
            var center = (Vector2)Camera.main.ScreenToWorldPoint(text.rectTransform.position);
            var unit = Camera.main.pixelHeight / (2 * Camera.main.orthographicSize);
            var size = new Vector2(text.preferredWidth, text.preferredHeight) * (text.rectTransform.lossyScale.x / unit);
            return new Rect(center - (size / 2), size);
        }

        private static IEnumerator Until(System.Func<bool> condition)
        {
            var start = Time.time;
            while (!condition())
            {
                Assert.That(Time.time - start, Is.LessThan(5), "時間内に起きなかった");
                yield return null;
            }
        }

        private static IEnumerator Seconds(float seconds)
        {
            var start = Time.time;
            yield return Until(() => Time.time - start >= seconds);
        }

        /// <summary>真下から、その文字か、代わりの文字の符号を打つ。</summary>
        private IEnumerator Shoot(Enemy enemy, string text = null)
        {
            _gun.transform.position = new Vector3(enemy.transform.position.x, _tuning.Field.yMin + 1);
            _performer = new MorsePerformer(new MorseScore(text ?? enemy.Letter.ToString(), _gun.DashThreshold / 2), _gun);
            for (var i = 0; i < 1000 && !_performer.IsFinished; i++)
            {
                currentTime += 0.01;
                yield return null;
            }

            Assert.That(_performer.IsFinished, Is.True);
            yield return null;
            _performer.Dispose();
            _performer = null;
        }

        /// <summary>この出現表でゲームを始める。waits なら、最初の敵の全体が見えるまで待つ。</summary>
        private IEnumerator Open(string script, bool waits = true)
        {
            yield return SceneManager.LoadSceneAsync("Game");
            _gun = Object.FindAnyObjectByType<PlayerGun>();
            _spawner = Object.FindAnyObjectByType<EnemySpawner>();
            _score = Object.FindAnyObjectByType<ScoreKeeper>();
            _session = Object.FindAnyObjectByType<GameSession>();
            _tuning = Resources.FindObjectsOfTypeAll<GameTuning>().Single();
            foreach (var enemy in _spawner.Enemies)
            {
                Object.Destroy(enemy.gameObject);
            }

            _spawner.Begin(StageScript.Parse(script));
            yield return null;
            if (!waits)
            {
                yield break;
            }

            yield return Until(() => _spawner.Enemies.Count > 0);
            yield return Seconds(_tuning.EntranceTime + 0.1f);
        }
    }
}
