using System.Collections;
using System.Linq;
using Morshoot.Core;
using Morshoot.EditorTools;
using Morshoot.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Morshoot.Tests
{
    /// <summary>慣れた文字の符号が消え、誤ると戻り、再挑戦に引き継がれることを、実際のシーンで確かめる。</summary>
    public class LetterStudyPlayTests : InputTestFixture
    {
        private Keyboard _keyboard;
        private PlayerGun _gun;
        private PlayerBody _player;
        private EnemySpawner _spawner;
        private ScoreKeeper _score;
        private GameTuning _tuning;
        private MorsePerformer _performer;

        public override void TearDown()
        {
            _performer?.Dispose();
            _performer = null;
            _keyboard = null;
            base.TearDown();
        }

        [UnityTest]
        public IEnumerator 慣れた文字は打ち終えた符号だけを見せ誤るとその場で戻る()
        {
            yield return LoadGame();
            yield return Master('A');
            var points = _score.Score.Points;
            Assert.That(points, Is.EqualTo(3 * 200), "符号が見えているうちに割り増しが付いた");

            var a = Spawn('A', 1);
            var n = Spawn('N', 3);
            yield return Frames(3);
            Assert.That(Shown(a), Is.EqualTo(new[] { false, false }));
            Assert.That(Shown(n), Is.EqualTo(new[] { true, true }), "ほかの文字まで消えた");

            yield return Perform("E");
            Assert.That(a.Target.Progress, Is.EqualTo(1));
            Assert.That(Shown(a), Is.EqualTo(new[] { true, false }));

            yield return Perform("T");
            Assert.That(a == null || a.Target.IsDefeated, Is.True);
            Assert.That(_score.Score.Points - points, Is.EqualTo(300));

            // N を片付けてから、次の A を誤る
            yield return Perform("N");
            var next = Spawn('A', 1);
            yield return Frames(3);
            Assert.That(Shown(next), Is.EqualTo(new[] { false, false }));
            yield return Perform("T");
            Assert.That(Shown(next), Is.EqualTo(new[] { true, true }));
        }

        [UnityTest]
        public IEnumerator 慣れは再挑戦に引き継ぎ得点は引き継がない()
        {
            yield return LoadGame();
            yield return Master('E');
            for (var i = 0; !_player.Life.IsGone; i++)
            {
                _player.Life.TakeHit(Time.time + (i * 100));
            }

            yield return Frames(2);
            Press(_keyboard.enterKey);
            yield return Frames(3);
            Release(_keyboard.enterKey);
            yield return Find();
            Assert.That(_player.Life.Remaining, Is.EqualTo(_tuning.MaxLife), "再挑戦が始まっていない");
            Assert.That(_score.Score.Points, Is.Zero);
            Assert.That(_score.IsMastered('E'), Is.True);
            Assert.That(_score.IsMastered('T'), Is.False);
            var enemy = Spawn('E', 1);
            yield return Frames(3);
            Assert.That(Shown(enemy), Is.EqualTo(new[] { false }));

            yield return LoadGame();
            Assert.That(_score.IsMastered('E'), Is.False, "再挑戦ではないのに引き継いだ");
        }

        [UnityTest]
        public IEnumerator ボスの文字も慣れていれば符号を消す()
        {
            yield return LoadGame();
            yield return Master('T');
            _spawner.SpawnBoss("TITAN");
            yield return Frames(3);

            Assert.That(_spawner.Enemies.Where(part => !part.Target.IsDefeated).Select(part => Shown(part).Any(shown => shown)), Is.EqualTo(new[] { false, true, false, true, true }));
        }

        [UnityTest]
        public IEnumerator 符号表は慣れても終わっても全文字を見せプレイ領域に重ならない()
        {
            yield return LoadGame();
            yield return Master('E');
            var table = Object.FindObjectsByType<Text>().Single(text => text.name == "Code Table");
            foreach (var letter in MorseCode.Letters)
            {
                Assert.That(table.text, Does.Contain($"{letter} {MorseCode.Notation(letter)}"));
            }

            Assert.That(table.preferredHeight, Is.LessThanOrEqualTo(table.rectTransform.rect.height));
            Assert.That(table.preferredWidth, Is.LessThanOrEqualTo(table.rectTransform.rect.width));

            var corners = new Vector3[4];
            table.rectTransform.GetWorldCorners(corners);
            var min = (Vector2)Camera.main.WorldToScreenPoint(_tuning.Field.min);
            var max = (Vector2)Camera.main.WorldToScreenPoint(_tuning.Field.max);
            Assert.That(Rect.MinMaxRect(min.x, min.y, max.x, max.y).Overlaps(Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y)), Is.False);

            _spawner.Begin(StageScript.Parse(""));
            yield return Frames(3);
            Assert.That(table.isActiveAndEnabled && table.text.Length > 0, Is.True);
        }

        [UnityTest]
        public IEnumerator 全文字を誤っても結果は符号表に重ならない()
        {
            yield return LoadGame();
            foreach (var letter in MorseCode.Letters)
            {
                MorseCode.TryGet(letter, out var code);
                _score.Keying.Record(new Shot(MorseSymbol.Dot, new CodedTarget(code), StrikeResult.Rejected));
            }

            _spawner.Begin(StageScript.Parse(""));
            yield return Frames(3);
            var texts = Object.FindObjectsByType<Text>();
            var message = texts.Single(text => text.text.Contains("STAGE CLEAR"));
            var result = new Vector3[4];
            var table = new Vector3[4];
            message.rectTransform.GetWorldCorners(result);
            texts.Single(text => text.name == "Code Table").rectTransform.GetWorldCorners(table);

            // 画面の縦横比によらず重ならないよう、高さだけで分ける
            Assert.That(result[0].y, Is.GreaterThanOrEqualTo(table[1].y));
            Assert.That(message.preferredHeight, Is.LessThanOrEqualTo(message.rectTransform.rect.height));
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

        private Enemy Spawn(char letter, float y)
        {
            return _spawner.Spawn(letter, new Vector2(-2, y), EnemyMotion.Straight);
        }

        private IEnumerator Master(char letter)
        {
            for (var i = 0; i < _tuning.DefeatsToMaster; i++)
            {
                Assert.That(_score.IsMastered(letter), Is.False);
                Spawn(letter, 1);
                yield return Frames(2);
                yield return Perform(letter.ToString());
            }

            Assert.That(_score.IsMastered(letter), Is.True);
        }

        private IEnumerator Perform(string text)
        {
            _performer = new MorsePerformer(new MorseScore(text, _gun.DashThreshold / 2), _gun);
            for (var i = 0; i < 1000 && !_performer.IsFinished; i++)
            {
                currentTime += 0.01;
                yield return null;
            }

            Assert.That(_performer.IsFinished, Is.True);
            yield return Frames(2);
            _performer.Dispose();
            _performer = null;
        }

        private IEnumerator LoadGame()
        {
            _keyboard ??= InputSystem.AddDevice<Keyboard>();
            yield return SceneManager.LoadSceneAsync(0);
            yield return Find();
        }

        private IEnumerator Find()
        {
            yield return null;
            _gun = Object.FindAnyObjectByType<PlayerGun>();
            _player = Object.FindAnyObjectByType<PlayerBody>();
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
