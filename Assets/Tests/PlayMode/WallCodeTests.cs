using System.Collections;
using System.Linq;
using Morshoot.Core;
using Morshoot.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Morshoot.Tests
{
    /// <summary>壁の下に出る符号の大きさを、実際のシーンで確かめる。</summary>
    public class WallCodeTests : SteadyInputTestFixture
    {
        [UnityTest]
        public IEnumerator 長い符号も窓の幅に収まる()
        {
            yield return SceneManager.LoadSceneAsync("Game");
            var spawner = Object.FindAnyObjectByType<EnemySpawner>();
            foreach (var enemy in spawner.Enemies)
            {
                Object.Destroy(enemy.gameObject);
            }

            spawner.Begin(StageScript.Parse("0 *J****** wall\n0 ****Q*** wall\n0 ******Y* wall"));
            for (var i = 0; i < 60 && spawner.Enemies.Count == 0; i++)
            {
                yield return null;
            }

            Assert.That(spawner.Enemies.Count, Is.EqualTo(3));
            foreach (var wall in spawner.Enemies)
            {
                var lines = wall.GetComponentInChildren<CodeLabel>().GetComponentsInChildren<LineRenderer>().Select(line => line.bounds).ToArray();
                var x = wall.transform.position.x;

                // 「−」の両端の丸みの分だけ、わずかに広い
                Assert.That(lines.Min(b => b.min.x), Is.GreaterThan(x - Wall.HalfWindow - 0.03f), $"{wall.Letter} の左");
                Assert.That(lines.Max(b => b.max.x), Is.LessThan(x + Wall.HalfWindow + 0.03f), $"{wall.Letter} の右");
            }
        }
    }
}
