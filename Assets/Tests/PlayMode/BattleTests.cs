using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using Morshoot.Core;
using Morshoot.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Morshoot.Tests
{
    /// <summary>実際のシーンで、キーの入力から弾の着弾までを確かめる。敵はテストから1体ずつ出す。</summary>
    public class BattleTests : SteadyInputTestFixture
    {
        private Keyboard _keyboard;
        private EnemySpawner _spawner;
        private PlayerGun _gun;
        private GameTuning _tuning;
        private Action _afterInput;
        private GameTuning _trialTuning;

        [UnityTest]
        public IEnumerator 短く押すと短点が飛び着弾した時に敵が消える()
        {
            yield return LoadGame();
            var enemy = SpawnAbovePlayer('E', 5);
            yield return null;

            yield return Tap(0.1);
            Assert.That(Bullets().Single().Symbol, Is.EqualTo(MorseSymbol.Dot));
            Assert.That(enemy.Target.IsDefeated, Is.True);
            Assert.That(enemy != null, Is.True, "着弾する前に敵が消えた");
            Assert.That(_gun.TargetEnemy == null, Is.True, "撃破が確定した敵を狙っている");

            yield return WaitForBullets();
            Assert.That(enemy == null, Is.True);
        }

        [UnityTest]
        public IEnumerator 押し続けると離す前に長点が1発だけ飛ぶ()
        {
            yield return LoadGame();
            var enemy = SpawnAbovePlayer('M', 5);
            yield return null;

            var start = currentTime;
            Press(_keyboard.spaceKey);
            yield return null;
            Assert.That(Bullets(), Is.Empty);

            currentTime = start + _tuning.DashThreshold + 0.05;
            yield return null;
            yield return null;
            Assert.That(Bullets().Single().Symbol, Is.EqualTo(MorseSymbol.Dash));

            currentTime += 1;
            yield return null;
            yield return null;
            Assert.That(enemy.Target.Progress, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator 入力を取り込んだ後に時間が過ぎても長点と決めつけない()
        {
            yield return LoadGame();
            SpawnAbovePlayer('E', 5);
            yield return null;

            var start = currentTime;
            Press(_keyboard.spaceKey);
            var skipped = false;
            _afterInput = () =>
            {
                // 入力の取り込みから Update までの間に、処理が大きく遅れた状況
                if (!skipped && _keyboard.spaceKey.isPressed)
                {
                    skipped = true;
                    currentTime = start + _tuning.DashThreshold + 0.1;
                }
            };
            InputSystem.onAfterUpdate += _afterInput;
            yield return null;
            Release(_keyboard.spaceKey, start + 0.1);
            Assert.That(skipped, Is.True);
            Assert.That(Bullets(), Is.Empty);

            yield return null;
            yield return null;
            Assert.That(Bullets().Single().Symbol, Is.EqualTo(MorseSymbol.Dot));
        }

        [UnityTest]
        public IEnumerator 撃破すると文字は破片になって散り打った符号が文字の場所に浮かんで消える()
        {
            yield return LoadGame();
            var enemy = SpawnAbovePlayer('A', 5);
            enemy.enabled = false;
            var center = enemy.transform.position;
            yield return Frames(2);
            enemy.Target.Strike(MorseSymbol.Dot);
            enemy.Target.Strike(MorseSymbol.Dash);
            Time.timeScale = 0.2f;
            enemy.Shatter();
            var start = Time.time;
            yield return Frames(2);
            Assert.That(enemy == null, Is.True);
            Assert.That(_spawner.Enemies, Is.Empty);

            var effect = Object.FindAnyObjectByType<DefeatEffect>();
            var code = effect.GetComponentInChildren<CodeLabel>().transform;
            var symbols = code.GetComponentsInChildren<LineRenderer>();
            var pieces = effect.GetComponentsInChildren<LineRenderer>().Except(symbols).ToArray();
            Assert.That(pieces.Length, Is.GreaterThan(LineShapes.Letter('A').Length));
            Assert.That(symbols.Length, Is.EqualTo(2));
            Assert.That(symbols.All(symbol => symbol.enabled), Is.True);
            var spread = pieces.Average(piece => Vector3.Distance(piece.transform.position, center));
            var width = pieces[0].widthMultiplier;
            var below = center.y - code.position.y;

            yield return new WaitForSeconds(_tuning.ShatterTime * 0.6f);
            Assert.That(pieces.Average(piece => Vector3.Distance(piece.transform.position, center)), Is.GreaterThan(spread + 0.3f), "散っていない");
            Assert.That(pieces[0].widthMultiplier, Is.LessThan(width));
            Assert.That(center.y - code.position.y, Is.LessThan(below / 2), "符号が浮かび上がっていない");
            Assert.That(pieces.Select(piece => piece.startColor), Is.All.EqualTo(Color.white));
            Assert.That(pieces.Select(piece => piece.sortingOrder), Is.All.LessThan(_gun.GetComponent<LineRenderer>().sortingOrder), "敵や弾より手前に出ている");

            while (effect != null && Time.time - start < 5)
            {
                yield return null;
            }

            Assert.That(Time.time - start, Is.EqualTo(_tuning.ShatterTime).Within(0.1f));
        }

        [UnityTest]
        public IEnumerator お手本なしで倒しても符号のすべてが黄色く浮かぶ()
        {
            yield return LoadGame();
            var keeper = Object.FindAnyObjectByType<ScoreKeeper>();
            var study = (LetterStudy)typeof(ScoreKeeper).GetField("_study", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(keeper);
            var enemy = SpawnAbovePlayer('I', 5);
            for (var i = 0; i < _tuning.DefeatsToMaster; i++)
            {
                study.Record(new Shot(MorseSymbol.Dot, new CodedTarget(enemy.Target.Code), StrikeResult.Defeated));
            }

            yield return Frames(2);
            Assert.That(enemy.GetComponentInChildren<CodeLabel>().GetComponentsInChildren<LineRenderer>().Any(line => line.enabled), Is.False);

            // 最後の1打と着弾が同じフレームでも、すべて出す
            enemy.Target.Strike(MorseSymbol.Dot);
            enemy.Target.Strike(MorseSymbol.Dot);
            enemy.Shatter();
            yield return null;
            var symbols = Object.FindAnyObjectByType<DefeatEffect>().GetComponentInChildren<CodeLabel>().GetComponentsInChildren<LineRenderer>();
            Assert.That(symbols.Length, Is.EqualTo(2));
            foreach (var symbol in symbols)
            {
                Assert.That(symbol.enabled, Is.True);
                Assert.That(symbol.startColor.g - symbol.startColor.b, Is.GreaterThan(0.5f), "黄色ではない");
            }
        }

        [UnityTest]
        public IEnumerator 演出の時間を0にすると破片を出さずに消える()
        {
            yield return LoadGame();
            var enemy = SpawnAbovePlayer('E', 5);
            _trialTuning = Object.Instantiate(_tuning);
            JsonUtility.FromJsonOverwrite("{\"_shatterTime\":0}", _trialTuning);
            typeof(Enemy).GetField("_tuning", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(enemy, _trialTuning);
            enemy.Shatter();
            yield return Frames(2);
            Assert.That(enemy == null, Is.True);
            Assert.That(Object.FindObjectsByType<DefeatEffect>(), Is.Empty);
        }

        [UnityTest]
        public IEnumerator 誤った弾は跳ね返り敵は最初から打ち直しになる()
        {
            yield return LoadGame();
            var enemy = SpawnAbovePlayer('A', 5);
            yield return null;

            yield return Tap(0.1);
            Assert.That(enemy.Target.Progress, Is.EqualTo(1));
            yield return WaitForBullets();

            yield return Tap(0.1);
            Assert.That(enemy.Target.Progress, Is.Zero);
            var bullet = Bullets().Single();
            var color = bullet.GetComponent<LineRenderer>().startColor;
            for (var i = 0; i < 600 && !bullet.IsBouncing; i++)
            {
                yield return null;
            }

            Assert.That(bullet.IsBouncing, Is.True);
            Assert.That(bullet.GetComponent<LineRenderer>().startColor, Is.Not.EqualTo(color));
            var distance = Vector2.Distance(bullet.transform.position, enemy.transform.position);
            yield return null;
            yield return null;
            Assert.That(Vector2.Distance(bullet.transform.position, enemy.transform.position), Is.GreaterThan(distance));

            yield return WaitForBullets();
            Assert.That(enemy != null, Is.True);
        }

        [UnityTest]
        public IEnumerator 撃った直後に敵がいなくなると弾は最後にいた位置まで飛ぶ()
        {
            yield return LoadGame();
            UseAutoAim();
            var enemy = _spawner.Spawn('I', new Vector2(3, 0));
            enemy.enabled = false;
            yield return null;

            yield return TapUntilFired(0.1);
            var bullet = Bullets().Single();
            var destination = enemy.transform.position;
            Object.Destroy(enemy.gameObject);

            var last = bullet.transform.position;
            for (var i = 0; i < 600 && bullet != null; i++)
            {
                last = bullet.transform.position;
                yield return null;
            }

            Assert.That(bullet == null, Is.True, "弾が消えない");

            // 着弾したフレームで消えるため、見えるのは1フレーム前の位置まで
            var lastStep = _tuning.BulletSpeed * Time.deltaTime;
            Assert.That(lastStep, Is.LessThan(1), "フレームが遅すぎて、行き先を見分けられない");
            Assert.That(Vector2.Distance(last, destination), Is.LessThanOrEqualTo(lastStep + 0.001f));
        }

        [UnityTest]
        public IEnumerator 撃破が確定した敵は画面の下に出ても着弾まで残る()
        {
            yield return LoadGame();
            var enemy = SpawnAbovePlayer('E', 5);
            yield return null;

            yield return TapUntilFired(0.1);
            Assert.That(enemy.Target.IsDefeated, Is.True);
            enemy.transform.position = new Vector3(0, _tuning.Field.yMin - 2);
            yield return null;
            yield return null;
            Assert.That(Bullets(), Is.Not.Empty);
            Assert.That(enemy != null, Is.True, "着弾する前に敵が消えた");

            yield return WaitForBullets();
            Assert.That(enemy == null, Is.True);
        }

        [UnityTest]
        public IEnumerator 誤った直後でも着弾を待たずに連射できる([Values('T', 'I')] char letter)
        {
            yield return LoadGame();
            var enemy = SpawnAbovePlayer(letter, 9);
            enemy.enabled = false;
            yield return null;

            // T には短点、I には長点が誤り
            var wrong = letter == 'T' ? 0.05 : _tuning.DashThreshold + 0.01;
            var time = currentTime;
            Press(_keyboard.spaceKey, time);
            Release(_keyboard.spaceKey, time + wrong);
            time += wrong + 0.01;
            foreach (var symbol in enemy.Target.Code)
            {
                var hold = symbol == MorseSymbol.Dot ? 0.05 : _tuning.DashThreshold + 0.01;
                Press(_keyboard.spaceKey, time);
                Release(_keyboard.spaceKey, time + hold);
                time += hold + 0.01;
            }

            currentTime = time;
            yield return null;
            yield return null;
            Assert.That(Bullets().Length, Is.EqualTo(enemy.Target.Code.Count + 1), "弾が出ていない1打がある");
            Assert.That(Bullets().Any(b => b.IsBouncing), Is.False, "誤った弾が着弾してから確かめている");
            Assert.That(enemy.Target.IsDefeated, Is.True);
        }

        [UnityTest]
        public IEnumerator 打った符号が自機の横に並び打ち終えると少し残って消える()
        {
            yield return LoadGame();
            SpawnAbovePlayer('A', 8);
            yield return null;
            Assert.That(KeyedLines(), Is.Empty);

            yield return Tap(0.05);
            Assert.That(KeyedLines().Length, Is.EqualTo(1));
            var player = _gun.transform.position;
            Assert.That(KeyedLines()[0].transform.position.x, Is.InRange(player.x + 0.3f, player.x + 2));
            Assert.That(KeyedLines()[0].transform.position.y, Is.EqualTo(player.y).Within(0.001f));

            yield return Tap(_tuning.DashThreshold + 0.05);
            var lines = KeyedLines();
            Assert.That(lines.Length, Is.EqualTo(2));
            Assert.That(Length(lines[1]), Is.GreaterThan(Length(lines[0]) * 2), "打った順に、短点、長点と並んでいない");
            Assert.That(lines[1].transform.position.x, Is.GreaterThan(lines[0].transform.position.x));
            Assert.That(lines[1].startColor, Is.EqualTo(lines[0].startColor));

            yield return new WaitForSeconds(_tuning.KeyedCodeLinger / 2);
            Assert.That(KeyedLines().Length, Is.EqualTo(2), "設定した時間より早く消えた");

            yield return new WaitForSeconds((_tuning.KeyedCodeLinger / 2) + 0.05f);
            yield return null;
            Assert.That(KeyedLines(), Is.Empty);
        }

        [UnityTest]
        public IEnumerator 誤った1打には色と斜線が付き次を打つと新しい並びになる()
        {
            yield return LoadGame();
            var enemy = SpawnAbovePlayer('S', 8);
            yield return null;

            yield return Tap(0.05);
            var color = KeyedLines().Single().startColor;
            yield return Tap(_tuning.DashThreshold + 0.05);
            var lines = KeyedLines();
            Assert.That(lines.Length, Is.EqualTo(3), "短点、誤った長点、斜線");
            Assert.That(lines[0].startColor, Is.EqualTo(color));
            Assert.That(lines[1].startColor, Is.Not.EqualTo(color));
            Assert.That(lines[2].startColor, Is.EqualTo(lines[1].startColor));
            Assert.That(lines[2].transform.position, Is.EqualTo(lines[1].transform.position));

            // 残る時間が過ぎるのを待たずに打つ
            yield return Tap(0.05);
            Assert.That(enemy.Target.Progress, Is.EqualTo(1));
            Assert.That(KeyedLines().Single().startColor, Is.EqualTo(color));
        }

        [UnityTest]
        public IEnumerator 狙った敵が画面から出ると打ちかけの符号も消える()
        {
            yield return LoadGame();
            var enemy = SpawnAbovePlayer('S', 5);
            yield return null;
            yield return Tap(0.05);
            Assert.That(KeyedLines().Length, Is.EqualTo(1));

            enemy.transform.position = new Vector3(0, _tuning.Field.yMin - 2);
            yield return null;
            yield return null;
            yield return null;
            Assert.That(KeyedLines(), Is.Empty);
        }

        [UnityTest]
        public IEnumerator 打った符号は領域の右端でもはみ出さない()
        {
            yield return LoadGame();
            var edge = _tuning.Field.xMax - _tuning.PlayerRadius;
            _gun.transform.position = new Vector3(edge, -4);
            SpawnAbovePlayer('O', 8).enabled = false;
            yield return null;

            yield return Tap(_tuning.DashThreshold + 0.05);
            yield return Tap(_tuning.DashThreshold + 0.05);
            Assert.That(KeyedLines().Length, Is.EqualTo(2));
            foreach (var line in KeyedLines())
            {
                Assert.That(line.bounds.max.x, Is.LessThan(edge), "自機か領域の端に重なっている");
            }
        }

        [UnityTest]
        public IEnumerator 再生中に変えた境界と無視の長さがすぐ効く()
        {
            yield return LoadGame();
            var enemy = SpawnAbovePlayer('E', 8);
            var tuning = _trialTuning = Object.Instantiate(_tuning);
            typeof(PlayerGun).GetField("_tuning", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(_gun, tuning);
            JsonUtility.FromJsonOverwrite("{\"_dashThreshold\":0.5,\"_errorLockout\":0}", tuning);
            yield return null;

            yield return Tap(0.4);
            Assert.That(Bullets().Single().Symbol, Is.EqualTo(MorseSymbol.Dot));
            yield return WaitForBullets();

            JsonUtility.FromJsonOverwrite("{\"_dashThreshold\":0.05,\"_errorLockout\":1}", tuning);
            enemy = SpawnAbovePlayer('E', 8);
            yield return null;
            yield return Tap(0.1);
            Assert.That(Bullets().Single().Symbol, Is.EqualTo(MorseSymbol.Dash));
            yield return Tap(0.01);
            Assert.That(Bullets().Length, Is.EqualTo(1), "誤入力の直後の入力が無視されていない");
            Assert.That(enemy.Target.IsDefeated, Is.False);
        }

        [UnityTest]
        public IEnumerator 押している途中でフォーカスを失うとその1打は出ない()
        {
            yield return LoadGame();
            var start = currentTime;
            Press(_keyboard.spaceKey);
            yield return null;
            yield return null;

            _gun.SendMessage("OnApplicationFocus", false);
            currentTime = start + (_tuning.DashThreshold * 2);
            yield return null;
            yield return null;

            Assert.That(Bullets(), Is.Empty);
        }

        [UnityTest]
        public IEnumerator 倒すと得点とコンボが増え誤るとコンボだけ戻る()
        {
            yield return LoadGame();
            var keeper = Object.FindAnyObjectByType<ScoreKeeper>();
            SpawnAbovePlayer('E', 8);
            yield return null;
            yield return Tap(0.01);
            Assert.That(keeper.Score.Points, Is.EqualTo(100));
            Assert.That(keeper.Score.Combo, Is.EqualTo(1));
            Assert.That(ShownText(), Does.Contain("SCORE\n100\n").And.Contain("COMBO  1\nx1\n"));

            SpawnAbovePlayer('T', 8);
            yield return null;
            yield return Tap(0.01);
            Assert.That(keeper.Score.Combo, Is.Zero);
            Assert.That(ShownText(), Does.Contain("SCORE\n100\n").And.Contain("COMBO  0\n"));
        }

        [UnityTest]
        public IEnumerator 射程内に敵がいなければ弾は前へ飛んで消える()
        {
            yield return LoadGame();
            var enemy = _spawner.Spawn('E', new Vector2(0, _tuning.Field.yMax + 2));
            yield return null;
            Assert.That(_gun.TargetEnemy == null, Is.True);

            yield return Tap(0.1);
            Assert.That(KeyedLines(), Is.Empty, "標的がないのに、打った符号が並んだ");
            var bullet = Bullets().Single();
            var from = bullet.transform.position;
            yield return null;
            Assert.That(bullet.transform.position.y, Is.GreaterThan(from.y));
            Assert.That(bullet.transform.position.x, Is.EqualTo(from.x));

            yield return WaitForBullets();
            Assert.That(enemy.Target.IsDefeated, Is.False);
        }

        [UnityTest]
        public IEnumerator 出現した瞬間から一番遠い敵でも狙える()
        {
            yield return LoadGame();
            UseAutoAim();
            var field = _tuning.Field;
            _gun.transform.position = new Vector3(field.xMin + 1, field.yMin + 1);
            _spawner.enabled = true;
            Time.timeScale = 10;
            for (var i = 0; i < 600 && _spawner.Enemies.Count == 0; i++)
            {
                yield return null;
            }

            Time.timeScale = 1;
            _spawner.enabled = false;
            var spawned = _spawner.Enemies.Single();
            yield return null;
            yield return null;
            Assert.That(_gun.TargetEnemy, Is.SameAs(spawned));

            Object.Destroy(spawned.gameObject);
            var corner = _spawner.Spawn('E', new Vector2(field.xMax, field.yMax));
            yield return null;
            yield return null;
            Assert.That(_gun.TargetEnemy, Is.SameAs(corner));

            yield return Tap(0.1);
            Assert.That(corner.Target.IsDefeated, Is.True);
        }

        [UnityTest]
        public IEnumerator 画面の下へ出た敵は狙わない()
        {
            yield return LoadGame();
            UseAutoAim();
            var enemy = _spawner.Spawn('E', new Vector2(0, _tuning.Field.yMin - Enemy.HalfHeight + 0.01f));
            enemy.enabled = false;
            yield return null;
            yield return null;
            Assert.That(_gun.TargetEnemy, Is.SameAs(enemy));

            enemy.transform.position += Vector3.down * 0.02f;
            yield return null;
            yield return null;
            Assert.That(_gun.TargetEnemy == null, Is.True);
        }

        [UnityTest]
        public IEnumerator 素早い連打も1打ずつすべて届く([Values(0.004, 0.02, 0.05)] double interval)
        {
            yield return LoadGame();
            var enemy = SpawnAbovePlayer('S', 5);
            yield return null;

            // 短い間隔では、押して離す入力がすべて同じフレームに届く
            var time = currentTime;
            for (var i = 0; i < 6; i++)
            {
                currentTime = time;
                if (i % 2 == 0)
                {
                    Press(_keyboard.spaceKey, time);
                }
                else
                {
                    Release(_keyboard.spaceKey, time);
                }

                time += interval;
                if (interval > 0.01)
                {
                    yield return null;
                }
            }

            yield return null;
            yield return null;
            Assert.That(enemy.Target.IsDefeated, Is.True, $"進み具合 {enemy.Target.Progress}");
            Assert.That(Bullets().Length, Is.EqualTo(3));
        }

        [UnityTest]
        public IEnumerator 短点の弾は丸く長点の弾は進む向きに立つ()
        {
            yield return LoadGame();
            SpawnAbovePlayer('A', 8);
            yield return null;

            yield return Tap(0.1);
            var dot = Bullets().Single();
            var size = dot.GetComponent<LineRenderer>().bounds.size;
            Assert.That(size.x / size.y, Is.InRange(0.8f, 1.25f), $"{size}");
            yield return WaitForBullets();

            yield return Tap(_tuning.DashThreshold + 0.05);
            var dash = Bullets().Single();
            Assert.That(dash.Symbol, Is.EqualTo(MorseSymbol.Dash));
            size = dash.GetComponent<LineRenderer>().bounds.size;
            Assert.That(size.y, Is.GreaterThan(size.x * 3), $"{size}");
        }

        [UnityTest]
        public IEnumerator 斜めの敵へ撃った長点は進む向きに傾く()
        {
            yield return LoadGame();
            UseAutoAim();
            var enemy = _spawner.Spawn('T', _gun.transform.position + new Vector3(4, 4));
            enemy.enabled = false;
            yield return null;

            yield return Tap(_tuning.DashThreshold + 0.05);
            var bullet = Bullets().Single();
            var from = bullet.transform.position;
            yield return null;
            var moved = bullet.transform.position - from;
            Assert.That(moved.x, Is.GreaterThan(0));

            var line = bullet.GetComponent<LineRenderer>();
            var bar = bullet.transform.TransformVector(line.GetPosition(1) - line.GetPosition(0));
            Assert.That(Vector3.Angle(bar, moved), Is.LessThan(1));
        }

        [UnityTest]
        public IEnumerator 長点の弾は押している間だけ自機から伸び続ける()
        {
            yield return LoadGame();
            UseAutoAim();
            SpawnAbovePlayer('M', 9).enabled = false;
            yield return null;
            Time.timeScale = 0.2f;
            yield return HoldUntilFired();
            var bullet = Bullets().Single();

            var length = BarLength(bullet);
            var normal = length;
            var since = Time.time;
            while (Time.time - since < 0.15f)
            {
                // 動いている自機からも離れない
                _gun.transform.position += Vector3.right * (5 * Time.deltaTime);
                yield return null;
                yield return null;
                Assert.That(BarLength(bullet), Is.GreaterThanOrEqualTo(length));
                length = BarLength(bullet);
            }

            Assert.That(length, Is.GreaterThan(normal + 1), "伸びていない");
            Assert.That(Vector2.Distance(BarEnd(bullet, 0), _gun.transform.position), Is.LessThan((_tuning.BulletSpeed * Time.deltaTime) + 0.05f), "自機から離れている");

            var bar = BarEnd(bullet, 1) - BarEnd(bullet, 0);
            Assert.That(Vector3.Angle(bar, Vector3.up), Is.GreaterThan(5), "自機が動いた分だけ傾いていない");
            Release(_keyboard.spaceKey);
            yield return null;
            yield return null;
            Assert.That(Vector3.Angle(BarEnd(bullet, 1) - BarEnd(bullet, 0), bar), Is.LessThan(3), "離した瞬間に向きが急に変わった");
            length = BarLength(bullet);
            var tail = BarEnd(bullet, 0);
            yield return new WaitForSeconds(0.7f / _tuning.BulletSpeed);
            Assert.That(BarLength(bullet), Is.EqualTo(length).Within(0.001f), "離した後に長さが変わった");
            Assert.That(BarEnd(bullet, 0).y, Is.GreaterThan(tail.y), "離した後も自機につながっている");

            Time.timeScale = 1;
            yield return WaitForBullets();
        }

        [UnityTest]
        public IEnumerator 押したまま着弾すると敵は消え弾は離すまで残る()
        {
            yield return LoadGame();
            var enemy = SpawnAbovePlayer('T', 5);
            yield return null;
            yield return HoldUntilFired();
            var bullet = Bullets().Single();

            yield return new WaitForSeconds((5 / _tuning.BulletSpeed) + 0.2f);
            Assert.That(enemy == null, Is.True, "離すまで敵が消えない");
            Assert.That(bullet != null, Is.True, "押している間に弾が消えた");
            Assert.That(BarLength(bullet), Is.GreaterThan(4));

            Release(_keyboard.spaceKey);
            yield return WaitForBullets();
        }

        [UnityTest]
        public IEnumerator 標的がない長点は領域の上端まで伸び離すと消える()
        {
            yield return LoadGame();
            yield return HoldUntilFired();
            var bullet = Bullets().Single();

            yield return new WaitForSeconds((_tuning.Field.height / _tuning.BulletSpeed) + 0.2f);
            Assert.That(bullet != null, Is.True, "押している間に弾が消えた");
            Assert.That(bullet.transform.position.y, Is.EqualTo(_tuning.Field.yMax).Within(0.001f));
            Assert.That(Vector2.Distance(BarEnd(bullet, 0), _gun.transform.position), Is.LessThan(0.01f));

            Release(_keyboard.spaceKey);
            yield return WaitForBullets();
        }

        [UnityTest]
        public IEnumerator 誤った長点は押したままでももとの長さで跳ね返る()
        {
            yield return LoadGame();
            SpawnAbovePlayer('E', 5).enabled = false;
            yield return null;
            yield return HoldUntilFired();
            var bullet = Bullets().Single();
            var longest = 0f;
            var since = Time.time;
            while (!bullet.IsBouncing && Time.time - since < 5)
            {
                longest = Mathf.Max(longest, BarLength(bullet));
                yield return null;
            }

            Assert.That(bullet.IsBouncing, Is.True);
            Assert.That(longest, Is.GreaterThan(2));
            Assert.That(BarLength(bullet), Is.EqualTo(1).Within(0.001f));
            yield return WaitForBullets();
        }

        [UnityTest]
        public IEnumerator 伸びている途中でフォーカスを失うと弾は自機から離れる()
        {
            yield return LoadGame();
            yield return HoldUntilFired();
            Assert.That(Bullets().Length, Is.EqualTo(1));
            _gun.SendMessage("OnApplicationFocus", false);
            yield return WaitForBullets();
        }

        [UnityTest]
        public IEnumerator 短点の弾は飛んでいる間も長さが変わらない()
        {
            yield return LoadGame();
            SpawnAbovePlayer('E', 9).enabled = false;
            yield return null;
            Time.timeScale = 0.2f;
            yield return TapUntilFired(_tuning.DashThreshold - 0.01);
            var bullet = Bullets().Single();
            var length = BarLength(bullet);
            var from = bullet.transform.position;
            yield return new WaitForSeconds(2 / _tuning.BulletSpeed);
            Assert.That(bullet.transform.position.y, Is.GreaterThan(from.y + 1));
            Assert.That(BarLength(bullet), Is.EqualTo(length).Within(0.001f));
        }

        [UnityTest]
        public IEnumerator ゲームパッドの南ボタンでも打てる()
        {
            yield return LoadGame();
            SpawnAbovePlayer('E', 5);
            yield return null;

            yield return Tap(0.1, InputSystem.AddDevice<Gamepad>().buttonSouth);
            Assert.That(Bullets().Single().Symbol, Is.EqualTo(MorseSymbol.Dot));
        }

        [UnityTest]
        public IEnumerator 画面から離れると押しかけの1打は取り消される()
        {
            yield return LoadGame();
            SpawnAbovePlayer('T', 5);
            yield return null;

            Press(_keyboard.spaceKey);
            yield return null;
            yield return null;
            _gun.SendMessage("OnApplicationFocus", false);
            currentTime += 1;
            yield return null;
            yield return null;
            Assert.That(Bullets(), Is.Empty);
        }

        [UnityTest]
        public IEnumerator 枠は狙っている敵に付き固定すると太くなる()
        {
            yield return LoadGame();
            UseAutoAim();
            var marker = Object.FindAnyObjectByType<TargetMarker>().GetComponent<LineRenderer>();
            yield return null;
            Assert.That(marker.enabled, Is.False);

            var enemy = SpawnAbovePlayer('I', 5);
            enemy.enabled = false; // 位置を比べるため、その場に止める
            yield return null;
            yield return null;
            Assert.That(marker.enabled, Is.True);
            Assert.That(marker.transform.position, Is.EqualTo(enemy.transform.position));
            var width = marker.widthMultiplier;

            yield return Tap(0.1);
            Assert.That(marker.widthMultiplier, Is.GreaterThan(width));
        }

        [UnityTest]
        public IEnumerator 照準は黄色い十字で文字にも符号にも重ならない([Values('O', 'E')] char letter)
        {
            yield return LoadGame();
            UseAutoAim();
            var enemy = SpawnAbovePlayer(letter, 5);
            enemy.enabled = false;
            yield return null;
            yield return null;
            var lines = Object.FindAnyObjectByType<TargetMarker>().GetComponentsInChildren<LineRenderer>();
            Assert.That(lines.Length, Is.EqualTo(4));

            var center = enemy.transform.position;
            var middles = lines.Select(line => line.bounds.center - center).ToArray();
            Assert.That(middles.Count(m => Mathf.Abs(m.x) < 0.01f && m.y > 0), Is.EqualTo(1), "上の線");
            Assert.That(middles.Count(m => Mathf.Abs(m.x) < 0.01f && m.y < 0), Is.EqualTo(1), "下の線");
            Assert.That(middles.Count(m => Mathf.Abs(m.y) < 0.01f && m.x < 0), Is.EqualTo(1), "左の線");
            Assert.That(middles.Count(m => Mathf.Abs(m.y) < 0.01f && m.x > 0), Is.EqualTo(1), "右の線");

            yield return Tap(letter == 'O' ? _tuning.DashThreshold + 0.05 : 0);
            foreach (var line in lines)
            {
                Assert.That(line.enabled, Is.EqualTo(letter == 'O'), "4本がそろって切り替わっていない");
                Assert.That(line.widthMultiplier, Is.EqualTo(lines[0].widthMultiplier));
                Assert.That(line.startWidth, Is.LessThan(line.endWidth / 2), "内側がとがっておらず、長点と見間違える");
                var drawn = DrawnBounds(line);
                Assert.That(drawn.max.x - center.x, Is.LessThan(StageScript.FormationSpacing - 0.4f), "隊列の隣の文字にかかっている");
                Color.RGBToHSV(line.startColor, out var hue, out var saturation, out var value);
                Assert.That(hue * 360, Is.InRange(45, 65), "黄色ではない");
                Assert.That(Mathf.Min(saturation, value), Is.GreaterThan(0.8f), "黄色ではない");
                foreach (var shape in enemy.GetComponentsInChildren<LineRenderer>())
                {
                    Assert.That(drawn.Intersects(shape.bounds), Is.False, $"{line.name} が {shape.name} に重なっている");
                }
            }
        }

        [UnityTest]
        public IEnumerator 標準の設定では自動で狙わず真上の敵にだけ当たる()
        {
            var fresh = ScriptableObject.CreateInstance<GameTuning>();
            var isAuto = fresh.AutoAim;
            Object.DestroyImmediate(fresh);
            Assert.That(isAuto, Is.False, "新しく作った設定");

            // 保存された設定のまま動かす
            yield return LoadGame();
            var aside = _spawner.Spawn('E', _gun.transform.position + new Vector3(3, 3));
            aside.enabled = false;
            yield return null;
            yield return Tap(0.05);
            Assert.That(aside.Target.IsDefeated, Is.False);

            aside.transform.position = _gun.transform.position + (Vector3.up * 3);
            yield return null;
            yield return Tap(0.05);
            Assert.That(aside == null || aside.Target.IsDefeated, Is.True);
        }

        [UnityTest]
        public IEnumerator 自力で狙う設定では真上の敵にだけ当たり照準は出ない()
        {
            yield return LoadGame();
            UseManualAim();
            var player = _gun.transform.position;
            var near = _spawner.Spawn('E', player + new Vector3(_tuning.AimReach + 0.05f, 3));
            var above = _spawner.Spawn('E', player + new Vector3(_tuning.AimReach - 0.05f, 6));
            near.enabled = above.enabled = false;
            yield return null;
            yield return null;
            Assert.That(Object.FindAnyObjectByType<TargetMarker>().GetComponent<LineRenderer>().enabled, Is.False);

            yield return TapUntilFired(0.05);
            Assert.That(near.Target.IsDefeated, Is.False, "真上にいない近い敵に当たった");
            Assert.That(above.Target.IsDefeated, Is.True);
            var bullet = Bullets().Single();
            for (var i = 0; i < 6000 && bullet != null; i++)
            {
                Assert.That(bullet.transform.position.x, Is.EqualTo(player.x).Within(0.001f), "弾が曲がった");
                yield return null;
            }

            Assert.That(above == null, Is.True);
        }

        [UnityTest]
        public IEnumerator 自力で狙う設定では隊列の隣と範囲が重なっても近いほうに当たる()
        {
            yield return LoadGame();
            UseManualAim();
            var player = _gun.transform.position;
            var half = StageScript.FormationSpacing / 2;
            Assert.That(_tuning.AimReach, Is.GreaterThan(half + 0.02f), "範囲が重ならない設定では、確かめられない");
            var far = _spawner.Spawn('E', player + new Vector3(-half - 0.01f, 6));
            var near = _spawner.Spawn('E', player + new Vector3(half - 0.01f, 6));
            far.enabled = near.enabled = false;
            yield return null;

            yield return TapUntilFired(0.05);
            Assert.That(near.Target.IsDefeated, Is.True);
            Assert.That(far.Target.IsDefeated, Is.False);
        }

        [UnityTest]
        public IEnumerator 自力で狙う設定では外した弾はまっすぐ上へ抜けて罰はない()
        {
            yield return LoadGame();
            UseManualAim();
            var keeper = Object.FindAnyObjectByType<ScoreKeeper>();
            var player = _gun.transform.position;
            var aside = _spawner.Spawn('T', player + new Vector3(2, 3));
            var below = _spawner.Spawn('T', player + new Vector3(0, -1));
            aside.enabled = below.enabled = false;
            keeper.Score.Record(new Shot(MorseSymbol.Dot, new CodedTarget(new[] { MorseSymbol.Dot }), StrikeResult.Defeated), _tuning.ScoreRules);
            yield return null;

            yield return Tap(0.05);
            Assert.That(aside.Target.Progress + below.Target.Progress, Is.Zero);
            Assert.That(keeper.Keying.AccuracyPercent, Is.Null, "外した弾が誤りに数えられた");
            Assert.That(keeper.Score.Combo, Is.EqualTo(1), "外した弾でコンボが切れた");
            Assert.That(Bullets().Single().transform.position.x, Is.EqualTo(player.x));
            yield return WaitForBullets();
        }

        [UnityTest]
        public IEnumerator 自力で狙う設定では弾を外すと打ちかけの符号が最初に戻る()
        {
            yield return LoadGame();
            UseManualAim();
            var keeper = Object.FindAnyObjectByType<ScoreKeeper>();
            var player = _gun.transform.position;
            var enemy = SpawnAbovePlayer('I', 6);
            enemy.enabled = false;
            yield return null;

            // 離れるだけなら残り、戻って続きを打てる
            yield return Tap(0.05);
            _gun.transform.position = player + (Vector3.right * 2);
            yield return null;
            yield return null;
            Assert.That(enemy.Target.Progress, Is.EqualTo(1));
            Assert.That(KeyedLines().Length, Is.EqualTo(1));

            yield return Tap(0.05);
            Assert.That(enemy.Target.Progress, Is.Zero);
            Assert.That(KeyedLines(), Is.Empty, "戻ったのに、打ちかけの表示が残っている");
            Assert.That(keeper.Keying.AccuracyPercent, Is.EqualTo(100), "外した弾が誤りに数えられた");

            _gun.transform.position = player;
            yield return null;
            yield return Tap(0.05);
            Assert.That(enemy.Target.IsDefeated, Is.False);
            yield return Tap(0.05);
            Assert.That(enemy.Target.IsDefeated, Is.True);
        }

        [UnityTest]
        public IEnumerator 自力で狙う設定では押したまま左右に動いても弾は傾かない()
        {
            yield return LoadGame();
            UseManualAim();
            yield return HoldUntilFired();
            var bullet = Bullets().Single();
            var x = bullet.transform.position.x;
            _gun.transform.position += Vector3.right;
            yield return new WaitForSeconds(3 / _tuning.BulletSpeed);
            Assert.That(BarLength(bullet), Is.GreaterThan(1.5f));

            // 根元は自機から出て、先端は最初に撃った位置から真上へ進む
            var points = Shape(bullet);
            Assert.That(points[0].x, Is.EqualTo(_gun.transform.position.x).Within(0.001f));
            Assert.That(points[^1].x, Is.EqualTo(x).Within(0.001f));
            Release(_keyboard.spaceKey);
            yield return WaitForBullets();
        }

        [UnityTest]
        public IEnumerator 押したまま動くと弾は自機の通った跡に沿って曲がり離した後も形を保つ()
        {
            yield return LoadGame();
            UseManualAim();
            Time.timeScale = 0.2f;
            yield return HoldUntilFired();
            var bullet = Bullets().Single();
            var start = _gun.transform.position;

            // 右へ動いてから、左へ戻る
            foreach (var direction in new[] { Vector3.right, Vector3.left })
            {
                var since = Time.time;
                while (Time.time - since < 0.12f)
                {
                    _gun.transform.position += direction * (_tuning.PlayerSpeed * Time.deltaTime);
                    yield return null;
                    Assert.That(Shape(bullet)[0].x, Is.EqualTo(_gun.transform.position.x).Within(0.1f), "根元が自機から離れた");
                }
            }

            yield return null;
            var points = Shape(bullet);
            AssertRises(points);
            Assert.That(points.Max(point => point.x) - start.x, Is.GreaterThan(0.4f), "動いた跡に沿って曲がっていない");
            Assert.That(points[^1].x, Is.EqualTo(start.x).Within(0.001f));

            Release(_keyboard.spaceKey);
            yield return null;
            yield return null;
            var before = Shape(bullet);
            yield return new WaitForSeconds(0.5f / _tuning.BulletSpeed);
            var after = Shape(bullet);
            Assert.That(after.Length, Is.EqualTo(before.Length));
            var rise = after[0].y - before[0].y;
            Assert.That(rise, Is.GreaterThan(0.4f), "離した後も自機につながっている");
            for (var i = 0; i < before.Length; i++)
            {
                Assert.That(Vector3.Distance(after[i], before[i] + (Vector3.up * rise)), Is.LessThan(0.01f), $"{i} 番目の点が真上へ進んでいない");
            }

            Time.timeScale = 1;
            yield return WaitForBullets();
        }

        [UnityTest]
        public IEnumerator 曲がった弾は着弾した高さより上へはみ出さず離すと縮んで消える()
        {
            yield return LoadGame();
            UseManualAim();
            var enemy = SpawnAbovePlayer('T', 4);
            enemy.enabled = false;
            var top = enemy.transform.position.y + 0.5f;
            yield return null;
            yield return HoldUntilFired();
            var bullet = Bullets().Single();
            var since = Time.time;
            while (Time.time - since < 0.4f)
            {
                _gun.transform.position += Vector3.right * (3 * Time.deltaTime);
                yield return null;
                Assert.That(Shape(bullet).Max(point => point.y), Is.LessThan(top + 0.01f));
            }

            Assert.That(enemy == null, Is.True);
            Time.timeScale = 0.2f;
            Release(_keyboard.spaceKey);
            yield return null;
            yield return null;
            var first = Shape(bullet)[0].y;
            var root = first;
            var halfway = false;
            for (since = Time.time; bullet != null && Time.time - since < 1;)
            {
                var points = Shape(bullet);
                Assert.That(points[0].y, Is.GreaterThanOrEqualTo(root), "縮んでいない");
                Assert.That(points.Max(point => point.y), Is.LessThan(top + 0.01f));
                root = points[0].y;
                halfway |= root > first + 1 && root < top - 1;
                yield return null;
            }

            Assert.That(bullet == null, Is.True);
            Assert.That(halfway, Is.True, "縮まずに、いきなり消えた");
        }

        [UnityTest]
        public IEnumerator 動きながら撃っても弾に段ができない()
        {
            yield return LoadGame();
            UseManualAim();
            Time.timeScale = 0.2f;
            var start = currentTime;
            Press(_keyboard.spaceKey, start);
            yield return null;
            currentTime = start + _tuning.DashThreshold + 0.01;
            var since = Time.time;
            while (Time.time - since < 0.1f)
            {
                _gun.transform.position += Vector3.right * (_tuning.PlayerSpeed * Time.deltaTime);
                yield return null;
            }

            yield return null;
            var points = Shape(Bullets().Single());
            Assert.That(points.Length, Is.GreaterThan(3));
            AssertRises(points);
        }

        [UnityTest]
        public IEnumerator 長点になってすぐ離すともとの長さのまっすぐな棒で飛ぶ()
        {
            yield return LoadGame();
            UseManualAim();
            Time.timeScale = 0.05f;
            yield return HoldUntilFired();
            var bullet = Bullets().Single();
            _gun.transform.position += Vector3.right * 0.1f;
            Release(_keyboard.spaceKey);
            yield return null;
            yield return null;
            var points = Shape(bullet);
            Assert.That(points.Length, Is.EqualTo(2));
            Assert.That(points[1].x, Is.EqualTo(points[0].x).Within(0.001f));
            Assert.That(points[1].y - points[0].y, Is.EqualTo(1).Within(0.001f));
        }

        [UnityTest]
        public IEnumerator 背景はグレーで自機と敵と弾は白い()
        {
            yield return LoadGame();
            var background = Camera.main.backgroundColor;
            Assert.That(background.maxColorComponent, Is.InRange(0.2f, 0.45f));
            Assert.That(background.r, Is.EqualTo(background.g).Within(0.01f).And.EqualTo(background.b).Within(0.01f));

            var enemy = SpawnAbovePlayer('A', 8);
            Object.FindAnyObjectByType<EnemyShots>().Fire(new Vector2(3, 3));
            yield return null;
            yield return Tap(0.05);
            Assert.That(_gun.GetComponent<LineRenderer>().startColor, Is.EqualTo(Color.white), "自機");
            Assert.That(Bullets().Single().GetComponent<LineRenderer>().startColor, Is.EqualTo(Color.white), "弾");
            Assert.That(Object.FindAnyObjectByType<EnemyShot>().GetComponent<LineRenderer>().startColor, Is.EqualTo(Color.white), "敵弾");
            var label = enemy.GetComponentInChildren<CodeLabel>().transform;
            var strokes = enemy.GetComponentsInChildren<LineRenderer>().Where(line => !line.transform.IsChildOf(label));
            Assert.That(strokes.Select(line => line.startColor), Is.All.EqualTo(Color.white), "敵");
        }

        [UnityTest]
        public IEnumerator 敵の符号は打ち終えた分だけ光る()
        {
            yield return LoadGame();
            var enemy = SpawnAbovePlayer('A', 5);
            yield return null;
            var symbols = enemy.GetComponentInChildren<CodeLabel>().GetComponentsInChildren<LineRenderer>();
            Assert.That(symbols.Length, Is.EqualTo(2));
            Assert.That(Length(symbols[1]), Is.GreaterThan(Length(symbols[0]) * 2), "短点と長点を見分けられない");
            var dot = symbols[0].bounds.size;
            Assert.That(dot.x / dot.y, Is.InRange(0.8f, 1.25f), $"短点が丸くない {dot}");
            Assert.That(symbols[0].transform.position.x, Is.LessThan(symbols[1].transform.position.x));
            Assert.That(symbols[0].startColor, Is.EqualTo(symbols[1].startColor));
            var waiting = symbols[1].startColor;

            yield return Tap(0.1);
            Assert.That(symbols[0].startColor, Is.Not.EqualTo(waiting));
            Assert.That(symbols[1].startColor, Is.EqualTo(waiting));
        }

        [UnityTest]
        public IEnumerator 敵は設定の速さで下り画面の下で消える()
        {
            yield return LoadGame();
            var enemy = _spawner.Spawn('E', new Vector2(0, 0));
            var elapsed = 0f;
            for (var i = 0; i < 10; i++)
            {
                yield return null;
                elapsed += Time.deltaTime;
            }

            Assert.That(enemy.transform.position.y, Is.EqualTo(-_tuning.EnemySpeed * elapsed).Within(0.001f));
            Assert.That(enemy.transform.position.x, Is.Zero);

            enemy.transform.position = new Vector3(0, _tuning.Field.yMin - 2);
            yield return null;
            yield return null;
            Assert.That(enemy == null, Is.True);
            Assert.That(_spawner.Enemies, Is.Empty);
        }

        [UnityTest]
        public IEnumerator 設定した順と間隔で領域の上から敵が出る()
        {
            yield return LoadGame();
            var field = _tuning.Field;
            _spawner.Begin(StageScript.Parse("0.5 E straight 0\n1.5 T straight 1\n2.5 SO straight 0.5"));
            _spawner.enabled = true;
            Time.timeScale = 10;
            var seen = new System.Collections.Generic.List<(Enemy Enemy, float Time)>();
            var since = Time.time;
            while (seen.Count < 4 && Time.time - since < 30)
            {
                yield return null;
                foreach (var enemy in _spawner.Enemies.Where(e => seen.All(s => s.Enemy != e)))
                {
                    seen.Add((enemy, Time.time - since));
                    Assert.That(enemy.transform.position.y, Is.GreaterThan(field.yMax - 1));
                }
            }

            Assert.That(new string(seen.Select(s => s.Enemy.Letter).ToArray()), Is.EqualTo("ETSO"));
            Assert.That(seen.Select(s => s.Time), Is.EqualTo(new[] { 0.5f, 1.5f, 2.5f, 2.5f }).Within(0.4f));
            var expected = new[] { field.xMin + 1, field.xMax - 1, -StageScript.FormationSpacing / 2, StageScript.FormationSpacing / 2 };
            Assert.That(seen.Select(s => s.Enemy.transform.position.x), Is.EqualTo(expected).Within(0.001f));
        }

        [UnityTest]
        public IEnumerator 蛇行する敵は決めた幅で左右に揺れて元の位置に戻る()
        {
            yield return LoadGame();
            var enemy = _spawner.Spawn('E', new Vector2(1, 5), EnemyMotion.Weave);
            Time.timeScale = 5;
            var start = Time.time;
            var min = float.MaxValue;
            var max = float.MinValue;
            while (Time.time - start < _tuning.WeavePeriod)
            {
                yield return null;
                min = Mathf.Min(min, enemy.transform.position.x);
                max = Mathf.Max(max, enemy.transform.position.x);
            }

            Assert.That(max, Is.EqualTo(1 + _tuning.WeaveWidth).Within(0.05f));
            Assert.That(min, Is.EqualTo(1 - _tuning.WeaveWidth).Within(0.05f));
            Assert.That(enemy.transform.position.x, Is.EqualTo(1).Within(0.3f));
            Assert.That(enemy.transform.position.y, Is.EqualTo(5 - (_tuning.EnemySpeed * (Time.time - start))).Within(0.01f));
        }

        [UnityTest]
        public IEnumerator 符号表のどの文字でも敵を出せる()
        {
            yield return LoadGame();
            foreach (var letter in MorseCode.Letters)
            {
                var enemy = _spawner.Spawn(letter, Vector2.zero);
                var label = enemy.GetComponentInChildren<CodeLabel>().transform;
                var strokes = enemy.GetComponentsInChildren<LineRenderer>().Where(l => !l.transform.IsChildOf(label));
                Assert.That(strokes.Count(), Is.EqualTo(LineShapes.Letter(letter).Length), $"{letter}");
            }
        }

        public override void TearDown()
        {
            Time.timeScale = 1;
            InputSystem.onAfterUpdate -= _afterInput;
            _afterInput = null;
            Object.DestroyImmediate(_trialTuning);
            base.TearDown();
        }

        private IEnumerator LoadGame()
        {
            _keyboard = InputSystem.AddDevice<Keyboard>();
            yield return SceneManager.LoadSceneAsync(0);
            yield return null;
            _spawner = Object.FindAnyObjectByType<EnemySpawner>();
            _gun = Object.FindAnyObjectByType<PlayerGun>();
            _tuning = Resources.FindObjectsOfTypeAll<GameTuning>().Single();
            _spawner.enabled = false;
            foreach (var enemy in _spawner.Enemies)
            {
                Object.Destroy(enemy.gameObject);
            }

            yield return null;
        }

        private void UseManualAim()
        {
            _trialTuning = AimMode.Use(_gun, _tuning, false);
        }

        private void UseAutoAim()
        {
            _trialTuning = AimMode.Use(_gun, _tuning, true);
        }

        private Enemy SpawnAbovePlayer(char letter, float distance)
        {
            return _spawner.Spawn(letter, _gun.transform.position + (Vector3.up * distance));
        }

        /// <summary>ボタンを指定した秒数だけ押して離し、表示に反映されるまで進める。</summary>
        private IEnumerator Tap(double seconds, ButtonControl button = null)
        {
            yield return TapUntilFired(seconds, button);
            yield return null;
        }

        /// <summary>ボタンを指定した秒数だけ押して離し、弾が出たフレームで止める。</summary>
        private IEnumerator TapUntilFired(double seconds, ButtonControl button = null)
        {
            button ??= _keyboard.spaceKey;
            var start = currentTime;
            Press(button, start);
            yield return null;
            yield return null;
            currentTime = start + seconds;
            Release(button, start + seconds);
            yield return null;
        }

        /// <summary>ボタンを押したまま境界を超え、長点が出たところで止める。</summary>
        private IEnumerator HoldUntilFired()
        {
            var start = currentTime;
            Press(_keyboard.spaceKey, start);
            yield return null;
            currentTime = start + _tuning.DashThreshold + 0.01;
            for (var i = 0; i < 10 && Bullets().Length == 0; i++)
            {
                yield return null;
            }
        }

        /// <summary>端が平らな2点の線の、実際に描かれる範囲。LineRenderer.bounds は、線の先にも太さの半分の余白が付く。</summary>
        private static Bounds DrawnBounds(LineRenderer line)
        {
            Assert.That(line.positionCount, Is.EqualTo(2));
            Assert.That(line.numCapVertices, Is.Zero, "端が平らではない");
            var ends = new[] { line.transform.TransformPoint(line.GetPosition(0)), line.transform.TransformPoint(line.GetPosition(1)) };
            var side = Vector3.Cross((ends[1] - ends[0]).normalized, Vector3.forward);
            var bounds = new Bounds(ends[0], Vector3.zero);
            for (var i = 0; i < 2; i++)
            {
                var half = side * (line.widthCurve.Evaluate(i) * line.widthMultiplier / 2);
                bounds.Encapsulate(ends[i] + half);
                bounds.Encapsulate(ends[i] - half);
            }

            return bounds;
        }

        /// <summary>弾の棒の端。0が後ろ、1が先</summary>
        private static Vector3 BarEnd(Bullet bullet, int index)
        {
            return bullet.transform.TransformPoint(bullet.GetComponent<LineRenderer>().GetPosition(index));
        }

        /// <summary>後ろの端から先まで、必ず上へ進んでいる。真横の線があると、段になって見える。</summary>
        private static void AssertRises(Vector3[] points)
        {
            for (var i = 1; i < points.Length; i++)
            {
                Assert.That(points[i].y - points[i - 1].y, Is.GreaterThan(0.001f), $"{i} 番目の点で、真横に折れているか折り返している");
            }
        }

        /// <summary>弾の線を、後ろの端から先へ向かって返す。</summary>
        private static Vector3[] Shape(Bullet bullet)
        {
            var line = bullet.GetComponent<LineRenderer>();
            return Enumerable.Range(0, line.positionCount).Select(i => bullet.transform.TransformPoint(line.GetPosition(i))).ToArray();
        }

        private static float BarLength(Bullet bullet)
        {
            return Length(bullet.GetComponent<LineRenderer>());
        }

        private static IEnumerator Frames(int count)
        {
            for (var i = 0; i < count; i++)
            {
                yield return null;
            }
        }

        private static IEnumerator WaitForBullets()
        {
            for (var i = 0; i < 600 && Bullets().Length > 0; i++)
            {
                yield return null;
            }

            Assert.That(Bullets(), Is.Empty, "弾が消えない");
        }

        private static string ShownText()
        {
            return string.Join("\n", Object.FindObjectsByType<Text>().Select(text => text.text));
        }

        private static Bullet[] Bullets()
        {
            return Object.FindObjectsByType<Bullet>();
        }

        /// <summary>自機のそばに並ぶ線を、打った順に返す。</summary>
        private static LineRenderer[] KeyedLines()
        {
            return Object.FindAnyObjectByType<KeyedCodeView>().GetComponentsInChildren<LineRenderer>();
        }

        private static float Length(LineRenderer line)
        {
            return Vector3.Distance(line.GetPosition(0), line.GetPosition(1));
        }
    }
}
