using System.Collections;
using System.Linq;
using System.Reflection;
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
    /// <summary>TITAN の動き、壊す順番、攻撃を、実際のシーンで確かめる。</summary>
    public class BossTests : SteadyInputTestFixture
    {
        private PlayerGun _gun;
        private PlayerBody _player;
        private EnemySpawner _spawner;
        private EnemyShots _shots;
        private GameSession _session;
        private GameTuning _tuning;
        private MorsePerformer _performer;
        private float _interval;
        private Enemy _aimed;
        private GameTuning _trialTuning;

        public override void TearDown()
        {
            Time.timeScale = 1;
            _performer?.Dispose();
            _performer = null;
            Object.DestroyImmediate(_trialTuning);
            StageChoice.ChosenMode = null;
            base.TearDown();
        }

        [UnityTest]
        public IEnumerator 左の文字から順に狙い全部壊すとクリアになる()
        {
            StageChoice.ChosenMode = GameMode.Learn;
            yield return LoadGame();
            _player.enabled = false;
            _spawner.Begin(StageScript.Parse("0 TITAN boss"));
            _spawner.enabled = true;
            yield return null;
            yield return null;
            var parts = _spawner.Enemies.ToArray();
            Assert.That(new string(parts.Select(part => part.Letter).ToArray()), Is.EqualTo("TITAN"));
            Assert.That(parts.Select(part => part.transform.position.x), Is.Ordered);

            var boss = Object.FindAnyObjectByType<Boss>();
            yield return UntilOpen(boss);
            for (var i = 0; i < parts.Length; i++)
            {
                Assert.That(boss.OpenPart, Is.SameAs(parts[i]));
                AimAt(parts[i]);
                Assert.That(_session.IsOver, Is.False);
                yield return Perform(parts[i].Letter.ToString());
                Assert.That(parts.Count(part => part == null || part.Target.IsDefeated), Is.EqualTo(i + 1));
            }

            yield return Until(() => _session.IsOver, 5);
            Assert.That(_session.IsCleared, Is.True);

            // 消えるのはフレームの終わりで、クリアを見た瞬間にはまだ残っていることがある
            yield return null;
            Assert.That(Object.FindObjectsByType<Boss>(), Is.Empty);
        }

        [UnityTest]
        public IEnumerator 現れるか組み変わってから撃ち始めるまでは狙えず印も出ない()
        {
            yield return LoadGame();
            _player.enabled = false;
            _spawner.Begin(StageScript.Parse("0 TI boss\nfan 9 1\nAT next\nfan 9 1"));
            _spawner.enabled = true;
            yield return Until(() => _spawner.Enemies.Count == 2, 1);
            var boss = Object.FindAnyObjectByType<Boss>();
            var word = boss.GetComponent<WordEnemy>();
            var marks = boss.GetComponentsInChildren<LineRenderer>().Where(line => line.name is "Pointer" or "Guide").ToArray();
            Assert.That(marks.Length, Is.EqualTo(2));
            for (var phase = 0; phase < 2; phase++)
            {
                // 真下から撃ち続けても、通り抜ける
                AimAt(word.Parts[0]);
                _shots.Clear();
                yield return Perform("TT");
                while (_shots.Shots.Count == 0)
                {
                    Assert.That(boss.OpenPart, Is.Null);
                    Assert.That(word.Parts.Any(part => part.IsTargetable || part.Target.Progress > 0), Is.False);
                    Assert.That(marks.Any(mark => mark.enabled), Is.False, "撃つ前に印が出た");
                    yield return null;
                }

                Assert.That(boss.OpenPart, Is.SameAs(word.Parts[0]), "撃ち始めても狙えない");
                Assert.That(marks.All(mark => mark.enabled), Is.True);
                var parts = word.Parts.ToArray();
                Defeat(boss, 2);
                foreach (var part in parts)
                {
                    part.Shatter();
                }

                if (phase == 0)
                {
                    yield return Until(() => !word.IsChanging, 5);
                }
            }
        }

        [UnityTest]
        public IEnumerator 枠の下端の内側の三角は次に打つ文字の真下に付いて動く()
        {
            yield return LoadGame();
            _player.enabled = false;
            var boss = _spawner.SpawnBoss("TITAN");
            yield return UntilOpen(boss);
            var guide = boss.GetComponentsInChildren<LineRenderer>().Single(line => line.name == "Guide");
            var pointer = boss.GetComponentsInChildren<LineRenderer>().Single(line => line.name == "Pointer");
            Assert.That(guide.startColor, Is.EqualTo(pointer.startColor));
            for (var i = 0; i < 5; i++)
            {
                for (var start = Time.time; Time.time - start < 0.3f;)
                {
                    yield return null;
                }

                Assert.That(guide.transform.position.x, Is.EqualTo(boss.OpenPart.transform.position.x).Within(0.001f), $"{i} 文字目");
                var edge = _tuning.Field.yMin;
                var heights = Enumerable.Range(0, guide.positionCount).Select(n => guide.transform.TransformPoint(guide.GetPosition(n)).y).ToArray();
                Assert.That(heights.Min(), Is.InRange(edge + 0.05f, edge + 0.3f), "枠の下端のすぐ内側にない");
                Assert.That(heights.Max(), Is.LessThan(edge + 0.5f));
                Defeat(boss, 1);
            }

            yield return null;
            yield return null;
            Assert.That(guide.enabled, Is.False);
        }

        [UnityTest]
        public IEnumerator 一度に何打も届いても続けて次の文字を打てる()
        {
            yield return LoadGame();

            // 1フレームの間は自機を動かせないため、当たる範囲を広げて、どの文字にも届くようにする
            _trialTuning = Object.Instantiate(_tuning);
            JsonUtility.FromJsonOverwrite("{\"_aimReach\":100}", _trialTuning);
            typeof(PlayerGun).GetField("_tuning", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(_gun, _trialTuning);
            var boss = _spawner.SpawnBoss("TITAN");
            yield return UntilOpen(boss);

            _performer = new MorsePerformer(new MorseScore("TITAN", _gun.DashThreshold / 2), _gun);
            yield return null;
            currentTime += 10;
            yield return null;
            yield return null;

            Assert.That(_performer.Shots.Select(shot => shot.Result), Is.All.Not.Null.And.All.Not.EqualTo(StrikeResult.Rejected));
            Assert.That(boss == null || boss.OpenPart == null, Is.True);
        }

        [UnityTest]
        public IEnumerator 誤入力で戻るのはその文字だけで壊した文字は戻らない()
        {
            yield return LoadGame();
            var boss = _spawner.SpawnBoss("TITAN");
            yield return UntilOpen(boss);
            AimAt(boss.OpenPart);
            yield return Perform("T");

            // I は「・・」。1打目を当ててから誤る
            AimAt(boss.OpenPart);
            yield return Perform("A");
            var parts = _spawner.Enemies.Where(part => !part.Target.IsDefeated).ToArray();
            Assert.That(new string(parts.Select(part => part.Letter).ToArray()), Is.EqualTo("ITAN"));
            Assert.That(parts.Select(part => part.Target.Progress), Is.All.Zero);
            Assert.That(boss.OpenPart, Is.SameAs(parts[0]));
        }

        [UnityTest]
        public IEnumerator 順番の来た文字にだけ当たり真下を回って全部壊せる()
        {
            yield return LoadGame();
            _player.enabled = false;
            var boss = _spawner.SpawnBoss("TITAN");
            yield return UntilOpen(boss);
            var parts = _spawner.Enemies.ToArray();

            // 順番が来ていない右端の文字に撃っても、通り抜ける
            AimAt(parts[4]);
            yield return Perform("N");
            Assert.That(parts.Select(part => part.Target.Progress), Is.All.Zero);

            foreach (var part in parts)
            {
                Assert.That(boss.OpenPart, Is.SameAs(part));
                AimAt(part);
                yield return Perform(part.Letter.ToString());
                Assert.That(part == null || part.Target.IsDefeated, Is.True, $"{part.Letter} を壊せない");
            }
        }

        [UnityTest]
        public IEnumerator 倒すと残った文字が回って次の単語に組み変わる()
        {
            yield return LoadGame();
            _spawner.Begin(StageScript.Parse("0 GOLEM boss\nGARAGE next"));
            _spawner.enabled = true;
            yield return Until(() => _spawner.Enemies.Count == 5, 1);
            var boss = Object.FindAnyObjectByType<Boss>();
            var word = boss.GetComponent<WordEnemy>();
            _player.Life.TakeHit(Time.time - 100);
            _shots.enabled = false;
            yield return UntilOpen(boss);

            // 最後の1打を撃っても、弾が着くまでは組み変わらず、勝ちにもならない
            var parts = _spawner.Enemies.ToArray();
            Defeat(boss, 5);
            yield return null;
            yield return null;
            Assert.That(_spawner.IsWon, Is.False);
            Assert.That(word.IsChanging, Is.False);

            _shots.enabled = true;
            _shots.Fire(new Vector2(-3, 4));
            var kept = parts[0].transform.localPosition;
            foreach (var part in parts)
            {
                part.Shatter();
            }

            Assert.That(word.IsChanging, Is.True);
            Assert.That(boss.Phase, Is.EqualTo(1));
            Assert.That(_player.Life.Remaining, Is.EqualTo(_tuning.MaxLife), "体力が戻っていない");
            Assert.That(Vector3.Distance(word.Parts[0].transform.localPosition, kept), Is.LessThan(0.01f), "G が元の場所から動き出していない");
            yield return null;
            Assert.That(_shots.Shots, Is.Empty, "画面の弾が残っている");
            Assert.That(new string(_spawner.Enemies.Select(part => part.Letter).ToArray()), Is.EqualTo("GARAGE"));

            // 組み変わる間は、狙えず、触れても被弾せず、撃たず、文字が1周以上回る
            var start = Time.time;
            var turned = 0f;
            var last = (Vector2)word.Parts[0].transform.localPosition;
            while (word.IsChanging && Time.time - start < 5)
            {
                Assert.That(boss.OpenPart, Is.Null);
                Assert.That(word.Parts.Any(part => part.IsTargetable), Is.False);
                Assert.That(word.Parts.Any(part => part.Touches(part.transform.position, 1)), Is.False);
                Assert.That(_shots.Shots, Is.Empty);
                Assert.That(_session.IsOver || _spawner.IsWon, Is.False);
                Assert.That(Time.timeScale, Is.EqualTo(1), "途中の段階でスローになった");
                yield return null;
                var now = (Vector2)word.Parts[0].transform.localPosition;
                turned += Mathf.Abs(Vector2.SignedAngle(last, now));
                last = now;
            }

            Assert.That(Time.time - start, Is.EqualTo(_tuning.BossChangeTime).Within(0.1f));
            Assert.That(turned, Is.GreaterThan(360));
            Assert.That(boss.OpenPart, Is.Null, "撃ち始める前に狙える");
            yield return UntilOpen(boss);
            Assert.That(boss.OpenPart, Is.SameAs(word.Parts[0]));
            for (var i = 0; i < 6; i++)
            {
                Assert.That(word.Parts[i].transform.localPosition.x, Is.EqualTo(StageScript.FormationOffset(i, 6)).Within(0.001f));
                Assert.That(word.Parts[i].transform.localScale.x, Is.EqualTo(1).Within(0.001f));
                Assert.That(word.Parts[i].GetComponentInChildren<CodeLabel>(), Is.Not.Null, "符号が隠れたまま");
                Assert.That(word.Parts[i].Target.Progress, Is.Zero);
            }
        }

        [UnityTest]
        public IEnumerator 最後の段階を倒したときだけボーナスと演出が出てクリアになる()
        {
            StageChoice.ChosenMode = GameMode.Learn;
            yield return LoadGame();
            _player.enabled = false;
            _spawner.Begin(StageScript.Parse("0 TI boss\nAT next"));
            _spawner.enabled = true;
            yield return Until(() => _spawner.Enemies.Count == 2, 1);
            var boss = Object.FindAnyObjectByType<Boss>();
            var word = boss.GetComponent<WordEnemy>();
            yield return UntilOpen(boss);
            foreach (var letter in "TI")
            {
                AimAt(boss.OpenPart);
                yield return Perform(letter.ToString());
            }

            yield return Until(() => word.IsChanging, 2);
            yield return Until(() => !word.IsChanging, 5);
            var keeper = Object.FindAnyObjectByType<ScoreKeeper>();
            Assert.That(word.Bonus, Is.Null, "途中の段階でボーナスが入った");
            Assert.That(keeper.Score.Points, Is.EqualTo(300));
            Assert.That(Object.FindAnyObjectByType<Finale>().IsPlaying, Is.False);

            yield return UntilOpen(boss);
            foreach (var letter in "AT")
            {
                AimAt(boss.OpenPart);
                yield return Perform(letter.ToString());
            }

            // 全段階の6打に、ボーナスが掛かる
            Assert.That(word.Bonus, Is.EqualTo(1200));
            yield return Until(() => _spawner.IsWon, 1);
            yield return Until(() => Object.FindAnyObjectByType<Finale>().IsPlaying, 2);
            yield return Until(() => _session.IsOver, 5);
            Assert.That(_session.IsCleared, Is.True);
            Assert.That(keeper.Entry(true).IsPerfect, Is.True);
        }

        [UnityTest]
        public IEnumerator 三段階のボスは途中では終わらず変わるたびに体力が1ずつ戻る()
        {
            yield return LoadGame();
            _shots.enabled = false;
            _spawner.Begin(StageScript.Parse("0 T boss\nE next\nA next"));
            _spawner.enabled = true;
            yield return Until(() => _spawner.Enemies.Count == 1, 1);
            var boss = Object.FindAnyObjectByType<Boss>();
            var word = boss.GetComponent<WordEnemy>();
            _player.Life.TakeHit(Time.time - 200);
            _player.Life.TakeHit(Time.time - 100);
            for (var phase = 0; phase < 3; phase++)
            {
                Assert.That(boss.Phase, Is.EqualTo(phase));
                Assert.That(word.Parts.Single().Letter, Is.EqualTo("TEA"[phase]));
                Assert.That(_player.Life.Remaining, Is.EqualTo(_tuning.MaxLife - 2 + phase));
                Assert.That(_spawner.IsWon, Is.False);
                Assert.That(word.Bonus, Is.Null);
                yield return UntilOpen(boss);
                AimAt(boss.OpenPart);
                yield return Perform("TEA"[phase].ToString());
                if (phase < 2)
                {
                    yield return Until(() => word.IsChanging, 2);
                    yield return Until(() => !word.IsChanging, 5);
                }
            }

            // T、E、A の4打
            Assert.That(word.Bonus, Is.EqualTo(800));
            yield return Until(() => _spawner.IsWon, 1);
        }

        [UnityTest]
        public IEnumerator 決めた高さで止まり文字と一緒に左右へ揺れる()
        {
            yield return LoadGame();
            _shots.enabled = false;
            var boss = _spawner.SpawnBoss("TITAN");
            Time.timeScale = 5;
            var start = Time.time;
            yield return Until(() => boss.transform.position.y <= _tuning.BossStop, 20);
            Assert.That(Time.time - start, Is.EqualTo(_tuning.EntranceTime + ((_tuning.Field.yMax + Enemy.HalfHeight - _tuning.EntranceDistance - _tuning.BossStop) / _tuning.EnemySpeed)).Within(0.3f));

            var min = 0f;
            var max = 0f;
            var last = _spawner.Enemies[4].transform;
            start = Time.time;
            while (Time.time - start < _tuning.BossSwayPeriod)
            {
                yield return null;
                var x = boss.transform.position.x;
                min = Mathf.Min(min, x);
                max = Mathf.Max(max, x);
                Assert.That(boss.transform.position.y, Is.EqualTo(_tuning.BossStop));
                Assert.That(last.position.x - x, Is.EqualTo(2 * StageScript.FormationSpacing).Within(0.001f));
            }

            Assert.That(max, Is.EqualTo(_tuning.BossSwayWidth).Within(0.05f));
            Assert.That(min, Is.EqualTo(-_tuning.BossSwayWidth).Within(0.05f));
        }

        [UnityTest]
        public IEnumerator 狙える文字から撃ち残り2文字で間隔が短くなる()
        {
            yield return LoadGame();
            _player.enabled = false;
            var boss = _spawner.SpawnBoss("TITAN");
            boss.transform.position = new Vector3(0, _tuning.BossStop);
            Time.timeScale = 3;

            Assert.That(boss.IsAngry, Is.False);
            yield return MeasureInterval(boss);
            Assert.That(_interval, Is.EqualTo(_tuning.BossShotInterval).Within(0.2f));

            Defeat(boss, 2);
            Assert.That(boss.IsAngry, Is.False);
            Defeat(boss, 1);
            Assert.That(boss.IsAngry, Is.True);
            yield return MeasureInterval(boss);
            Assert.That(_interval, Is.EqualTo(_tuning.BossAngryShotInterval).Within(0.2f));

            Defeat(boss, 2);
            _shots.Clear();
            var start = Time.time;
            while (Time.time - start < _tuning.BossShotInterval * 1.5f)
            {
                yield return null;
                Assert.That(_shots.Shots, Is.Empty, "全部壊したのに撃った");
            }
        }

        [UnityTest]
        public IEnumerator ボスは時間が来てもほかの敵がいなくなるまで出ない()
        {
            yield return LoadGame();
            _spawner.Begin(StageScript.Parse("0 E straight 0\n0.1 TITAN boss"));
            _spawner.enabled = true;
            var start = Time.time;
            yield return Until(() => Time.time - start > 0.4f, 1);
            Assert.That(_spawner.Enemies.Count, Is.EqualTo(1));
            Assert.That(_spawner.IsFinished, Is.False);

            Object.Destroy(_spawner.Enemies[0].gameObject);
            yield return null;
            yield return null;
            Assert.That(_spawner.Enemies.Count, Is.EqualTo(5));
            Assert.That(_session.IsOver, Is.False, "ボスが出る前にクリアになった");
        }

        [UnityTest]
        public IEnumerator ボスはほかの敵がいなくても時間になるまで出ない()
        {
            yield return LoadGame();
            _spawner.Begin(StageScript.Parse("2 TITAN boss"));
            _spawner.enabled = true;
            var start = Time.time;
            while (Time.time - start < 1.8f)
            {
                Assert.That(_spawner.Enemies, Is.Empty, "時間より早くボスが出た");
                Assert.That(_session.IsOver, Is.False, "ボスが出る前にクリアになった");
                yield return null;
            }

            yield return Until(() => _spawner.Enemies.Count == 5, 1);
            Assert.That(Time.time - start, Is.EqualTo(2).Within(0.2f));
        }

        [UnityTest]
        public IEnumerator 最後の1打を撃っても着弾の前に体力が尽きれば負け着弾した後は負けない([Values] bool isHitBefore)
        {
            StageChoice.ChosenMode = GameMode.Learn;
            yield return LoadGame();
            _spawner.Begin(StageScript.Parse("0 TI boss"));
            _spawner.enabled = true;
            yield return Until(() => _spawner.Enemies.Count == 2, 1);
            for (var i = 0; _player.Life.Remaining > 1; i++)
            {
                _player.Life.TakeHit(Time.time - 1000 + (i * 100));
            }

            // 最後の1打を撃っても、飛んでいる弾は残り、まだ勝ちにならない
            var boss = Object.FindAnyObjectByType<Boss>();
            var parts = _spawner.Enemies.ToArray();
            yield return UntilOpen(boss);
            _shots.Fire(new Vector2(-3, 4));
            Defeat(boss, 2);
            for (var i = 0; i < 5; i++)
            {
                yield return null;
                Assert.That(_shots.Shots.Count, Is.EqualTo(1), "着弾の前に弾が消えた");
                Assert.That(_session.IsOver || _spawner.IsWon, Is.False, "着弾の前に終わった");
            }

            if (isHitBefore)
            {
                _shots.Fire(_player.transform.position);
                yield return Until(() => _session.IsOver, 1);
                Assert.That(_session.IsCleared, Is.False);
            }

            foreach (var part in parts)
            {
                part.Shatter();
            }

            // 着弾と同じフレームに当たる弾では、負けない
            if (!isHitBefore)
            {
                _shots.Fire(_player.transform.position);
                yield return null;
                yield return null;
                Assert.That(_shots.Shots, Is.Empty);
                Assert.That(_player.gameObject.activeSelf, Is.True);
                yield return Until(() => _session.IsOver, 5);
            }

            yield return null;
            yield return null;
            Assert.That(_session.IsCleared, Is.EqualTo(!isHitBefore));
            Assert.That(_player.Life.IsGone, Is.EqualTo(isHitBefore));
        }

        [UnityTest]
        public IEnumerator 体力が尽きた直後に最後の弾が着いても負けになる()
        {
            StageChoice.ChosenMode = GameMode.Learn;
            yield return LoadGame();
            _spawner.Begin(StageScript.Parse("0 T boss"));
            _spawner.enabled = true;
            yield return Until(() => _spawner.Enemies.Count == 1, 1);
            var part = _spawner.Enemies.Single();
            yield return UntilOpen(Object.FindAnyObjectByType<Boss>());
            Defeat(Object.FindAnyObjectByType<Boss>(), 1);
            for (var i = 0; !_player.Life.IsGone; i++)
            {
                _player.Life.TakeHit(Time.time - 1000 + (i * 100));
            }

            // 負けと着弾を、同じフレームで見せる
            part.Shatter();
            Assert.That(_spawner.IsWon, Is.True);
            yield return null;
            yield return null;
            Assert.That(_session.IsOver, Is.True);
            Assert.That(_session.IsCleared, Is.False);
        }

        [UnityTest]
        public IEnumerator 誤りなしで全部撃っても着弾の前に倒れれば理論値にならない()
        {
            SeparateRecords.Clear();
            StageChoice.ChosenMode = GameMode.Learn;
            yield return LoadGame();
            _spawner.Begin(StageScript.Parse("0 T boss"));
            _spawner.enabled = true;
            yield return Until(() => _spawner.Enemies.Count == 1, 1);
            var boss = Object.FindAnyObjectByType<Boss>();
            yield return UntilOpen(boss);
            AimAt(boss.OpenPart);
            yield return Perform("T");
            Assert.That(_spawner.IsWon, Is.False, "倒れる前に着弾した");
            for (var i = 0; !_player.Life.IsGone; i++)
            {
                _player.Life.TakeHit(Time.time - 1000 + (i * 100));
            }

            yield return Until(() => _session.IsOver, 1);
            var keeper = Object.FindAnyObjectByType<ScoreKeeper>();
            Assert.That(_spawner.IsPerfect(keeper.Score, keeper.Keying), Is.True, "撃ち残しか誤りがある");
            var entry = RecordStore.Records.Scores(GameMode.Learn, StageChoice.Index).Single();
            Assert.That(entry.Points, Is.GreaterThan(0));
            Assert.That(entry.IsCleared || entry.IsPerfect, Is.False);
            SeparateRecords.Clear();
        }

        [UnityTest]
        public IEnumerator 最後の1打を撃っても着弾までは弾や敵に触れると体力が減る([Values] bool isShot, [Values] bool isLanded)
        {
            yield return LoadGame();
            _spawner.Begin(StageScript.Parse("0 T boss"));
            _spawner.enabled = true;
            yield return Until(() => _spawner.Enemies.Count == 1, 1);
            var boss = Object.FindAnyObjectByType<Boss>();
            var part = _spawner.Enemies.Single();
            yield return UntilOpen(boss);

            Defeat(boss, 1);
            if (isShot)
            {
                _shots.Fire(_player.transform.position);
            }
            else
            {
                boss.transform.position = _player.transform.position;
            }

            if (isLanded)
            {
                part.Shatter();
            }

            for (var i = 0; i < 5; i++)
            {
                yield return null;
            }

            Assert.That(_player.Life.Remaining, Is.EqualTo(_tuning.MaxLife - (isLanded ? 0 : 1)));
        }

        [UnityTest]
        public IEnumerator ボスを倒すとスローで白とグレーが入れ替わり散りきってから結果が出る()
        {
            StageChoice.ChosenMode = GameMode.Learn;
            yield return LoadGame();
            _spawner.Begin(StageScript.Parse("0 TI boss"));
            _spawner.enabled = true;
            yield return Until(() => _spawner.Enemies.Count == 2, 1);
            var camera = Camera.main;
            var ship = _gun.GetComponent<LineRenderer>();
            var gray = camera.backgroundColor;
            var boss = Object.FindAnyObjectByType<Boss>();
            var parts = _spawner.Enemies.ToArray();

            yield return UntilOpen(boss);

            // 最後の1文字より前では、始まらない
            Defeat(boss, 1);
            parts[0].Shatter();
            yield return null;
            yield return null;
            Assert.That(Time.timeScale, Is.EqualTo(1));
            Assert.That(camera.backgroundColor, Is.EqualTo(gray));

            // 最後の1打を撃っても、弾が当たるまでは始まらない
            Defeat(boss, 1);
            for (var i = 0; i < 5; i++)
            {
                yield return null;
                Assert.That(Time.timeScale, Is.EqualTo(1), "着弾の前にスローになった");
                Assert.That(camera.backgroundColor, Is.EqualTo(gray), "着弾の前に反転した");
            }

            parts[1].Shatter();
            yield return null;
            yield return null;
            yield return null;
            var start = Time.time;
            Assert.That(Time.timeScale, Is.EqualTo(_tuning.FinaleSpeed));
            Assert.That(camera.backgroundColor.r, Is.EqualTo(1).Within(0.02f), "背景が白くない");
            Assert.That(ship.startColor.r, Is.EqualTo(gray.r).Within(0.02f), "白い線がグレーになっていない");
            var status = Object.FindObjectsByType<TMP_Text>().Single(text => text.name == "Status");
            Assert.That(status.color.r, Is.EqualTo(gray.r).Within(0.02f), "白い文字が背景に溶けている");
            Assert.That(_session.IsOver, Is.False, "散る前に結果が出た");

            // 散りながら、少しずつ元に戻る
            var last = camera.backgroundColor.r;
            var halfway = false;
            while (!_session.IsOver && Time.time - start < 5)
            {
                Assert.That(camera.backgroundColor.r, Is.LessThanOrEqualTo(last + 0.001f), "途中で反転に戻った");
                last = camera.backgroundColor.r;
                halfway |= last > gray.r + 0.2f && last < 0.8f;
                yield return null;
            }

            Assert.That(halfway, Is.True, "徐々に戻っていない");
            Assert.That(_session.IsCleared, Is.True);
            Assert.That(Time.time - start, Is.EqualTo(_tuning.ShatterTime).Within(0.1f));
            Assert.That(Time.timeScale, Is.EqualTo(1));
            Assert.That(camera.backgroundColor, Is.EqualTo(gray));
            Assert.That(ship.startColor, Is.EqualTo(Color.white));
            Assert.That(status.color, Is.EqualTo(Color.white));
            yield return null;
            Assert.That(Object.FindObjectsByType<DefeatEffect>(), Is.Empty, "破片が残っているうちに結果が出た");
        }

        [UnityTest]
        public IEnumerator ボスの演出の途中でシーンを離れてもスローのままにならない()
        {
            yield return LoadGame();
            _spawner.Begin(StageScript.Parse("0 T boss"));
            _spawner.enabled = true;
            yield return Until(() => _spawner.Enemies.Count == 1, 1);
            var part = _spawner.Enemies[0];
            var boss = Object.FindAnyObjectByType<Boss>();
            yield return UntilOpen(boss);
            Defeat(boss, 1);
            part.Shatter();
            yield return null;
            yield return null;
            yield return null;
            Assert.That(Time.timeScale, Is.LessThan(1));

            yield return LoadGame();
            Assert.That(Time.timeScale, Is.EqualTo(1));
        }

        /// <summary>弾が2発出るのを待ち、その間隔を _interval に入れる。1発目は狙える文字から出たことも確かめる。</summary>
        private IEnumerator MeasureInterval(Boss boss)
        {
            _shots.Clear();
            yield return null;
            yield return Until(() => _shots.Shots.Count > 0, 5);
            var first = Time.time;
            var from = (Vector2)_shots.Shots[0].transform.position;
            Assert.That(Vector2.Distance(from, boss.OpenPart.transform.position), Is.LessThan(0.5f));

            _shots.Clear();
            yield return null;
            yield return Until(() => _shots.Shots.Count > 0, 5);
            _interval = Time.time - first;
        }

        /// <summary>ボスが撃ち始めて、狙えるようになるまで待つ。出た弾は消す。</summary>
        private IEnumerator UntilOpen(Boss boss)
        {
            var wasEnabled = _shots.enabled;
            _shots.enabled = true;
            yield return Until(() => boss.OpenPart != null, 15);
            _shots.Clear();
            _shots.enabled = wasEnabled;
        }

        /// <summary>自機を真下に合わせる。ボスが揺れるため、打ち終わるまで合わせ続ける。</summary>
        private void AimAt(Enemy enemy)
        {
            _aimed = enemy;
            _gun.transform.position = new Vector3(enemy.transform.position.x, _gun.transform.position.y);
        }

        private static void Defeat(Boss boss, int count)
        {
            for (var i = 0; i < count; i++)
            {
                var target = boss.OpenPart.Target;
                foreach (var symbol in target.Code)
                {
                    target.Strike(symbol);
                }
            }
        }

        private static IEnumerator Until(System.Func<bool> condition, float seconds)
        {
            var start = Time.time;
            while (!condition())
            {
                Assert.That(Time.time - start, Is.LessThan(seconds), "時間内に起きなかった");
                yield return null;
            }
        }

        private IEnumerator Perform(string text)
        {
            _performer = new MorsePerformer(new MorseScore(text, _gun.DashThreshold / 2), _gun);
            for (var i = 0; i < 1000 && !_performer.IsFinished; i++)
            {
                currentTime += 0.01;
                if (_aimed != null)
                {
                    AimAt(_aimed);
                }

                yield return null;
            }

            Assert.That(_performer.IsFinished, Is.True);
            yield return null;
            _performer.Dispose();
            _performer = null;
        }

        private IEnumerator LoadGame()
        {
            yield return SceneManager.LoadSceneAsync("Game");
            yield return null;
            _gun = Object.FindAnyObjectByType<PlayerGun>();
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
