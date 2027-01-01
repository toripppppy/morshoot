using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Morshoot.Core;
using Morshoot.EditorTools;
using Morshoot.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Morshoot.Tests
{
    /// <summary>「・」と「−」を別々のキーで打つ。実際のシーンで、キーの入力から確かめる。</summary>
    public class TwoKeyTests : SteadyInputTestFixture
    {
        private readonly List<Shot> _shots = new();
        private Keyboard _keyboard;
        private Gamepad _gamepad;
        private PlayerGun _gun;
        private EnemySpawner _spawner;
        private GameTuning _tuning;
        private AudioSource _tone;

        public override void Setup()
        {
            base.Setup();
            SeparateKeys.Clear();
            KeyBindings.Mode = KeyingMode.TwoKeys;
            _keyboard = InputSystem.AddDevice<Keyboard>();
            _gamepad = InputSystem.AddDevice<Gamepad>();
            _shots.Clear();
        }

        public override void TearDown()
        {
            SeparateKeys.Clear();
            base.TearDown();
        }

        [UnityTest]
        public IEnumerator どちらのキーも押した瞬間に1発だけ出て敵を倒せる()
        {
            yield return LoadGame();
            var enemy = _spawner.Spawn('A', (Vector2)_gun.transform.position + new Vector2(0, 5));
            Press(_keyboard.nKey);
            yield return null;
            Assert.That(Symbols(), Is.EqualTo(new[] { MorseSymbol.Dot }), "押した瞬間に出ない");
            yield return Hold();
            Assert.That(_shots.Count, Is.EqualTo(1), "押し続けて2発目が出た");
            Release(_keyboard.nKey);
            yield return null;
            Press(_keyboard.mKey);
            yield return null;
            Assert.That(Symbols(), Is.EqualTo(new[] { MorseSymbol.Dot, MorseSymbol.Dash }));
            Assert.That(_shots[1].Result, Is.EqualTo(StrikeResult.Defeated));
            Assert.That(enemy.Target.IsDefeated, Is.True);
            yield return Hold();
            Release(_keyboard.mKey);
            yield return null;
            yield return null;
            Assert.That(_shots.Count, Is.EqualTo(2));
        }

        [UnityTest]
        public IEnumerator 長点の弾だけが押している間伸び離すか次を打つと切り離される()
        {
            yield return LoadGame();
            Press(_keyboard.nKey);
            yield return null;
            Assert.That(_gun.IsStretching, Is.False, "短点が伸びた");
            Release(_keyboard.nKey);
            yield return null;
            Press(_keyboard.mKey);
            yield return Hold();
            Assert.That(_gun.IsStretching, Is.True);
            Release(_keyboard.mKey);
            yield return null;
            yield return null;
            Assert.That(_gun.IsStretching, Is.False);

            Press(_keyboard.mKey);
            yield return null;
            Assert.That(_gun.IsStretching, Is.True);
            Press(_keyboard.nKey);
            yield return null;
            Assert.That(_gun.IsStretching, Is.False, "次を打っても伸びている");
            Assert.That(Symbols().Last(), Is.EqualTo(MorseSymbol.Dot));
        }

        [UnityTest]
        public IEnumerator 長点のすぐ後に次を打っても弾は重ならず間が空いたまま飛ぶ([Values] bool isHeld, [Values] bool isMoving, [Values] MorseSymbol next)
        {
            yield return LoadGame();
            _spawner.enabled = false;
            Press(_keyboard.mKey);
            for (var i = 0; i < 9; i++)
            {
                _gun.transform.position += Vector3.right * (isMoving ? 0.1f : 0);
                yield return null;
            }

            var dash = Object.FindObjectsByType<Bullet>().Single();
            if (!isHeld || next == MorseSymbol.Dash)
            {
                Release(_keyboard.mKey);
                yield return null;
            }

            Press(next == MorseSymbol.Dot ? _keyboard.nKey : _keyboard.mKey);
            yield return null;
            var second = Object.FindObjectsByType<Bullet>().Single(bullet => bullet != dash);
            for (var i = 0; i < 5; i++)
            {
                yield return new WaitForEndOfFrame();
                var gap = Ends(dash).Bottom - Ends(second).Top;
                Assert.That(gap, Is.InRange(_tuning.BulletGap - 0.05f, _tuning.BulletGap + 0.5f), $"{i}フレーム後");
                Assert.That(Ends(dash).Top - Ends(dash).Bottom, Is.GreaterThan(2), "長点が短くなりすぎた");
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator 一度に届いた入力も押した順に1発ずつ出る()
        {
            yield return LoadGame();
            foreach (var key in new[] { _keyboard.mKey, _keyboard.nKey, _keyboard.mKey, _keyboard.mKey, _keyboard.nKey })
            {
                currentTime += 0.001;
                Press(key, queueEventOnly: true);
                currentTime += 0.001;
                Release(key, queueEventOnly: true);
            }

            yield return null;
            yield return null;
            Assert.That(Symbols(), Is.EqualTo(new[] { MorseSymbol.Dash, MorseSymbol.Dot, MorseSymbol.Dash, MorseSymbol.Dash, MorseSymbol.Dot }));
            Assert.That(_gun.IsStretching, Is.False);
        }

        [UnityTest]
        public IEnumerator 選んだ打ち方のキーだけが効く()
        {
            yield return LoadGame();
            yield return Tap(_keyboard.spaceKey);
            Assert.That(_shots, Is.Empty, "2キーで Space が効いた");

            KeyBindings.Mode = KeyingMode.OneKey;
            yield return LoadGame();
            yield return Tap(_keyboard.nKey);
            yield return Tap(_keyboard.mKey);
            yield return Tap(_gamepad.buttonEast);
            Assert.That(_shots, Is.Empty, "1キーで N か M が効いた");
            yield return Tap(_keyboard.spaceKey);
            Assert.That(Symbols(), Is.EqualTo(new[] { MorseSymbol.Dot }));
        }

        [UnityTest]
        public IEnumerator 選んだキーで打てて元のキーは効かず打ち方を戻しても残る()
        {
            Assert.That(KeyBindings.Choose(KeyRole.Dot, "j"), Is.True);
            Assert.That(KeyBindings.Choose(KeyRole.Dash, "space"), Is.True);
            Assert.That(KeyBindings.Choose(KeyRole.Single, "comma"), Is.True);
            yield return LoadGame();
            yield return Tap(_keyboard.nKey);
            yield return Tap(_keyboard.mKey);
            Assert.That(_shots, Is.Empty);
            yield return Tap(_keyboard.jKey);
            yield return Tap(_keyboard.spaceKey);
            Assert.That(Symbols(), Is.EqualTo(new[] { MorseSymbol.Dot, MorseSymbol.Dash }));

            KeyBindings.Mode = KeyingMode.OneKey;
            _shots.Clear();
            yield return LoadGame();
            yield return Tap(_keyboard.spaceKey);
            Assert.That(_shots, Is.Empty);
            yield return Tap(_keyboard.commaKey);
            Assert.That(Symbols(), Is.EqualTo(new[] { MorseSymbol.Dot }));
        }

        [UnityTest]
        public IEnumerator ゲームパッドは南が短点で東が長点になる()
        {
            yield return LoadGame();
            yield return Tap(_gamepad.buttonSouth);
            yield return Tap(_gamepad.buttonEast);
            Assert.That(Symbols(), Is.EqualTo(new[] { MorseSymbol.Dot, MorseSymbol.Dash }));
        }

        [UnityTest]
        public IEnumerator 短点の音は押し続けても短く長点の音は離すまで鳴りすぐ離しても短くならない()
        {
            yield return LoadGame();
            Press(_keyboard.nKey);
            yield return null;
            Assert.That(_tone.volume, Is.GreaterThan(0));
            yield return Wait(_tuning.DotToneTime + 0.05f);
            Assert.That(_tone.volume, Is.Zero, "短点が鳴り続けた");
            Release(_keyboard.nKey);
            yield return null;
            Press(_keyboard.mKey);
            yield return Wait(_tuning.DashToneTime + 0.1f);
            Assert.That(_tone.volume, Is.GreaterThan(0), "押している間に止まった");
            Release(_keyboard.mKey);
            yield return null;
            yield return null;
            Assert.That(_tone.volume, Is.Zero);

            yield return Tap(_keyboard.mKey);
            yield return Wait((_tuning.DashToneTime + _tuning.DotToneTime) / 2);
            Assert.That(_tone.volume, Is.GreaterThan(0), "すぐ離した長点が短点のように聞こえる");
            yield return Wait(_tuning.DashToneTime);
            Assert.That(_tone.volume, Is.Zero);
        }

        [UnityTest]
        public IEnumerator 続けて打つと音の間に切れ目が入る()
        {
            yield return LoadGame();
            Press(_keyboard.mKey);
            yield return Wait(_tuning.DotToneTime);
            Assert.That(_tone.volume, Is.GreaterThan(0));
            Press(_keyboard.nKey);
            var volumes = new List<float>();
            for (var start = Time.unscaledTime; Time.unscaledTime - start < _tuning.ToneGap + _tuning.DotToneTime;)
            {
                yield return null;
                volumes.Add(_tone.volume);
            }

            Assert.That(volumes[0], Is.Zero, "前の音とつながった");
            Assert.That(volumes.Max(), Is.GreaterThan(0), "次の音が鳴らない");
            Release(_keyboard.nKey);
            yield return Wait(0.1f);
            Assert.That(_tone.volume, Is.Zero, "短点を打った後も、押したままの長点の音が残った");
        }

        [UnityTest]
        public IEnumerator バディはどちらのキーでも押している間だけ電鍵を押す()
        {
            yield return LoadGame();
            yield return SettleBuddy();
            var image = Object.FindAnyObjectByType<Buddy>().GetComponent<UnityEngine.UI.Image>();
            foreach (var key in new[] { _keyboard.nKey, _keyboard.mKey })
            {
                Press(key);
                yield return null;
                yield return null;
                Assert.That(image.sprite.name, Is.EqualTo("press"), key.name);
                Release(key);
                yield return Wait(0.2f);
                Assert.That(image.sprite.name, Is.Not.EqualTo("press"), key.name);
            }
        }

        [UnityTest]
        public IEnumerator 前の短点のキーを後から離しても長点の弾と音とバディは続く()
        {
            yield return LoadGame();
            yield return SettleBuddy();
            var image = Object.FindAnyObjectByType<Buddy>().GetComponent<UnityEngine.UI.Image>();
            Press(_keyboard.nKey);
            yield return null;
            Press(_keyboard.mKey);
            yield return null;
            Release(_keyboard.nKey);
            yield return Wait(_tuning.DashToneTime + 0.1f);
            Assert.That(_gun.IsStretching, Is.True, "弾が切れた");
            Assert.That(_tone.volume, Is.GreaterThan(0), "音が止まった");
            Assert.That(image.sprite.name, Is.EqualTo("press").Or.EqualTo("hold"), "バディが離した");
            Release(_keyboard.mKey);
            yield return Wait(0.2f);
            Assert.That(_gun.IsStretching || _tone.volume > 0, Is.False);
            Assert.That(image.sprite.name, Is.Not.EqualTo("press").And.Not.EqualTo("hold"));
        }

        [UnityTest]
        public IEnumerator 画面から離れると伸びも音も止まり自動演奏の間はキーが効かない()
        {
            yield return LoadGame();
            Press(_keyboard.mKey);
            yield return null;
            Assert.That(_gun.IsStretching && _tone.volume > 0, Is.True);
            _gun.SendMessage("OnApplicationFocus", false);
            Assert.That(_gun.IsStretching || _tone.volume > 0, Is.False);
            Release(_keyboard.mKey);
            yield return null;

            _shots.Clear();
            using (new MorsePerformer(new MorseScore("T", _gun.DashThreshold / 2), _gun))
            {
                yield return Tap(_keyboard.nKey);
                Assert.That(_shots, Is.Empty);
            }
        }

        [Test]
        public void ほかの操作のキーは選べず片方と同じキーなら入れ替わる()
        {
            foreach (var name in new[] { "w", "a", "s", "d", "upArrow", "leftShift", "rightShift", "enter", "numpadEnter", "escape", "", null })
            {
                Assert.That(KeyBindings.Choose(KeyRole.Dot, name), Is.False, name);
            }

            Assert.That((KeyBindings.Of(KeyRole.Single), KeyBindings.Of(KeyRole.Dot), KeyBindings.Of(KeyRole.Dash)), Is.EqualTo(("space", "n", "m")));
            Assert.That(KeyBindings.Choose(KeyRole.Dot, "m"), Is.True);
            Assert.That((KeyBindings.Of(KeyRole.Dot), KeyBindings.Of(KeyRole.Dash)), Is.EqualTo(("m", "n")));
            Assert.That(KeyBindings.Choose(KeyRole.Single, "n"), Is.True, "1キーのキーは、2キーと重なってよい");
            Assert.That((KeyBindings.Of(KeyRole.Dot), KeyBindings.Of(KeyRole.Dash)), Is.EqualTo(("m", "n")));
        }

        [TestCase("space", "SPACE")]
        [TestCase("leftCtrl", "LEFT CTRL")]
        [TestCase("numpad1", "NUMPAD 1")]
        [TestCase("f12", "F12")]
        public void キーの名前を英大文字で出す(string name, string expected)
        {
            KeyBindings.Choose(KeyRole.Single, name);
            Assert.That(KeyBindings.NameOf(KeyRole.Single), Is.EqualTo(expected));
        }

        private MorseSymbol[] Symbols()
        {
            return _shots.Select(shot => shot.Symbol).ToArray();
        }

        /// <summary>弾の線の、上下の端の高さ</summary>
        private static (float Bottom, float Top) Ends(Bullet bullet)
        {
            var line = bullet.GetComponent<LineRenderer>();
            var heights = Enumerable.Range(0, line.positionCount).Select(i => bullet.transform.TransformPoint(line.GetPosition(i)).y).ToArray();
            return (heights.Min(), heights.Max());
        }

        /// <summary>1キーなら長点になる長さより、長く押し続ける。</summary>
        private IEnumerator Hold()
        {
            for (var i = 0; i < 15; i++)
            {
                currentTime += _tuning.DashThreshold / 5;
                yield return null;
            }
        }

        private IEnumerator Tap(ButtonControl button)
        {
            Press(button);
            yield return null;
            Release(button);
            yield return null;
            yield return null;
        }

        /// <summary>ステージの始まりを知らせる動きが終わるまで待つ。</summary>
        private IEnumerator SettleBuddy()
        {
            for (var start = Time.time; Time.time - start < _tuning.BuddyCallTime + 0.2f;)
            {
                yield return null;
            }
        }

        private static IEnumerator Wait(float seconds)
        {
            var until = Time.unscaledTime + seconds;
            while (Time.unscaledTime < until)
            {
                yield return null;
            }

            yield return null;
        }

        private IEnumerator LoadGame()
        {
            yield return SceneManager.LoadSceneAsync("Game");
            yield return null;
            _gun = Object.FindAnyObjectByType<PlayerGun>();
            _gun.Fired += _shots.Add;
            _spawner = Object.FindAnyObjectByType<EnemySpawner>();
            _spawner.Begin(StageScript.Parse("1000 E straight 0.5"));
            _tone = _gun.GetComponent<AudioSource>();
            _tuning = Resources.FindObjectsOfTypeAll<GameTuning>().Single();
        }
    }
}
