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
    /// <summary>射手の動きと、敵弾が自機に当たるまでを、実際のシーンで確かめる。</summary>
    public class ShooterTests
    {
        private PlayerBody _player;
        private EnemySpawner _spawner;
        private EnemyShots _shots;
        private GameSession _session;
        private GameTuning _tuning;

        [SetUp]
        public void SetUp()
        {
            // 早送り中に実行環境が引っかかっても、1フレームで大きく進まないようにする
            Time.captureDeltaTime = 1 / 60f;
        }

        [TearDown]
        public void TearDown()
        {
            Time.captureDeltaTime = 0;
            Time.timeScale = 1;
        }

        [UnityTest]
        public IEnumerator 射手は上部で止まって一定の間隔で撃ちその後下りる()
        {
            yield return LoadGame();
            var enemy = _spawner.Spawn('E', new Vector2(-2, _tuning.ShooterStop + 0.5f), EnemyMotion.Shooter);
            Time.timeScale = 5;

            // 止まるまでは撃たない
            while (enemy.transform.position.y > _tuning.ShooterStop)
            {
                Assert.That(_shots.Shots, Is.Empty);
                yield return null;
            }

            var stopped = enemy.transform.position;
            var start = Time.time;
            var seen = new System.Collections.Generic.List<EnemyShot>();
            while (enemy.transform.position == stopped && Time.time - start < 60)
            {
                yield return null;
                seen.AddRange(_shots.Shots.Except(seen).ToArray());
            }

            Assert.That(Time.time - start, Is.EqualTo(_tuning.ShooterStay).Within(0.5f));
            Assert.That(seen.Count, Is.EqualTo((int)(_tuning.ShooterStay / _tuning.ShotInterval)));
            Assert.That(stopped.y, Is.EqualTo(_tuning.ShooterStop).Within(0.5f));

            var y = enemy.transform.position.y;
            yield return null;
            Assert.That(enemy.transform.position.y, Is.LessThan(y));
        }

        [UnityTest]
        public IEnumerator 弾幕を重ねた射手は書いた順に円と扇を使い回す()
        {
            yield return LoadGame();
            var script = StageScript.Parse("0 E shooter 0\n0 T shooter 0.5\n0 A shooter 1");
            _spawner.Begin(script.WithBarrage("shooter ring 1 8\nshooter fan 0.5 3"));
            _spawner.enabled = true;
            yield return null;
            var (ring, fan, again) = (_spawner.Enemies[0], _spawner.Enemies[1], _spawner.Enemies[2]);
            Assert.That(new[] { ring, fan, again }.Select(enemy => enemy.Attack.Kind), Is.EqualTo(new[] { BossAttackKind.Ring, BossAttackKind.Fan, BossAttackKind.Ring }));
            Object.Destroy(again.gameObject);

            // 先に、間隔の短い扇の3発が出て、次に円の8発が加わる
            yield return CountAtFirstShot(3);
            var middle = _shots.Shots[1].transform.position;
            var toward = ((Vector2)(_shots.Shots[1].PositionAfter(1) - (Vector2)middle)).normalized;
            Assert.That(Vector2.Angle(toward, _shots.ToPlayer(middle)), Is.LessThan(1), "真ん中の弾が自機へ向かわない");
            Object.Destroy(fan.gameObject);
            foreach (var shot in _shots.Shots.ToArray())
            {
                Object.Destroy(shot.gameObject);
            }

            yield return null;
            yield return CountAtFirstShot(8);

            // 表を重ねなければ、いままでどおり3体が1発ずつ
            Object.Destroy(ring.gameObject);
            _shots.Clear();
            yield return null;
            _spawner.Begin(script);
            yield return CountAtFirstShot(3);
        }

        [UnityTest]
        public IEnumerator 弾幕を重ねると直進と蛇行の敵も撃ち壁と単語と近い敵は撃たない()
        {
            yield return LoadGame();
            var script = StageScript.Parse("0 E straight 0\n0 T weave 1\n0 [AN] straight 0.5\n0 ***X**** wall");
            _player.enabled = false;
            _spawner.enabled = true;

            // 重ねなければ、だれも撃たない
            _spawner.Begin(script);
            yield return Wait(_tuning.EnemyFirstShot + 0.5f);
            Assert.That(_shots.Shots, Is.Empty);
            foreach (var enemy in _spawner.Enemies)
            {
                Object.Destroy(enemy.gameObject);
            }

            _spawner.Begin(script.WithBarrage("enemy fan 1.5 1\nenemy fan 1.5 3"));
            yield return null;
            var fired = _spawner.Enemies.Select(enemy => (enemy.Letter, enemy.Attack?.Amount)).ToArray();
            Assert.That(fired, Is.EqualTo(new (char, float?)[] { ('E', 1), ('T', 3), ('A', null), ('N', null), ('X', null) }));
            yield return CountAtFirstShot(4);
            yield return Wait(1.3f);
            Assert.That(_shots.Shots.Count, Is.EqualTo(4), "間隔より早く撃った");

            // 撃破が確定した敵と、自機に近い敵は、次の番が来ても撃たない
            var (first, second) = (_spawner.Enemies[0], _spawner.Enemies[1]);
            first.Target.Strike(MorseSymbol.Dot);
            _shots.Clear();
            _player.transform.position = second.transform.position + (Vector3.down * (_tuning.EnemyHoldDistance - 0.5f));
            yield return Wait(0.6f);
            Assert.That(_shots.Shots, Is.Empty);

            // 離れると、まとめてではなく、次の番から撃つ
            _player.transform.position = new Vector3(0, _tuning.Field.yMin + 0.5f);
            yield return Wait(1.5f);
            Assert.That(_shots.Shots.Count, Is.EqualTo(3));
        }

        private static IEnumerator Wait(float seconds)
        {
            for (var start = Time.time; Time.time - start < seconds;)
            {
                yield return null;
            }
        }

        private IEnumerator CountAtFirstShot(int count)
        {
            for (var start = Time.time; _shots.Shots.Count == 0 && Time.time - start < 10;)
            {
                yield return null;
            }

            Assert.That(_shots.Shots.Count, Is.EqualTo(count));
        }

        [UnityTest]
        public IEnumerator 弾は撃った時の自機へまっすぐ飛び領域の外で消える()
        {
            yield return LoadGame();
            var from = new Vector2(-3, 4);
            var aim = ((Vector2)_player.transform.position - from).normalized;
            _shots.Fire(from);
            var shot = _shots.Shots.Single();
            _player.transform.position += Vector3.right * 3;
            var start = Time.time;
            for (var i = 0; i < 20; i++)
            {
                yield return null;
            }

            var moved = (Vector2)shot.transform.position - from;
            Assert.That(moved.magnitude, Is.EqualTo(_tuning.ShotSpeed * (Time.time - start)).Within(0.01f));
            Assert.That(Vector2.Dot(moved.normalized, aim), Is.EqualTo(1).Within(0.001f));

            Time.timeScale = 5;
            var lastY = 0f;
            var step = 0f;
            while (shot != null && Time.time - start < 10)
            {
                lastY = shot.transform.position.y;
                yield return null;
                step = _tuning.ShotSpeed * Time.deltaTime;
            }

            // 端を越えたフレームの弾が見えるかは決まっていないため、前後1フレーム分の幅で比べる
            Assert.That(lastY, Is.EqualTo(_tuning.Field.yMin).Within((2 * step) + 0.05f));

            Assert.That(_shots.Shots, Is.Empty);
            Assert.That(_player.Life.Remaining, Is.EqualTo(_tuning.MaxLife));
        }

        [UnityTest]
        public IEnumerator 弾に当たると体力が減って弾が消え無敵の間は素通りする()
        {
            yield return LoadGame();
            var at = (Vector2)_player.transform.position;
            _shots.Fire(at + (Vector2.up * (_tuning.HitRadius + _tuning.ShotRadius + 0.3f)));
            yield return null;
            Assert.That(_player.Life.Remaining, Is.EqualTo(_tuning.MaxLife), "触れる前に当たった");

            var start = Time.time;
            while (_player.Life.Remaining == _tuning.MaxLife && Time.time - start < 5)
            {
                yield return null;
            }

            Assert.That(_player.Life.Remaining, Is.EqualTo(_tuning.MaxLife - 1));
            yield return null;
            Assert.That(_shots.Shots, Is.Empty, "当たった弾が残っている");

            _shots.Fire(at + (Vector2.up * 0.1f));
            yield return null;
            yield return null;
            Assert.That(_player.Life.IsInvincible(Time.time), Is.True);
            Assert.That(_player.Life.Remaining, Is.EqualTo(_tuning.MaxLife - 1));
            Assert.That(_shots.Shots.Count, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator 弾は設定した半径の円で当たる()
        {
            yield return LoadGame();
            _shots.Fire(new Vector2(1, 2));
            var shot = _shots.Shots.Single();
            var center = (Vector2)shot.transform.position;
            var reach = _tuning.HitRadius + _tuning.ShotRadius;

            Assert.That(shot.Touches(center + (Vector2.right * (reach - 0.01f)), _tuning.HitRadius), Is.True);
            Assert.That(shot.Touches(center + (Vector2.right * (reach + 0.01f)), _tuning.HitRadius), Is.False);
            Assert.That(shot.Touches(center + (Vector2.one.normalized * (reach + 0.01f)), _tuning.HitRadius), Is.False);
        }

        [UnityTest]
        public IEnumerator 自機と同じ位置から撃った弾も止まらずに飛ぶ()
        {
            yield return LoadGame();
            _player.enabled = false;
            _shots.Fire(_player.transform.position);
            var shot = _shots.Shots.Single();
            yield return null;
            yield return null;
            Assert.That(shot.transform.position.y, Is.LessThan(_player.transform.position.y));
        }

        [UnityTest]
        public IEnumerator 撃破が確定した射手は撃たない()
        {
            yield return LoadGame();
            var enemy = _spawner.Spawn('E', new Vector2(-2, _tuning.ShooterStop), EnemyMotion.Shooter);
            enemy.Target.Strike(MorseSymbol.Dot);
            Time.timeScale = 5;
            var start = Time.time;
            while (Time.time - start < _tuning.ShotInterval * 2)
            {
                yield return null;
                Assert.That(_shots.Shots, Is.Empty);
            }
        }

        [UnityTest]
        public IEnumerator ステージの倍率は敵と弾の速さと撃つ間隔に掛かる()
        {
            yield return LoadGame();
            _player.enabled = false;
            _spawner.Begin(StageScript.Parse("speed 1.5\nshotspeed 2\nshotinterval 0.5\n1000 E straight 0.5"));
            var falling = _spawner.Spawn('E', new Vector2(3, 5));
            _spawner.Spawn('T', new Vector2(-3, _tuning.ShooterStop), EnemyMotion.Shooter);
            var start = Time.time;
            yield return Until(() => _shots.Shots.Count > 0);
            Assert.That(Time.time - start, Is.EqualTo(_tuning.ShotInterval * 0.5f).Within(0.1f));
            Assert.That(5 - falling.transform.position.y, Is.EqualTo(_tuning.EnemySpeed * 1.5f * (Time.time - start)).Within(0.1f));

            var shot = _shots.Shots.Single();
            var from = shot.transform.position;
            var fired = Time.time;
            yield return Until(() => Time.time - fired > 0.5f);
            Assert.That((shot.transform.position - from).magnitude, Is.EqualTo(_tuning.ShotSpeed * 2 * (Time.time - fired)).Within(0.05f));
        }

        [UnityTest]
        public IEnumerator ステージの倍率はボスの下りる速さと撃つ間隔に掛かる()
        {
            yield return LoadGame();
            _player.enabled = false;
            _spawner.Begin(StageScript.Parse("speed 2\nshotinterval 0.5\n1000 E straight 0.5"));
            var boss = _spawner.SpawnBoss("PHOENIX");
            var start = Time.time;
            yield return Until(() => boss.transform.position.y <= _tuning.BossStop);
            Assert.That(Time.time - start, Is.EqualTo(_tuning.EntranceTime + ((_tuning.Field.yMax + Enemy.HalfHeight - _tuning.EntranceDistance - _tuning.BossStop) / (_tuning.EnemySpeed * 2))).Within(0.1f));

            start = Time.time;
            yield return Until(() => _shots.Shots.Count > 0);
            Assert.That(Time.time - start, Is.EqualTo(_tuning.BossShotInterval * 0.5f).Within(0.1f));

            // 揺れの端まで動いても、端の文字がはみ出さない
            yield return Until(() => Time.time - start > _tuning.BossSwayPeriod / 4);
            var right = _spawner.Enemies.Max(part => part.transform.position.x) + 0.5f;
            Assert.That(right, Is.EqualTo(_tuning.Field.xMax).Within(0.05f));
        }

        private static IEnumerator Until(System.Func<bool> condition)
        {
            var start = Time.time;
            while (!condition())
            {
                Assert.That(Time.time - start, Is.LessThan(10), "待っても起きない");
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator 終わった後は新しい弾が出ずクリアなら残りの弾も消える()
        {
            yield return LoadGame();
            _shots.Fire(new Vector2(-3, 4));
            _spawner.Begin(StageScript.Parse(""));
            yield return null;
            yield return null;
            Assert.That(_session.IsCleared, Is.True);
            Assert.That(_shots.Shots, Is.Empty);

            yield return LoadGame();
            for (var i = 1; !_player.Life.IsGone; i++)
            {
                _player.Life.TakeHit(Time.time + (i * 100));
            }

            yield return null;
            yield return null;
            Assert.That(_session.IsOver, Is.True);
            _shots.Fire(new Vector2(-3, 4));
            Assert.That(_shots.Shots, Is.Empty);
        }

        private IEnumerator LoadGame()
        {
            yield return SceneManager.LoadSceneAsync("Game");
            yield return null;
            _player = Object.FindAnyObjectByType<PlayerBody>();
            _spawner = Object.FindAnyObjectByType<EnemySpawner>();
            _shots = Object.FindAnyObjectByType<EnemyShots>();
            _session = Object.FindAnyObjectByType<GameSession>();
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
