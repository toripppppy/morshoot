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
    /// <summary>ボスの攻撃の形、並び、打つ順と、ボスが出す壁と文字を、実際のシーンで確かめる。</summary>
    public class BossAttackTests : SteadyInputTestFixture
    {
        private EnemySpawner _spawner;
        private EnemyShots _shots;
        private PlayerBody _player;
        private GameTuning _tuning;
        private Boss _boss;
        private WordEnemy _word;

        public override void TearDown()
        {
            StageChoice.ChosenMode = null;
            base.TearDown();
        }

        [UnityTest]
        public IEnumerator 扇は自機へ向けて左右対称に広がる()
        {
            yield return Fight("T boss\nfan 5 3");
            yield return Until(() => _shots.Shots.Count > 0);
            Assert.That(_shots.Shots.Count, Is.EqualTo(3));
            var angles = _shots.Shots.Select(shot => Vector2.SignedAngle(_player.transform.position - _boss.OpenPart.transform.position, Heading(shot))).ToArray();
            Assert.That(angles[1], Is.Zero.Within(1));
            Assert.That(angles[2], Is.GreaterThan(5));
            Assert.That(angles[0], Is.EqualTo(-angles[2]).Within(1));
        }

        [UnityTest]
        public IEnumerator 円は全方向へ等しい間隔で飛び次は間を埋める()
        {
            yield return Fight("TTT boss\nring 1 8");
            yield return Until(() => _shots.Shots.Count == 8);
            var first = _shots.Shots.Select(shot => Mathf.Repeat(Vector2.SignedAngle(Vector2.down, Heading(shot)) + 1, 360) - 1).OrderBy(angle => angle).ToArray();
            for (var i = 0; i < 8; i++)
            {
                Assert.That(first[i], Is.EqualTo(i * 45).Within(0.1f));
            }

            _shots.Clear();
            yield return null;
            yield return Until(() => _shots.Shots.Count == 8);
            Assert.That(_shots.Shots.Min(shot => Vector2.Angle(Vector2.down, Heading(shot))), Is.EqualTo(22.5f).Within(0.1f));
        }

        [UnityTest]
        public IEnumerator 雨は横いっぱいに降り自機の通れる隙間が1つずつ動く()
        {
            yield return Fight("TTT boss\nrain 1 2.2");
            var field = _tuning.Field;
            var gaps = new float[3];
            for (var i = 0; i < gaps.Length; i++)
            {
                yield return Until(() => _shots.Shots.Count > 0);
                Assert.That(_shots.Shots.Select(Heading), Is.All.EqualTo(Vector2.down));

                // 文字と符号に重ならない高さから降る
                Assert.That(_shots.Shots.Max(shot => shot.transform.position.y), Is.LessThan(_boss.transform.position.y - Enemy.HalfHeight));
                var walls = _shots.Shots.Select(shot => shot.transform.position.x).Append(field.xMin).Append(field.xMax).OrderBy(x => x).ToArray();
                var open = Enumerable.Range(1, walls.Length - 1).Where(k => walls[k] - walls[k - 1] > BossAttacks.RainSpacing + 0.1f).ToArray();
                Assert.That(open.Length, Is.EqualTo(1), "広い隙間が1つではない");
                gaps[i] = (walls[open[0]] + walls[open[0] - 1]) / 2;
                Assert.That(walls[open[0]] - walls[open[0] - 1], Is.GreaterThan(1.4f), "狭すぎる");
                _shots.Clear();
                yield return null;
            }

            Assert.That(gaps.Distinct().Count(), Is.EqualTo(3));
            Assert.That(gaps.Max() - gaps.Min(), Is.GreaterThan(1));
        }

        [UnityTest]
        public IEnumerator 雨の弾と弾の間は正確に合わせれば通れて少しずれると当たる([Values(0, 0.1f, 0.15f, 0.2f)] float slip)
        {
            yield return Fight("TTT boss\nrain 9 2.2");
            yield return Until(() => _shots.Shots.Count > 0);
            var xs = _shots.Shots.Select(shot => shot.transform.position.x).OrderBy(x => x).ToArray();
            Assert.That(xs[1] - xs[0], Is.EqualTo(BossAttacks.RainSpacing).Within(0.01f));
            _player.enabled = true;
            _player.transform.position = new Vector3(((xs[0] + xs[1]) / 2) + slip, _player.transform.position.y);
            var bottom = _player.transform.position.y - 1;
            yield return Until(() => _shots.Shots.Count == 0 || _shots.Shots.Min(shot => shot.transform.position.y) < bottom);
            Assert.That(_player.Life.Remaining, Is.EqualTo(slip < 0.17f ? _tuning.MaxLife : _tuning.MaxLife - 1));
        }

        [UnityTest]
        public IEnumerator 蛇は続けて出て左右にうねりながら進む()
        {
            yield return Fight("T boss\nsnake 9 5");
            yield return Until(() => _shots.Shots.Count == 1);
            var shot = _shots.Shots[0];
            var from = (Vector2)shot.transform.position;
            var toward = ((Vector2)_player.transform.position - from).normalized;
            var (left, right) = (0f, 0f);
            for (var start = Time.time; Time.time - start < 1.3f;)
            {
                yield return null;
                var side = Vector2.Dot((Vector2)shot.transform.position - from, Vector2.Perpendicular(toward));
                (left, right) = (Mathf.Max(left, side), Mathf.Min(right, side));
            }

            Assert.That(left, Is.InRange(0.4f, 0.8f));
            Assert.That(right, Is.InRange(-0.8f, -0.4f));
            Assert.That(Vector2.Dot((Vector2)shot.transform.position - from, toward), Is.EqualTo(1.3f * _tuning.ShotSpeed).Within(0.3f));
            Assert.That(_shots.Shots.Count, Is.EqualTo(5));
        }

        [UnityTest]
        public IEnumerator 雷は自機の列に線を出してから落ちる()
        {
            yield return Fight("TTT boss\nbolt 9 3");
            _player.transform.position = new Vector3(1, _player.transform.position.y);
            yield return Until(() => Warnings().Length > 0);
            Assert.That(Warnings().Select(line => line.transform.position.x).OrderBy(x => x).ToArray(), Is.EqualTo(new[] { -1.2f, 1, 3.2f }).Within(0.01f));
            var start = Time.time;
            yield return Until(() => _shots.Shots.Count > 0);
            Assert.That(Time.time - start, Is.EqualTo(_tuning.BossWarningTime).Within(0.05f), "知らせてから落ちるまでの時間");
            yield return null;
            Assert.That(Warnings(), Is.Empty, "落ちた後も線が残っている");
            Assert.That(_shots.Shots[0].PositionAfter(1).y, Is.LessThan(_shots.Shots[0].transform.position.y - (3 * _tuning.ShotSpeed)), "速くない");
        }

        [UnityTest]
        public IEnumerator 渦と炎の息は向きを変えながら撃ち続ける()
        {
            yield return Fight("T boss\nspiral 0.2 2");
            yield return Until(() => _shots.Shots.Count >= 6);
            var angles = _shots.Shots.Where((_, i) => i % 2 == 0).Select(shot => Vector2.SignedAngle(Vector2.down, Heading(shot))).ToArray();
            Assert.That(angles[1] - angles[0], Is.GreaterThan(5));
            Assert.That(angles[2] - angles[1], Is.EqualTo(angles[1] - angles[0]).Within(0.1f));
            Assert.That(Vector2.Angle(Heading(_shots.Shots[0]), Heading(_shots.Shots[1])), Is.EqualTo(180).Within(0.1f));

            yield return Fight("T boss\nbreath 9 9");
            yield return Until(() => _shots.Shots.Count == 9);
            angles = _shots.Shots.Select(shot => Vector2.SignedAngle(Vector2.down, Heading(shot))).ToArray();
            Assert.That(angles, Is.Ordered);
            Assert.That(angles[0], Is.EqualTo(-angles[^1]).Within(0.1f));
            Assert.That(angles[^1], Is.GreaterThan(45));
        }

        [UnityTest]
        public IEnumerator 残っている頭だけがそろって撃つ()
        {
            yield return Fight("TETE boss\nheads 1");
            yield return Until(() => _shots.Shots.Count > 0);
            Assert.That(_shots.Shots.Count, Is.EqualTo(4));
            Assert.That(_shots.Shots.Select(shot => Vector2.Angle(Heading(shot), Heading(_shots.Shots[0]))), Is.All.LessThan(0.1f));

            Strike(_boss.OpenPart);
            _shots.Clear();
            yield return null;
            yield return Until(() => _shots.Shots.Count > 0);
            Assert.That(_shots.Shots.Count, Is.EqualTo(3));
        }

        [UnityTest]
        public IEnumerator 壁は窓から開いて下り弾をさえぎり倒した数に入らない()
        {
            yield return Fight("T boss\nwall 9 ****X***");
            yield return Until(() => _spawner.Enemies.Any(enemy => enemy.Wall != null));
            var wall = _spawner.Enemies.Single(enemy => enemy.Wall != null);
            Assert.That(wall.transform.position.y, Is.LessThan(_boss.transform.position.y - 1), "ボスの文字に重なっている");
            Assert.That(wall.Touches(wall.transform.position, 0.2f), Is.False, "開ききる前に当たる");
            for (var start = Time.time; Time.time - start < _tuning.WallOpenTime + 0.1f;)
            {
                yield return null;
            }

            Assert.That(wall.transform.localScale, Is.EqualTo(Vector3.one));
            Assert.That(wall.Touches(wall.transform.position, 0.2f), Is.True);
            var y = wall.transform.position.y;
            yield return null;
            Assert.That(wall.transform.position.y, Is.LessThan(y));

            // 最後の1打を撃っても、着弾までは壁が残る。着弾すれば、壁が残っていても勝ちが決まり、壁は消える
            Assert.That(_spawner.IsWon, Is.False);
            var part = _boss.OpenPart;
            Strike(part);
            yield return null;
            yield return null;
            Assert.That(_spawner.IsWon, Is.False);
            Assert.That(wall != null && wall.Touches(wall.transform.position, 0.2f), Is.True, "着弾の前に壁が消えた");
            part.Shatter();
            Assert.That(_spawner.IsWon, Is.True);
            yield return null;
            yield return null;
            Assert.That(wall == null, Is.True);
            Assert.That(_spawner.IsFinished, Is.True);
        }

        [UnityTest]
        public IEnumerator 棘は自機の真上から順に落ちて倒しても得点もコンボも入らず何も表示しない()
        {
            yield return Fight("T boss\nspike 1 EI");
            _player.transform.position = new Vector3(2, _player.transform.position.y);
            yield return Until(() => _spawner.Enemies.Count(enemy => enemy.IsSummoned) == 2);
            var spikes = _spawner.Enemies.Where(enemy => enemy.IsSummoned).ToArray();
            Assert.That(spikes.Select(spike => spike.Letter), Is.EqualTo("EI"));
            Assert.That(spikes[1].transform.position.x, Is.EqualTo(2).Within(0.01f));
            Assert.That(spikes[1].Touches(spikes[1].transform.position, 0.2f), Is.False, "現れてすぐに当たる");
            Assert.That(spikes[0].Touches(spikes[0].transform.position, 0.2f), Is.True);
            var speed = spikes[1].transform.position.y;
            yield return null;
            speed = (speed - spikes[1].transform.position.y) / Time.deltaTime;
            Assert.That(speed, Is.GreaterThan(_tuning.EnemySpeed * 1.5f), "ふつうの敵より速くない");

            // 実際に撃って、得点の数え方まで通して確かめる
            var keeper = Object.FindAnyObjectByType<ScoreKeeper>();
            _player.GetComponent<PlayerGun>().transform.position = new Vector3(spikes[0].transform.position.x, _tuning.Field.yMin + 0.5f);
            foreach (var other in spikes.Skip(1))
            {
                Object.Destroy(other.gameObject);
            }

            var key = _player.GetComponent<KeyInput>();
            key.IsAutomated = true;
            yield return null;
            key.Press(currentTime);
            currentTime += 0.05;
            key.Release(currentTime);
            yield return null;
            Assert.That(spikes[0] == null || spikes[0].Target.IsDefeated, Is.True);
            Assert.That((keeper.Score.Points, keeper.Score.Combo, keeper.Score.Defeats), Is.EqualTo((0L, 0, 0)));

            // 弾が着いて散っても、得点と倍率を出さない
            yield return Until(() => spikes[0] == null);
            yield return null;
            Assert.That(Object.FindObjectsByType<TMP_Text>().Any(text => text.name is "Score Drop" or "Multiplier Drop"), Is.False);
        }

        [UnityTest]
        public IEnumerator 間隔の短い攻撃も止まってからひと呼吸おいて始まる()
        {
            yield return Fight("TTT boss\nspiral 0.1 2");
            var start = Time.time;
            yield return Until(() => _shots.Shots.Count > 0);
            Assert.That(Time.time - start, Is.EqualTo(_tuning.BossRestTime).Within(0.1f));
        }

        [UnityTest]
        public IEnumerator 体力が尽きると攻撃が止まり予告と壁と棘が消える()
        {
            yield return Fight("TTT boss\nbolt 1 3\nwall 1.5 ****X***\nspike 1 E");
            _player.enabled = true;
            yield return Until(() => _spawner.Enemies.Any(enemy => enemy.Wall != null) && Warnings().Length > 0);
            for (var i = 0; !_player.Life.IsGone; i++)
            {
                _player.Life.TakeHit(Time.time - 1000 + (i * 100));
            }

            yield return null;
            yield return null;
            yield return null;
            Assert.That(Object.FindAnyObjectByType<GameSession>().IsOver, Is.True);
            for (var start = Time.time; Time.time - start < 3;)
            {
                Assert.That(Warnings(), Is.Empty);
                Assert.That(_spawner.Enemies.Any(enemy => enemy.IsSummoned), Is.False);
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator 輪に並んだ文字は回り領域からはみ出さない()
        {
            yield return Fight("CYCLONE boss circle\nfan 60 1");
            var first = _word.Parts[0].transform;
            var angle = 0f;
            var last = (Vector2)first.localPosition;
            Time.timeScale = 4;
            for (var start = Time.time; Time.time - start < _tuning.BossCirclePeriod;)
            {
                yield return null;
                var now = (Vector2)first.localPosition;
                angle += Vector2.SignedAngle(last, now);
                last = now;
                foreach (var part in _word.Parts)
                {
                    Assert.That(part.transform.localPosition.magnitude, Is.EqualTo(_tuning.BossCircleRadius).Within(0.001f));
                    Assert.That(Mathf.Abs(part.transform.position.x) + 0.4f, Is.LessThan(_tuning.Field.xMax));
                    Assert.That(part.transform.position.y + Enemy.HalfHeight, Is.LessThan(_tuning.Field.yMax));
                }
            }

            Time.timeScale = 1;
            Assert.That(angle, Is.EqualTo(-360).Within(10));
        }

        [UnityTest]
        public IEnumerator 逆順の段階は右の文字から打ち印が次の文字を指す()
        {
            yield return Fight("TEI boss reverse\nfan 60 1");
            var pointer = _boss.GetComponentsInChildren<LineRenderer>().Single(line => line.name == "Pointer");
            yield return Until(() => _boss.OpenPart != null);
            foreach (var part in _word.Parts.Reverse().ToArray())
            {
                yield return null;
                Assert.That(_boss.OpenPart, Is.SameAs(part));
                Assert.That(_word.Parts.Count(other => other.IsTargetable), Is.EqualTo(1));
                Assert.That(pointer.transform.position.x, Is.EqualTo(part.transform.position.x).Within(0.001f));
                Assert.That(pointer.transform.position.y, Is.GreaterThan(part.transform.position.y + Enemy.HalfHeight));
                Strike(part);
            }

            yield return null;
            Assert.That(pointer.enabled, Is.False);
        }

        [UnityTest]
        public IEnumerator 段階が変わると予告と壁と文字が消えて攻撃が入れ替わる()
        {
            yield return Fight("TT boss\nbolt 1 3\nwall 2 ****X***\nspike 2 E\nTTTT next\nring 1 8");
            yield return Until(() => _spawner.Enemies.Count(enemy => enemy.IsSummoned) == 2 && Warnings().Length > 0);
            foreach (var part in _word.Parts.ToArray())
            {
                Strike(part);
                part.Shatter();
            }

            yield return null;
            yield return null;
            Assert.That(_word.IsChanging, Is.True);
            Assert.That(Warnings(), Is.Empty);
            Assert.That(_shots.Shots, Is.Empty);
            Assert.That(_spawner.Enemies.Any(enemy => enemy.IsSummoned), Is.False);

            yield return Until(() => !_word.IsChanging);
            var start = Time.time;
            yield return Until(() => _shots.Shots.Count > 0);
            Assert.That(Time.time - start, Is.EqualTo(_tuning.BossRestTime).Within(0.1f), "ひと呼吸おかずに攻撃した");
            Assert.That(_shots.Shots.Count, Is.EqualTo(8));
            Assert.That(_spawner.Enemies.Count, Is.EqualTo(4));
        }

        private static LineRenderer[] Warnings()
        {
            return Object.FindObjectsByType<LineRenderer>().Where(line => line.name == "Bolt Warning").ToArray();
        }

        /// <summary>弾が進む向き。うねりは含めない</summary>
        private static Vector2 Heading(EnemyShot shot)
        {
            return (shot.PositionAfter(1.2f) - shot.PositionAfter(0)).normalized;
        }

        private static void Strike(Enemy part)
        {
            foreach (var symbol in part.Target.Code)
            {
                part.Target.Strike(symbol);
            }
        }

        private static IEnumerator Until(System.Func<bool> condition)
        {
            for (var start = Time.time; !condition();)
            {
                Assert.That(Time.time - start, Is.LessThan(6), "時間内に起きなかった");
                yield return null;
            }
        }

        /// <summary>このボスだけの場面を開き、止まる高さに置く。自機は被弾しない。</summary>
        private IEnumerator Fight(string boss)
        {
            StageChoice.ChosenMode = GameMode.Learn;
            yield return SceneManager.LoadSceneAsync("Game");
            yield return null;
            _spawner = Object.FindAnyObjectByType<EnemySpawner>();
            _shots = Object.FindAnyObjectByType<EnemyShots>();
            _player = Object.FindAnyObjectByType<PlayerBody>();
            _player.enabled = false;
            _tuning = Resources.FindObjectsOfTypeAll<GameTuning>().Single();
            _spawner.Begin(StageScript.Parse("0 " + boss));
            yield return Until(() => Object.FindAnyObjectByType<Boss>() != null);
            _boss = Object.FindAnyObjectByType<Boss>();
            _word = _boss.GetComponent<WordEnemy>();
            _boss.transform.position = new Vector3(0, _tuning.BossStop);
            yield return null;
        }
    }
}
