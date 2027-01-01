using System.Collections;
using System.Linq;
using System.Reflection;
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
    /// <summary>被弾から終了、再挑戦までを、実際のシーンで確かめる。</summary>
    public class GameSessionTests : SteadyInputTestFixture
    {
        private Keyboard _keyboard;
        private PlayerBody _player;
        private EnemySpawner _spawner;
        private GameSession _session;
        private GameTuning _tuning;
        private GameTuning _trialTuning;

        public override void TearDown()
        {
            Object.DestroyImmediate(_trialTuning);
            StageChoice.ChosenMode = null;
            base.TearDown();
        }

        [UnityTest]
        public IEnumerator 敵に触れると体力が1減り無敵の間は減らない()
        {
            yield return LoadGame();
            Assert.That(_player.Life.Remaining, Is.EqualTo(_tuning.MaxLife));

            var enemy = SpawnOnPlayer();
            yield return null;
            yield return null;
            yield return null;

            Assert.That(_player.Life.Remaining, Is.EqualTo(_tuning.MaxLife - 1));
            Assert.That(ShownText(), Does.Contain($"LIFE  {_tuning.MaxLife - 1}"));
            Assert.That(enemy != null, Is.True, "触れた敵が消えた");
        }

        [UnityTest]
        public IEnumerator 無敵の間は点滅し終わると元に戻る()
        {
            yield return LoadGame();
            var shape = _player.GetComponent<LineRenderer>();
            var enemy = SpawnOnPlayer();
            yield return null;
            yield return null;
            Object.Destroy(enemy.gameObject);

            var hidden = 0;
            var shown = 0;
            while (_player.Life.IsInvincible(Time.time))
            {
                _ = shape.enabled ? shown++ : hidden++;
                yield return null;
            }

            Assert.That(hidden, Is.Positive);
            Assert.That(shown, Is.Positive);
            yield return null;
            yield return null;
            Assert.That(shape.enabled, Is.True);
        }

        [UnityTest]
        public IEnumerator 被弾すると戦場だけが短く揺れて元の位置に戻る()
        {
            yield return LoadGame();
            var camera = Camera.main;
            var home = camera.transform.position;
            var status = Object.FindObjectsByType<TMP_Text>().Single(text => text.name == "Status").transform;
            var statusAt = status.position;
            yield return null;
            Assert.That(camera.transform.position, Is.EqualTo(home), "被弾する前から揺れている");

            SpawnOnPlayer();
            var waited = 0;
            while (camera.transform.position == home && waited++ < 5)
            {
                yield return null;
            }

            var start = Time.time;
            var first = Vector3.Distance(camera.transform.position, home);
            Assert.That(first, Is.GreaterThan(_tuning.ShakeDistance / 2), "被弾した瞬間に揺れていない");

            var late = 0f;
            var directions = 0;
            var side = 0f;
            while (camera.transform.position != home && Time.time - start < 2)
            {
                var offset = camera.transform.position - home;
                Assert.That(offset.z, Is.Zero);
                Assert.That(status.position, Is.EqualTo(statusAt), "文字まで揺れている");
                foreach (var corner in new[] { _tuning.Field.min, _tuning.Field.max })
                {
                    var view = camera.WorldToViewportPoint(corner);
                    Assert.That(view.x, Is.InRange(0, 1), "領域の端が切れた");
                    Assert.That(view.y, Is.InRange(0, 1), "領域の端が切れた");
                }

                directions += offset.x * side < 0 ? 1 : 0;
                side = offset.x;
                late = Time.time - start > _tuning.ShakeTime / 2 ? Mathf.Max(late, offset.magnitude) : late;
                yield return null;
            }

            Assert.That(Time.time - start, Is.EqualTo(_tuning.ShakeTime).Within(0.05f));
            Assert.That(directions, Is.GreaterThanOrEqualTo(3), "左右に揺れていない");
            Assert.That(late, Is.LessThan(first / 2), "だんだん弱まっていない");

            // 敵に触れたままでも、無敵の間は揺れない
            Assert.That(_player.Life.IsInvincible(Time.time), Is.True);
            for (var i = 0; i < 10; i++)
            {
                yield return null;
                Assert.That(camera.transform.position, Is.EqualTo(home));
            }
        }

        [UnityTest]
        public IEnumerator どの画面比でも揺れている間に領域の端が切れない([Values(16f / 9, 1, 3f / 4, 9f / 16)] float aspect)
        {
            yield return LoadGame();
            var camera = Camera.main;
            camera.aspect = aspect;
            var home = camera.transform.position;
            yield return null;
            yield return null;

            SpawnOnPlayer();
            var farthest = 0f;
            var start = Time.time;
            while (Time.time - start < _tuning.ShakeTime + 0.1f)
            {
                yield return null;
                farthest = Mathf.Max(farthest, Vector3.Distance(camera.transform.position, home));
                foreach (var corner in new[] { _tuning.Field.min, _tuning.Field.max })
                {
                    var view = camera.WorldToViewportPoint(corner);
                    Assert.That(view.x, Is.InRange(0, 1));
                    Assert.That(view.y, Is.InRange(0, 1));
                }
            }

            Assert.That(farthest, Is.GreaterThan(_tuning.ShakeDistance / 2), "揺れていない");
        }

        [UnityTest]
        public IEnumerator 揺れる時間を0にすると揺れない()
        {
            yield return LoadGame();
            var shake = Object.FindAnyObjectByType<HitShake>();
            _trialTuning = Object.Instantiate(_tuning);
            JsonUtility.FromJsonOverwrite("{\"_shakeTime\":0}", _trialTuning);
            typeof(HitShake).GetField("_tuning", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(shake, _trialTuning);
            var home = shake.transform.position;
            SpawnOnPlayer();
            for (var i = 0; i < 5; i++)
            {
                yield return null;
                Assert.That(shake.transform.position, Is.EqualTo(home));
            }

            Assert.That(_player.Life.Remaining, Is.EqualTo(_tuning.MaxLife - 1));
        }

        [UnityTest]
        public IEnumerator 当たり判定の円に届くまでは触れない()
        {
            yield return LoadGame();
            var enemy = SpawnOnPlayer();
            var center = (Vector2)enemy.transform.position;
            var reach = _tuning.HitRadius;

            Assert.That(enemy.Touches(center + new Vector2(0.4f + reach - 0.01f, 0), reach), Is.True);
            Assert.That(enemy.Touches(center + new Vector2(0.4f + reach + 0.01f, 0), reach), Is.False);
            Assert.That(enemy.Touches(center + new Vector2(0, 0.5f + reach - 0.01f), reach), Is.True);
            Assert.That(enemy.Touches(center + new Vector2(0, -0.5f - reach - 0.01f), reach), Is.False);

            // 角は円で判定する
            Assert.That(enemy.Touches(center + new Vector2(0.4f + (reach * 0.9f), 0.5f + (reach * 0.9f)), reach), Is.False);
        }

        [UnityTest]
        public IEnumerator 自機の絵は幅の余白に収まり被弾するとすべての線が点滅する()
        {
            yield return LoadGame();
            yield return null;
            var ship = _player.GetComponentsInChildren<LineRenderer>().Where(line => line.name != "Hit Circle" && line.name != "Muzzle Spark" && line.GetComponentInParent<KeyedCodeView>() == null).ToArray();
            Assert.That(ship.Length, Is.EqualTo(LineShapes.Ship().Length));
            foreach (var line in ship)
            {
                var points = new Vector3[line.positionCount];
                line.GetPositions(points);
                foreach (var point in points)
                {
                    var reach = Mathf.Max(Mathf.Abs(point.x), Mathf.Abs(point.y)) + (line.startWidth / 2);
                    Assert.That(reach, Is.LessThanOrEqualTo(_tuning.PlayerRadius));
                }
            }

            _player.Life.TakeHit(Time.time);
            var (shown, hidden) = (0, 0);
            for (var start = Time.time; Time.time - start < 0.5f;)
            {
                yield return null;
                Assert.That(ship.Select(line => line.enabled).Distinct().Count(), Is.EqualTo(1), "一部の線だけが消えた");
                (shown, hidden) = ship[0].enabled ? (shown + 1, hidden) : (shown, hidden + 1);
            }

            Assert.That(Mathf.Min(shown, hidden), Is.GreaterThan(5));
        }

        [UnityTest]
        public IEnumerator 自機の中心の丸は当たり判定と同じ大きさで無敵の間も消えない()
        {
            yield return LoadGame();
            yield return null;
            var circle = _player.transform.Find("Hit Circle").GetComponent<LineRenderer>();
            Assert.That(Vector2.Distance(circle.bounds.center, _player.transform.position), Is.LessThan(0.001f));
            var points = new Vector3[circle.positionCount];
            circle.GetPositions(points);
            foreach (var point in points)
            {
                var outer = circle.transform.TransformVector(point).magnitude + (circle.startWidth / 2);
                Assert.That(outer, Is.EqualTo(_tuning.HitRadius).Within(0.001f));
            }

            _player.Life.TakeHit(Time.time);
            for (var start = Time.time; Time.time - start < 0.5f;)
            {
                yield return null;
                Assert.That(circle.enabled, Is.True);
            }
        }

        [UnityTest]
        public IEnumerator 自機は設定した半径の円で敵に当たる()
        {
            yield return LoadGame();
            var enemy = SpawnOnPlayer();
            enemy.transform.position += Vector3.right * (0.4f + _tuning.HitRadius + 0.02f);
            yield return null;
            yield return null;
            Assert.That(_player.Life.Remaining, Is.EqualTo(_tuning.MaxLife));

            enemy.transform.position += Vector3.left * 0.04f;
            yield return null;
            yield return null;
            Assert.That(_player.Life.Remaining, Is.EqualTo(_tuning.MaxLife - 1));
        }

        [UnityTest]
        public IEnumerator 再生中に変えた無敵の長さがすぐ効く()
        {
            yield return LoadGame();
            _trialTuning = Object.Instantiate(_tuning);
            typeof(PlayerBody).GetField("_tuning", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(_player, _trialTuning);
            SpawnOnPlayer();
            yield return null;
            yield return null;
            Assert.That(_player.Life.Remaining, Is.EqualTo(_tuning.MaxLife - 1));

            JsonUtility.FromJsonOverwrite("{\"_invincibleTime\":0}", _trialTuning);
            yield return null;
            yield return null;
            Assert.That(_player.Life.Remaining, Is.LessThan(_tuning.MaxLife - 1));
        }

        [UnityTest]
        public IEnumerator 撃破が確定した敵に触れると着弾までは減り着弾した後は減らない([Values] bool isLanded)
        {
            yield return LoadGame();
            var enemy = SpawnOnPlayer();
            enemy.Target.Strike(MorseSymbol.Dot);
            Assert.That(enemy.Target.IsDefeated, Is.True);
            if (isLanded)
            {
                enemy.Shatter();
            }

            yield return null;
            yield return null;

            Assert.That(_player.Life.Remaining, Is.EqualTo(_tuning.MaxLife - (isLanded ? 0 : 1)));
        }

        [UnityTest]
        public IEnumerator 体力が尽きると終わり専用のボタンで最初からになる()
        {
            yield return LoadGame();
            _spawner.enabled = true;
            _spawner.Spawn('O', _player.transform.position + (Vector3.up * 5)).enabled = false;
            yield return null;
            yield return null;

            // 終わる前は、再挑戦のボタンが効かない
            yield return Tap(_keyboard.enterKey);
            Assert.That(_session != null, Is.True);

            for (var i = 1; !_player.Life.IsGone; i++)
            {
                _player.Life.TakeHit(Time.time + (i * 100));
            }

            yield return null;
            yield return null;
            Assert.That(_session.IsOver, Is.True);
            Assert.That(_session.IsCleared, Is.False);
            Assert.That(_player.gameObject.activeSelf, Is.False);
            Assert.That(_spawner.enabled, Is.False);
            Assert.That(ShownText(), Does.Contain("GAME OVER"));

            // 符号を連打していても、再挑戦にはならず、弾も出ない
            yield return Tap(_keyboard.spaceKey);
            Assert.That(_session != null, Is.True);
            Assert.That(Object.FindObjectsByType<Bullet>(), Is.Empty);

            yield return Tap(_keyboard.enterKey);
            yield return null;
            FindObjects();
            Assert.That(_session.IsOver, Is.False);
            Assert.That(_player.Life.Remaining, Is.EqualTo(_tuning.MaxLife));
            Assert.That(ShownText(), Does.Not.Contain("GAME OVER"));

            yield return Tap(_keyboard.spaceKey);
            Assert.That(Object.FindObjectsByType<Bullet>(), Is.Not.Empty, "再挑戦の後に符号を打てない");
        }

        [UnityTest]
        public IEnumerator 敵がすべて出ていなくなるとクリアになり最初からにできる()
        {
            StageChoice.ChosenMode = GameMode.Learn;
            yield return LoadGame();
            _spawner.Begin(StageScript.Parse("0 E straight 0"));
            Assert.That(_spawner.IsFinished, Is.False);
            _spawner.enabled = true;
            yield return null;
            yield return null;
            Assert.That(_spawner.Enemies.Count, Is.EqualTo(1));
            Assert.That(_session.IsOver, Is.False, "敵が残っているのに終わった");

            Object.Destroy(_spawner.Enemies[0].gameObject);
            yield return null;
            yield return null;
            Assert.That(_session.IsCleared, Is.True);
            Assert.That(ShownText(), Does.Contain("STAGE CLEAR").And.Not.Contain("GAME OVER"));

            // クリアでは次のステージが先に選ばれているため、再挑戦へ移してから決める
            yield return Tap(_keyboard.rightArrowKey);
            yield return Tap(_keyboard.enterKey);
            yield return null;
            FindObjects();
            Assert.That(_session.IsOver, Is.False);
            Assert.That(StageChoice.Index, Is.Zero);
        }

        private Enemy SpawnOnPlayer()
        {
            var enemy = _spawner.Spawn('E', _player.transform.position);
            enemy.enabled = false;
            return enemy;
        }

        private IEnumerator Tap(UnityEngine.InputSystem.Controls.ButtonControl button)
        {
            Press(button);
            yield return null;
            yield return null;
            Release(button);
            yield return null;
            yield return null;
        }

        [UnityTest]
        public IEnumerator 結果画面に得点と正確さと文字ごとの誤りが出る()
        {
            yield return LoadGame();
            var keeper = Object.FindAnyObjectByType<ScoreKeeper>();
            Assert.That(ShownText(), Does.Not.Contain("ACCURACY"));

            // 実際に撃った結果が記録に届くことを確かめる
            var gun = Object.FindAnyObjectByType<PlayerGun>();
            var enemy = _spawner.Spawn('E', new Vector2(0, 2), EnemyMotion.Straight);
            yield return null;
            yield return null;
            Press(_keyboard.spaceKey);
            yield return null;
            currentTime += gun.DashThreshold / 2;
            Release(_keyboard.spaceKey);
            yield return null;
            yield return null;
            Assert.That(enemy == null || enemy.Target.IsDefeated, Is.True);
            Assert.That(keeper.Keying.AccuracyPercent, Is.EqualTo(100));

            Miss(keeper, 'T', 1);
            Miss(keeper, 'A', 2);
            _player.Life.TakeHit(Time.time);
            _player.Life.TakeHit(Time.time + 100);
            _player.Life.TakeHit(Time.time + 200);
            yield return null;
            yield return null;

            Assert.That(ResultText(), Does.EndWith("SCORE  100\nMAX COMBO  1\nACCURACY  25%\n\nMISTAKES\nA  .-  x2\nT  -  x1"));
            Assert.That(ShownText(), Does.Not.Contain("LIFE"), "プレイ中の表示が結果に重なっている");
        }

        [UnityTest]
        public IEnumerator 終わると戦場は暗い幕に隠れ結果と符号表は幕の手前に出る([Values] bool cleared)
        {
            StageChoice.ChosenMode = GameMode.Learn;
            yield return LoadGame();
            var backdrop = Object.FindAnyObjectByType<Hud>().GetComponentInChildren<Image>();
            yield return null;
            Assert.That(backdrop.enabled, Is.False, "プレイ中に幕が出ている");

            if (cleared)
            {
                _spawner.Begin(StageScript.Parse(""));
            }
            else
            {
                for (var i = 0; !_player.Life.IsGone; i++)
                {
                    _player.Life.TakeHit(Time.time + (i * 100));
                }
            }

            yield return null;
            yield return null;
            Assert.That(_session.IsCleared, Is.EqualTo(cleared));
            Assert.That(backdrop.enabled, Is.True);
            Assert.That(backdrop.color.a, Is.InRange(0.8f, 1f));
            Assert.That(backdrop.color.maxColorComponent, Is.LessThan(0.1f));

            var canvas = (RectTransform)backdrop.canvas.transform;
            Assert.That(backdrop.rectTransform.rect.size, Is.EqualTo(canvas.rect.size), "画面の全体を覆っていない");
            foreach (var text in Object.FindObjectsByType<TMP_Text>())
            {
                var top = text.transform;
                while (top.parent != backdrop.transform.parent)
                {
                    top = top.parent;
                }

                Assert.That(top.GetSiblingIndex(), Is.GreaterThan(backdrop.transform.GetSiblingIndex()), $"{text.name} が幕に隠れている");
            }
        }

        [UnityTest]
        public IEnumerator 選んだステージの出現表で始まり名前とそこまでの文字を見せる()
        {
            yield return LoadGame();
            var stages = Resources.FindObjectsOfTypeAll<StageList>().Single();
            var field = typeof(StageList).GetField("_stages", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var original = (TextAsset[])field.GetValue(stages);
            try
            {
                field.SetValue(stages, new[] { original[0], new TextAsset("shotspeed 2\n1000 K straight 0.5") });
                StageChoice.Index = 1;
                yield return LoadGame();
                yield return null;

                Assert.That(_spawner.Letters, Is.EquivalentTo("ETIANMSOK"));
                Assert.That(Object.FindAnyObjectByType<EnemyShots>().SpeedRate, Is.EqualTo(2));
                Assert.That(ShownText(), Does.Contain("STAGE 2\nNORMAL\n\nSCORE"));
            }
            finally
            {
                field.SetValue(stages, original);
                StageChoice.Index = 0;
            }
        }

        [UnityTest]
        public IEnumerator 誤りがなければNONEと出て全文字を誤っても画面に収まる()
        {
            StageChoice.ChosenMode = GameMode.Learn;
            yield return LoadGame();
            var keeper = Object.FindAnyObjectByType<ScoreKeeper>();
            _spawner.Begin(StageScript.Parse(""));
            yield return null;
            yield return null;
            Assert.That(ResultText(), Does.EndWith("ACCURACY  -\n\nMISTAKES\nNONE"));

            foreach (var letter in MorseCode.Letters)
            {
                Miss(keeper, letter, 100);
            }

            yield return null;
            yield return null;
            var message = Object.FindObjectsByType<TMP_Text>().Single(text => text.text.Contains("STAGE CLEAR"));
            Assert.That(message.text, Does.Contain("O  ---  x100"));
            Assert.That(message.text, Does.Not.Contain("D  -..  x100"), "9文字目まで出ている");
            Assert.That(message.preferredHeight, Is.LessThanOrEqualTo(message.rectTransform.rect.height));

            // 符号表では最後の文字でも、一番多く誤れば先頭に出る
            Miss(keeper, 'Z', 1);
            yield return null;
            yield return null;
            Assert.That(message.text, Does.Contain("MISTAKES\nZ  --..  x101\nE  .  x100"));
        }

        private static void Miss(ScoreKeeper keeper, char letter, int count)
        {
            MorseCode.TryGet(letter, out var code);
            for (var i = 0; i < count; i++)
            {
                keeper.Keying.Record(new Shot(MorseSymbol.Dot, new CodedTarget(code), StrikeResult.Rejected));
            }
        }

        private static string ResultText()
        {
            return Object.FindObjectsByType<TMP_Text>().Single(text => text.text.Contains("ACCURACY")).text;
        }

        private static string ShownText()
        {
            return string.Join("\n", Object.FindObjectsByType<TMP_Text>().Select(text => text.text));
        }

        private IEnumerator LoadGame()
        {
            _keyboard = InputSystem.AddDevice<Keyboard>();
            yield return SceneManager.LoadSceneAsync("Game");
            yield return null;
            FindObjects();
            _spawner.enabled = false;
            foreach (var enemy in _spawner.Enemies)
            {
                Object.Destroy(enemy.gameObject);
            }

            yield return null;
        }

        private void FindObjects()
        {
            _player = Object.FindAnyObjectByType<PlayerBody>();
            _spawner = Object.FindAnyObjectByType<EnemySpawner>();
            _session = Object.FindAnyObjectByType<GameSession>();
            _tuning = Resources.FindObjectsOfTypeAll<GameTuning>().Single();
        }
    }
}
