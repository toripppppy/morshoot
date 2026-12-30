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
    /// <summary>文字の壁をすり抜けられず、倒すか空いた側へ動けば抜けられることを、実際のシーンで確かめる。</summary>
    public class WallTests : SteadyInputTestFixture
    {
        private PlayerBody _player;
        private EnemySpawner _spawner;
        private GameTuning _tuning;

        [UnityTest]
        public IEnumerator 全面の壁はどこにいてもすり抜けられず1文字倒すと通れる([Values(0, 3, 7)] int broken)
        {
            yield return Open("0 WUIUWUIU wall");
            var wall = _spawner.Enemies.ToArray();
            Assert.That(wall.Length, Is.EqualTo(StageScript.WallSlots));
            Assert.That(OpenWidth(wall), Is.Zero, "隙間がある");

            foreach (var symbol in wall[broken].Target.Code)
            {
                wall[broken].Target.Strike(symbol);
            }

            Assert.That(OpenWidth(wall), Is.GreaterThan(0.6f), "倒しても通れない");
        }

        [UnityTest]
        public IEnumerator 一部の壁は空いた側だけを通れる()
        {
            yield return Open("0 NNNNN___ wall");
            var wall = _spawner.Enemies.ToArray();
            Assert.That(OpenWidth(wall), Is.GreaterThan(2));
            Assert.That(wall.Any(enemy => enemy.Touches(new Vector2(-2, enemy.transform.position.y), _tuning.HitRadius)), Is.True);
            Assert.That(wall.Any(enemy => enemy.Touches(new Vector2(3, enemy.transform.position.y), _tuning.HitRadius)), Is.False);
        }

        [UnityTest]
        public IEnumerator 壁が通ると止まっている自機は1回だけ被弾する()
        {
            yield return Open("0 NNNNNNNN wall\n1000 E straight 0.5");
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
        public IEnumerator 壁の長い符号は隣との間が空く幅に縮む()
        {
            yield return Open("0 JQYJQYJQ wall");
            var codes = _spawner.Enemies.Select(enemy =>
            {
                var bounds = enemy.GetComponentInChildren<CodeLabel>().GetComponentsInChildren<LineRenderer>().Select(line => line.bounds).ToArray();
                return (Left: bounds.Min(b => b.min.x), Right: bounds.Max(b => b.max.x));
            }).ToArray();
            Assert.That(codes.Length, Is.EqualTo(StageScript.WallSlots));
            for (var i = 1; i < codes.Length; i++)
            {
                // 決まりは0.28。「−」の両端の丸みの分だけ前後する。単語用の間隔で縮めると、0.25より狭くなる
                Assert.That(codes[i].Left - codes[i - 1].Right, Is.InRange(0.25f, 0.32f), $"{i}番目の間");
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
