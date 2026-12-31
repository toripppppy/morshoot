using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Morshoot.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Morshoot.Tests
{
    /// <summary>撃ったときの火花。実際のシーンで、キーの入力から確かめる。</summary>
    public class MuzzleSparkTests : SteadyInputTestFixture
    {
        private Keyboard _keyboard;
        private PlayerGun _gun;
        private GameTuning _tuning;

        [UnityTest]
        public IEnumerator 短点を撃つと丸と弾の通り道を避けて火花が散りすぐ消える()
        {
            yield return LoadGame();
            Assert.That(Sparks(), Is.Empty);

            Press(_keyboard.spaceKey);
            yield return null;
            currentTime += 0.05;
            Release(_keyboard.spaceKey);
            yield return Until(() => Sparks().Length > 0);
            var start = Time.time;
            var poses = new HashSet<string>();
            while (Sparks().Length > 0)
            {
                var sparks = Sparks();
                Assert.That(sparks.Length, Is.EqualTo(4));
                poses.Add(string.Join(" ", sparks.Select(spark => $"{spark.GetPosition(0):F4}{spark.GetPosition(1):F4}{spark.widthMultiplier:F4}")));
                foreach (var spark in sparks)
                {
                    var half = spark.widthMultiplier / 2;
                    var (from, to) = (spark.GetPosition(0), spark.GetPosition(1));
                    var side = Mathf.Min(Mathf.Abs(from.x), Mathf.Abs(to.x));
                    var nearest = new Vector2(side, Mathf.Max(0, Mathf.Abs(from.y) - half));
                    Assert.That(from.y, Is.EqualTo(to.y), "粒が傾いている");
                    Assert.That(nearest.magnitude, Is.GreaterThan(_tuning.HitRadius), "当たり判定の丸に重なる");
                    Assert.That(side, Is.GreaterThan(0.077f), "弾の通り道に重なる");
                }

                yield return null;
            }

            Assert.That(poses.Count, Is.EqualTo(2), "コマの間をなめらかに補っている");
            Assert.That(Time.time - start, Is.EqualTo(2 * _tuning.SparkFrameTime).Within(0.04f));
        }

        [UnityTest]
        public IEnumerator 長点を伸ばしている間は散り続け離すと消える()
        {
            yield return LoadGame();
            Press(_keyboard.spaceKey);
            yield return null;
            currentTime += _tuning.DashThreshold + 0.05;
            yield return Until(() => _gun.IsStretching && Sparks().Length > 0);
            for (var start = Time.time; Time.time - start < 6 * _tuning.SparkFrameTime;)
            {
                Assert.That(Sparks().Length, Is.EqualTo(4));
                yield return null;
            }

            Release(_keyboard.spaceKey);
            yield return Until(() => !_gun.IsStretching);
            for (var start = Time.time; Time.time - start < (2 * _tuning.SparkFrameTime) + 0.05f;)
            {
                yield return null;
            }

            Assert.That(Sparks(), Is.Empty);
        }

        private LineRenderer[] Sparks()
        {
            return _gun.GetComponentsInChildren<LineRenderer>().Where(line => line.name == "Muzzle Spark" && line.enabled).ToArray();
        }

        private IEnumerator LoadGame()
        {
            _keyboard = InputSystem.AddDevice<Keyboard>();
            yield return SceneManager.LoadSceneAsync("Game");
            yield return null;
            _gun = Object.FindAnyObjectByType<PlayerGun>();
            _tuning = Resources.FindObjectsOfTypeAll<GameTuning>().Single();
        }

        private static IEnumerator Until(System.Func<bool> isDone)
        {
            for (var start = Time.time; !isDone();)
            {
                Assert.That(Time.time - start, Is.LessThan(2), "時間内に起きなかった");
                yield return null;
            }
        }
    }
}
