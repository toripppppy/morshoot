using System.Collections;
using System.Linq;
using Morshoot.Core;
using Morshoot.EditorTools;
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
    /// <summary>慣れた文字の符号が消え、誤ると戻り、再挑戦に引き継がれることを、実際のシーンで確かめる。</summary>
    public class LetterStudyPlayTests : SteadyInputTestFixture
    {
        private readonly float[] _aspects = { 21f / 9, 16f / 9, 4f / 3, 1, 9f / 16 };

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
            StageChoice.ChosenMode = null;
            base.TearDown();
        }

        [UnityTest]
        public IEnumerator 慣れた文字は打ち終えた符号だけを見せ誤るとその場で戻る()
        {
            yield return LoadGame();
            yield return Master('A');
            var points = _score.Score.Points;
            Assert.That(points, Is.EqualTo(3 * 200));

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
            Assert.That(_score.Score.Points - points, Is.EqualTo(200), "お手本なしで倒して割り増しが付いた");

            // N を片付けてから、次の A を誤る
            yield return Perform("N");
            var next = Spawn('A', 1);
            yield return Frames(3);
            Assert.That(Shown(next), Is.EqualTo(new[] { false, false }));
            yield return Perform("T");
            yield return new WaitForSeconds(_tuning.KeyedCodeLinger);
            yield return Frames(2);
            Assert.That(Shown(next), Is.EqualTo(new[] { true, true }));

            // 誤った敵を倒した次の A では、また消える
            points = _score.Score.Points;
            yield return Perform("A");
            Assert.That(_score.Score.Points - points, Is.EqualTo(200));
            var last = Spawn('A', 1);
            yield return Frames(3);
            Assert.That(Shown(last), Is.EqualTo(new[] { false, false }), "誤った敵の次の敵にも、お手本が出た");
        }

        [UnityTest]
        public IEnumerator お手本のない敵は受け取った弾を並べ誤ると赤く見せてから戻す()
        {
            yield return LoadGame();
            yield return Master('A');
            var enemy = Spawn('A', 3);
            enemy.enabled = false;
            yield return Frames(3);
            Assert.That(Visible(enemy), Is.Empty);

            enemy.Target.Strike(MorseSymbol.Dot);
            yield return Frames(2);
            var dot = Visible(enemy).Single();
            Assert.That(dot.startColor.b, Is.LessThan(0.1f), "受け取った弾が黄色ではない");
            var yellow = dot.startColor;

            // A(・−)に「・・」。お手本の「−」ではなく、受け取った「・」が赤く出る
            enemy.Target.Strike(MorseSymbol.Dot);
            yield return Frames(2);
            var shown = Visible(enemy);
            Assert.That(shown.Length, Is.EqualTo(2));
            Assert.That(shown[0].startColor, Is.EqualTo(yellow));
            Assert.That(shown[1].startColor.r - shown[1].startColor.g, Is.GreaterThan(0.5f), "誤った弾が赤くない");
            Assert.That(shown[1].bounds.size.x, Is.EqualTo(shown[0].bounds.size.x).Within(0.01f), "受け取った短点の形ではない");
            Assert.That(shown[1].transform.position.x, Is.GreaterThan(shown[0].transform.position.x));

            yield return new WaitForSeconds(_tuning.KeyedCodeLinger);
            yield return Frames(2);
            shown = Visible(enemy);
            Assert.That(shown.Length, Is.EqualTo(2), "お手本が戻っていない");
            Assert.That(shown[1].bounds.size.x, Is.GreaterThan(shown[0].bounds.size.x * 2), "お手本ではなく、受け取った弾が残っている");
            Assert.That(shown.Select(line => line.startColor), Has.None.EqualTo(yellow));
        }

        [UnityTest]
        public IEnumerator お手本のある敵は誤った場所を赤く見せ次を正しく打つとすぐ戻る()
        {
            yield return LoadGame();
            var enemy = Spawn('A', 3);
            enemy.enabled = false;
            yield return Frames(3);
            var waiting = Visible(enemy)[0].startColor;

            enemy.Target.Strike(MorseSymbol.Dot);
            enemy.Target.Strike(MorseSymbol.Dot);
            yield return Frames(2);
            var shown = Visible(enemy);
            Assert.That(shown.Length, Is.EqualTo(2), "お手本が崩れた");
            Assert.That(shown[0].startColor, Is.Not.EqualTo(waiting));
            Assert.That(shown[1].startColor.r - shown[1].startColor.g, Is.GreaterThan(0.5f), "誤った場所が赤くない");

            enemy.Target.Strike(MorseSymbol.Dot);
            yield return Frames(2);
            Assert.That(shown[0].startColor, Is.Not.EqualTo(waiting));
            Assert.That(shown[1].startColor, Is.EqualTo(waiting), "次を正しく打っても赤いまま");

            enemy.Target.Strike(MorseSymbol.Dot);
            yield return new WaitForSeconds(_tuning.KeyedCodeLinger);
            yield return Frames(2);
            Assert.That(shown.Select(line => line.startColor), Is.All.EqualTo(waiting));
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
            StageChoice.ChosenMode = GameMode.Learn;
            yield return LoadGame();
            yield return Master('E');
            var table = Object.FindAnyObjectByType<CodeTable>();
            AssertTable(table, "AEIMNOST", "そのままの画面");

            _spawner.Begin(StageScript.Parse(""));
            yield return Frames(3);
            Assert.That(table.isActiveAndEnabled && table.GetComponentsInChildren<TMP_Text>().Length == 16, Is.True);
        }

        [UnityTest]
        public IEnumerator 全文字を誤っても結果は符号表に重ならない()
        {
            StageChoice.ChosenMode = GameMode.Learn;
            yield return LoadGame();
            foreach (var letter in MorseCode.Letters)
            {
                MorseCode.TryGet(letter, out var code);
                _score.Keying.Record(new Shot(MorseSymbol.Dot, new CodedTarget(code), StrikeResult.Rejected));
            }

            _spawner.Begin(StageScript.Parse(""));
            yield return Frames(3);
            var message = Object.FindObjectsByType<TMP_Text>().Single(text => text.text.Contains("STAGE CLEAR"));
            var table = Object.FindAnyObjectByType<CodeTable>();
            Assert.That(message.preferredHeight, Is.LessThanOrEqualTo(message.rectTransform.rect.height));
            Assert.That(message.alignment, Is.EqualTo(TextAlignmentOptions.Center));
            foreach (var aspect in _aspects)
            {
                yield return SetAspect(aspect);

                // 枠ではなく、文字が実際に占める範囲で比べる
                var result = InCanvas(message.rectTransform);
                var size = new Vector2(message.preferredWidth, message.preferredHeight);
                var area = InCanvas((RectTransform)table.transform);
                Assert.That(area.width, Is.GreaterThan(0), "符号表が並んでいない");
                Assert.That(new Rect(result.center - (size / 2), size).Overlaps(area), Is.False, $"画面比 {aspect}");
            }
        }

        [UnityTest]
        public IEnumerator 符号表はどの画面比でも戦場の外に収まり縦長では下に置く([Values("AEIMNOST", "ABCDEFGHIJKLMNOPQRSTUVWXYZ")] string letters)
        {
            StageChoice.ChosenMode = GameMode.Learn;
            // 符号表は最初のフレームで文字を決めるため、その前に出現表を差し替える
            void UseLetters(Scene scene, LoadSceneMode mode)
            {
                Object.FindAnyObjectByType<EnemySpawner>().Begin(StageScript.Parse($"1000 {letters} straight 0.5"));
            }

            SceneManager.sceneLoaded += UseLetters;
            try
            {
                yield return LoadGame();
            }
            finally
            {
                SceneManager.sceneLoaded -= UseLetters;
            }

            var table = Object.FindAnyObjectByType<CodeTable>();
            foreach (var aspect in _aspects)
            {
                yield return SetAspect(aspect);
                AssertTable(table, letters, $"画面比 {aspect}");

                var area = InCanvas((RectTransform)table.transform);
                var field = FieldInCanvas();
                Assert.That(aspect < 0.75f ? area.yMax <= field.yMin : area.xMax <= field.xMin, Is.True, $"画面比 {aspect} の置き場所");
            }
        }

        /// <summary>決めた文字が決めた順に並び、列が揃い、画面の中で戦場の外に収まっていることを確かめる。</summary>
        private static void AssertTable(CodeTable table, string letters, string when)
        {
            var area = InCanvas((RectTransform)table.transform);
            var canvas = (RectTransform)table.GetComponentInParent<Canvas>().transform;
            Assert.That(area.xMin >= canvas.rect.xMin && area.xMax <= canvas.rect.xMax && area.yMin >= canvas.rect.yMin && area.yMax <= canvas.rect.yMax, Is.True, $"{when}: 画面からはみ出している");
            Assert.That(area.Overlaps(FieldInCanvas()), Is.False, $"{when}: 戦場に重なっている");

            var cells = table.GetComponentsInChildren<TMP_Text>().Select(text => (text.text, Text: text, Area: InCanvas(text.rectTransform))).ToArray();
            foreach (var cell in cells)
            {
                Assert.That(cell.Area.yMin, Is.GreaterThanOrEqualTo(area.yMin - 0.5f), $"{when}: {cell.text} が下にはみ出している");
                Assert.That(cell.Area.yMax, Is.LessThanOrEqualTo(area.yMax + 0.5f), $"{when}: {cell.text} が上にはみ出している");
                var right = cell.Area.xMin + (cell.Text.preferredWidth * cell.Text.transform.localScale.x);
                Assert.That(right, Is.LessThanOrEqualTo(area.xMax + 0.5f), $"{when}: {cell.text} が右にはみ出している");
            }

            // 上から下へ読み、次の列へ移る
            var names = cells.Where(cell => char.IsLetter(cell.text[0])).OrderBy(cell => Mathf.Round(cell.Area.xMin)).ThenByDescending(cell => cell.Area.yMax).ToArray();
            Assert.That(string.Concat(names.Select(cell => cell.text)), Is.EqualTo(letters), when);
            Assert.That(cells.Length, Is.EqualTo(letters.Length * 2), when);
            var gaps = names.Select(name =>
            {
                var code = cells.Single(cell => cell.text == MorseCode.Notation(name.text[0]));
                Assert.That(code.Area.yMax, Is.EqualTo(name.Area.yMax).Within(0.1f), $"{when}: {name.text} と符号の行が違う");
                return code.Area.xMin - name.Area.xMin;
            }).ToArray();
            Assert.That(gaps.Min(), Is.GreaterThan(0), when);
            Assert.That(gaps.Max() - gaps.Min(), Is.LessThan(0.1f), $"{when}: 符号の列が揃っていない");

            // 文字の列の数だけ、左端の位置がある
            var rows = names.Count(name => Mathf.Abs(name.Area.xMin - names[0].Area.xMin) < 0.1f);
            Assert.That(names.Select(name => Mathf.Round(name.Area.xMin)).Distinct().Count(), Is.EqualTo(Mathf.CeilToInt((float)letters.Length / rows)), $"{when}: 文字の列が揃っていない");
        }

        /// <summary>画面を、高さが同じで縦横比だけが違うものとして並べ直す。</summary>
        private static IEnumerator SetAspect(float aspect)
        {
            var canvas = Object.FindAnyObjectByType<CodeTable>().GetComponentInParent<Canvas>();
            canvas.GetComponent<CanvasScaler>().enabled = false;
            canvas.renderMode = RenderMode.WorldSpace;
            var rect = (RectTransform)canvas.transform;
            rect.localScale = Vector3.one;
            rect.sizeDelta = new Vector2(1080 * aspect, 1080);
            Camera.main.aspect = aspect;
            yield return Frames(3);
        }

        private static Rect InCanvas(RectTransform rect)
        {
            var canvas = rect.GetComponentInParent<Canvas>().transform;
            var corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            Vector2 min = canvas.InverseTransformPoint(corners[0]);
            Vector2 max = canvas.InverseTransformPoint(corners[2]);
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        private static Rect FieldInCanvas()
        {
            var canvas = ((RectTransform)Object.FindAnyObjectByType<CodeTable>().GetComponentInParent<Canvas>().transform).rect;
            var field = Resources.FindObjectsOfTypeAll<GameTuning>().Single().Field;
            var min = canvas.min + (canvas.size * (Vector2)Camera.main.WorldToViewportPoint(field.min));
            var max = canvas.min + (canvas.size * (Vector2)Camera.main.WorldToViewportPoint(field.max));
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        /// <summary>敵の下に見えている符号を、左から順に返す。</summary>
        private static LineRenderer[] Visible(Enemy enemy)
        {
            return enemy.GetComponentInChildren<CodeLabel>().GetComponentsInChildren<LineRenderer>()
                .Where(line => line.enabled).OrderBy(line => line.transform.position.x).ToArray();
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
            yield return SceneManager.LoadSceneAsync("Game");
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

            // どの敵も左右の位置 -2 に出すため、真下で待つ
            _gun.transform.position = new Vector3(-2, _gun.transform.position.y);
            yield return null;
        }
    }
}
