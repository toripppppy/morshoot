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
    /// <summary>壁をすり抜けられず、窓に当てて倒すか空いた側へ動けば抜けられることを、実際のシーンで確かめる。</summary>
    public class WallTests : SteadyInputTestFixture
    {
        private PlayerBody _player;
        private EnemySpawner _spawner;
        private GameTuning _tuning;
        private ScoreKeeper _score;

        [UnityTest]
        public IEnumerator 全面の壁はどこにいてもすり抜けられず1文字倒すと通れる([Values(0, 3, 7)] int broken)
        {
            yield return Open($"0 {new string('*', broken)}W{new string('*', 7 - broken)} wall");
            var wall = _spawner.Enemies.ToArray();
            Assert.That(wall.Length, Is.EqualTo(1));
            Assert.That(OpenWidth(wall), Is.Zero, "隙間がある");

            foreach (var symbol in wall[0].Target.Code)
            {
                wall[0].Target.Strike(symbol);
            }

            Assert.That(OpenWidth(wall), Is.Zero, "弾が着く前に通れる");
            wall[0].Shatter();
            Assert.That(OpenWidth(wall), Is.GreaterThan(8), "倒しても通れない");
        }

        [UnityTest]
        public IEnumerator 一部の壁は空いた側だけを通れる()
        {
            yield return Open("0 **W**___ wall");
            var wall = _spawner.Enemies.ToArray();
            Assert.That(OpenWidth(wall), Is.GreaterThan(2));
            Assert.That(wall.Any(enemy => enemy.Touches(new Vector2(-2, enemy.transform.position.y), _tuning.HitRadius)), Is.True);
            Assert.That(wall.Any(enemy => enemy.Touches(new Vector2(3, enemy.transform.position.y), _tuning.HitRadius)), Is.False);
        }

        [UnityTest]
        public IEnumerator 壁が通ると止まっている自機は1回だけ被弾する()
        {
            yield return Open("0 ***N**** wall\n1000 E straight 0.5");
            _player.transform.position = new Vector3(1.7f, -4);
            var start = Time.time;
            while (_spawner.Enemies.Count > 0)
            {
                Assert.That(Time.time - start, Is.LessThan(15));
                yield return null;
            }

            Assert.That(_player.Life.Remaining, Is.EqualTo(_tuning.MaxLife - 1));
        }

        [UnityTest]
        public IEnumerator 窓の真下から撃つと壊れて得点が1倍半になりWALL_BREAKと出る()
        {
            yield return Open("0 ****X*** wall\n1000 E straight 0.5");
            var wall = _spawner.Enemies[0];
            yield return Shoot(wall.transform.position.x + Wall.HalfWindow - 0.05f, "X");
            Assert.That(wall.Target.IsDefeated, Is.True);
            Assert.That(_score.Score.Points, Is.EqualTo(600));

            yield return Until(() => wall == null);
            yield return null;
            Assert.That(Object.FindAnyObjectByType<CrumbleEffect>(), Is.Not.Null, "崩れていない");
            Assert.That(Object.FindObjectsByType<TMP_Text>().Single(text => text.name == "Word Bonus").text, Is.EqualTo("WALL BREAK\n+600"));
            Assert.That(_spawner.Enemies, Is.Empty);
            yield return Until(() => Object.FindAnyObjectByType<CrumbleEffect>() == null);
        }

        [UnityTest]
        public IEnumerator ブロックに当てても効かず打ちかけの符号が戻る([Values(-1, 1)] int side)
        {
            yield return Open("0 ****X*** wall\n1000 E straight 0.5");
            var wall = _spawner.Enemies[0];
            yield return Shoot(wall.transform.position.x, "T");
            Assert.That(wall.Target.Progress, Is.EqualTo(1));

            yield return Shoot(wall.transform.position.x + (side * (Wall.HalfWindow + 0.05f)), "T");
            Assert.That(wall.Target.Progress, Is.Zero);
            Assert.That(_score.Score.Points, Is.Zero);
            Assert.That(_score.Keying.AccuracyPercent, Is.EqualTo(100), "誤入力に数えた");
            Bullet bouncing = null;
            yield return Until(() => (bouncing = Object.FindObjectsByType<Bullet>().FirstOrDefault(bullet => bullet.IsBouncing)) != null);
            Assert.That(bouncing.transform.position.y, Is.LessThan(wall.transform.position.y - Wall.HalfHeight + 0.1f), "ブロックを突き抜けた");
        }

        [UnityTest]
        public IEnumerator 壁の後ろの敵には壊すまで届かず空いた側では届く()
        {
            yield return Open("0 **W**___ wall\n0 E straight 0.1\n0 T straight 0.9\n1000 E straight 0.5");
            var (wall, behind, beside) = (_spawner.Enemies[0], _spawner.Enemies[1], _spawner.Enemies[2]);
            wall.transform.position += Vector3.down * 2.5f;
            yield return Shoot(behind.transform.position.x, "E");
            Assert.That(behind.Target.IsDefeated, Is.False, "壁の後ろに届いた");
            yield return Shoot(beside.transform.position.x, "T");
            Assert.That(beside.Target.IsDefeated, Is.True, "空いた側で届かない");

            yield return Shoot(wall.transform.position.x, "W");
            yield return Shoot(behind.transform.position.x, "E");
            Assert.That(behind.Target.IsDefeated, Is.True, "壊した後も届かない");
        }

        /// <summary>この位置から、文字の符号を打つ。</summary>
        private IEnumerator Shoot(float x, string text)
        {
            var gun = _player.GetComponent<PlayerGun>();
            gun.transform.position = new Vector3(x, _tuning.Field.yMin + 1);
            using var performer = new MorsePerformer(new MorseScore(text, gun.DashThreshold / 2), gun);
            for (var i = 0; i < 1000 && !performer.IsFinished; i++)
            {
                currentTime += 0.01;
                yield return null;
            }

            Assert.That(performer.IsFinished, Is.True);
            yield return null;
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

        /// <summary>壁の高さで、自機が触れずにいられる幅の合計</summary>
        private float OpenWidth(Enemy[] wall)
        {
            const float step = 0.01f;
            var reach = _tuning.Field.xMax - _tuning.PlayerRadius;
            var open = 0f;
            for (var x = -reach; x <= reach; x += step)
            {
                var at = new Vector2(x, wall[0].transform.position.y);
                if (!wall.Any(enemy => enemy.Touches(at, _tuning.HitRadius)))
                {
                    open += step;
                }
            }

            return open;
        }

        /// <summary>この出現表でゲームを始め、最初の敵が出るまで待つ。</summary>
        private IEnumerator Open(string script)
        {
            yield return SceneManager.LoadSceneAsync("Game");
            _player = Object.FindAnyObjectByType<PlayerBody>();
            _spawner = Object.FindAnyObjectByType<EnemySpawner>();
            _score = Object.FindAnyObjectByType<ScoreKeeper>();
            _tuning = Resources.FindObjectsOfTypeAll<GameTuning>().Single();
            foreach (var enemy in _spawner.Enemies)
            {
                Object.Destroy(enemy.gameObject);
            }

            _spawner.Begin(StageScript.Parse(script));
            for (var i = 0; i < 60 && _spawner.Enemies.Count == 0; i++)
            {
                yield return null;
            }
        }
    }
}
