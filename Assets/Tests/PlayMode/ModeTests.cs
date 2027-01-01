using System.Collections;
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
    /// <summary>モードごとに、お手本と符号表が変わり、得点は変わらないことを、実際のシーンで確かめる。</summary>
    public class ModeTests : SteadyInputTestFixture
    {
        private PlayerGun _gun;
        private EnemySpawner _spawner;
        private ScoreKeeper _score;
        private GameTuning _tuning;

        public override void TearDown()
        {
            StageChoice.Index = 0;
            StageChoice.ChosenMode = null;
            base.TearDown();
        }

        [UnityTest]
        public IEnumerator LEARNは何回倒してもお手本を出す()
        {
            yield return LoadGame(GameMode.Learn);
            for (var i = 0; i <= _tuning.DefeatsToMaster; i++)
            {
                var enemy = Spawn('A');
                yield return Frames(3);
                Assert.That(Shown(enemy), Is.EqualTo(new[] { true, true }), $"{i + 1}体目");
                yield return Defeat(enemy);
            }

            Assert.That(_score.Score.Points, Is.EqualTo((_tuning.DefeatsToMaster + 1) * 200));
        }

        [UnityTest]
        public IEnumerator OPERATORは最初からお手本を出さず誤っても出さない([Values(GameMode.Operator, GameMode.Overload)] GameMode mode)
        {
            yield return LoadGame(mode);
            var enemy = Spawn('A');
            yield return Frames(3);
            Assert.That(Shown(enemy), Is.EqualTo(new[] { false, false }));

            // A(・−)に「−」。受け取った弾だけを赤く見せる
            Fire(enemy, MorseSymbol.Dash);
            yield return Frames(3);
            Assert.That(enemy.Target.WasMistaken, Is.True);
            Assert.That(Shown(enemy).Count(shown => shown), Is.EqualTo(1));
            yield return new WaitForSeconds(_tuning.KeyedCodeLinger);
            yield return Frames(3);
            Assert.That(Shown(enemy), Is.EqualTo(new[] { false, false }), "誤った後にお手本が出た");

            yield return Defeat(enemy);
            Assert.That(_score.Score.Points, Is.EqualTo(200), "お手本なしで倒して割り増しが付いた");
        }

        [UnityTest]
        public IEnumerator 符号表はLEARNとチュートリアルだけで出しモード名を見せる([Values] GameMode mode)
        {
            yield return LoadGame(mode);
            Assert.That(Object.FindAnyObjectByType<CodeTable>() != null, Is.EqualTo(mode == GameMode.Learn));
            Assert.That(Texts().Any(text => text.StartsWith($"STAGE 1\n{mode.ToString().ToUpperInvariant()}\n")), Is.True);

            // どのモードを選んだ後でも、練習ではお手本と符号表を出す
            StageChoice.Index = StageChoice.Tutorial;
            yield return LoadGame(mode);
            Assert.That(Object.FindAnyObjectByType<CodeTable>() != null, Is.True);
            var enemy = Spawn('A');
            yield return Frames(3);
            Assert.That(Shown(enemy), Is.EqualTo(new[] { true, true }));
        }

        [UnityTest]
        public IEnumerator 弾幕が激しくなるのはOVERLOADを選んで始めたときだけ([Values] GameMode mode)
        {
            StageChoice.ChosenMode = mode;
            yield return SceneManager.LoadSceneAsync("Game");
            _spawner = Object.FindAnyObjectByType<EnemySpawner>();
            for (var start = Time.time; _spawner.Enemies.Count == 0 && Time.time - start < 5;)
            {
                yield return null;
            }

            var expected = mode == GameMode.Overload ? Resources.FindObjectsOfTypeAll<StageList>().Single().Load(0, mode).EnemyAttacks[0].Interval : (float?)null;
            Assert.That(_spawner.Enemies[0].Attack?.Interval, Is.EqualTo(expected));
        }

        [UnityTest]
        public IEnumerator 結果の誤りにはOPERATORだけ符号を添えない([Values] GameMode mode)
        {
            yield return LoadGame(mode);
            Fire(Spawn('A'), MorseSymbol.Dash);
            var life = Object.FindAnyObjectByType<PlayerBody>().Life;
            for (var i = 0; !life.IsGone; i++)
            {
                life.TakeHit(Time.time + (i * 100));
            }

            yield return Frames(4);
            var result = Texts().Single(text => text.Contains("MISTAKES"));
            Assert.That(result, Does.EndWith(mode is GameMode.Operator or GameMode.Overload ? "MISTAKES\nA  x1" : "MISTAKES\nA  .-  x1"));
        }

        [UnityTest]
        public IEnumerator 慣れはNORMALで倒した数だけを数えほかのモードを挟んでも残る([Values(GameMode.Learn, GameMode.Operator, GameMode.Overload)] GameMode other)
        {
            yield return LoadGame(GameMode.Normal);
            yield return DefeatToMaster('E');
            yield return Replay(other);
            yield return DefeatToMaster('T');
            yield return Replay(GameMode.Normal);

            Assert.That(_score.IsMastered('E'), Is.True, "それまでの慣れが消えた");
            Assert.That(_score.IsMastered('T'), Is.False, "ほかのモードで倒した数を数えた");
        }

        private static string[] Texts()
        {
            return Object.FindObjectsByType<TMP_Text>().Select(text => text.text).ToArray();
        }

        private static bool[] Shown(Enemy enemy)
        {
            return enemy.GetComponentInChildren<CodeLabel>().GetComponentsInChildren<LineRenderer>(true).Select(line => line.enabled).ToArray();
        }

        private static IEnumerator Frames(int count)
        {
            for (var i = 0; i < count; i++)
            {
                yield return null;
            }
        }

        private Enemy Spawn(char letter)
        {
            var enemy = _spawner.Spawn(letter, new Vector2(0, 2));
            enemy.enabled = false;
            return enemy;
        }

        /// <summary>自機の銃が撃ったものとして、得点などに伝える。</summary>
        private void Fire(Enemy enemy, MorseSymbol symbol)
        {
            var shot = new Shot(symbol, enemy.Target, enemy.Target.Strike(symbol));
            var fired = typeof(PlayerGun).GetField("Fired", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            ((System.Action<Shot>)fired.GetValue(_gun))(shot);
        }

        private IEnumerator Defeat(Enemy enemy)
        {
            foreach (var symbol in enemy.Target.Code.ToArray())
            {
                Fire(enemy, symbol);
            }

            Assert.That(enemy.Target.IsDefeated, Is.True);
            Object.Destroy(enemy.gameObject);
            yield return null;
        }

        private IEnumerator DefeatToMaster(char letter)
        {
            for (var i = 0; i < _tuning.DefeatsToMaster; i++)
            {
                yield return Defeat(Spawn(letter));
            }
        }

        private IEnumerator Replay(GameMode mode)
        {
            StageChoice.Index = 0;
            Object.FindAnyObjectByType<GameSession>().LeaveToSelection();
            yield return Frames(3);
            yield return LoadGame(mode);
        }

        private IEnumerator LoadGame(GameMode mode)
        {
            StageChoice.ChosenMode = mode;
            yield return SceneManager.LoadSceneAsync("Game");
            yield return null;
            _gun = Object.FindAnyObjectByType<PlayerGun>();
            _spawner = Object.FindAnyObjectByType<EnemySpawner>();
            _score = Object.FindAnyObjectByType<ScoreKeeper>();
            _tuning = Resources.FindObjectsOfTypeAll<GameTuning>().Single();
            _spawner.enabled = false;
            foreach (var enemy in _spawner.Enemies)
            {
                Object.Destroy(enemy.gameObject);
            }

            yield return null;
        }
    }
}
