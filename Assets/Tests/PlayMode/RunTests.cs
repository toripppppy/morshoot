using System.Collections;
using System.Linq;
using Morshoot.Core;
using Morshoot.Game;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Morshoot.Tests
{
    /// <summary>クリアから次のステージへ続けて進むことと、通しの得点、理論値の見せ方を、実際のシーンで確かめる。</summary>
    public class RunTests : SteadyInputTestFixture
    {
        private const string Yellow = "<color=#FFD900>";

        private EnemySpawner _spawner;
        private GameSession _session;

        public override void Setup()
        {
            base.Setup();
            SeparateRecords.Clear();
            RunLog.Begin();
        }

        public override void TearDown()
        {
            Time.timeScale = 1;
            StageChoice.Index = 0;
            StageChoice.ChosenMode = null;
            RunLog.Begin();
            SeparateRecords.Clear();
            base.TearDown();
        }

        [UnityTest]
        public IEnumerator NORMALとOPERATORは結果を出さずボーナスの文字が消えてから次へ進む([Values(GameMode.Normal, GameMode.Operator, GameMode.Overload)] GameMode mode)
        {
            yield return Play(mode, 2);
            var at = new Vector3(3, -2);
            Object.FindAnyObjectByType<PlayerBody>().transform.position = at;
            _spawner.Begin(StageScript.Parse("0 TI boss"));
            var backdrop = Object.FindAnyObjectByType<Hud>().transform.Find("Backdrop").GetComponent<Image>();
            var bonusSeen = false;
            var bonusLeft = false;
            for (var start = Time.time; _session != null && Time.time - start < 10;)
            {
                DefeatAll();
                yield return null;
                if (_session != null)
                {
                    Assert.That(_session.IsOver || backdrop.enabled, Is.False, "結果画面が出た");
                    Assert.That(Status(), Does.StartWith("STAGE 3\n"), "進む前に表示が変わった");
                    bonusLeft = GameObject.Find("Word Bonus") != null;
                    bonusSeen |= bonusLeft;
                }
            }

            yield return null;
            Assert.That(StageChoice.Index, Is.EqualTo(3));
            Assert.That(Status(), Does.StartWith("STAGE 4\n"));
            Assert.That(bonusSeen, Is.True);
            Assert.That(bonusLeft, Is.False, "ボーナスの文字が途中で切れた");
            Assert.That(Object.FindAnyObjectByType<PlayerBody>().transform.position, Is.EqualTo(at));
            Assert.That(Object.FindAnyObjectByType<Hud>().transform.Find("Backdrop").GetComponent<Image>().enabled, Is.False, "出していない結果の幕が見えた");
            Assert.That(Time.timeScale, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator 演出が終わってからひと呼吸おいて次へ進む()
        {
            yield return Play(GameMode.Normal, 2);
            _spawner.Begin(StageScript.Parse(""));
            var start = Time.time;
            while (StageChoice.Index == 2 && Time.time - start < 5)
            {
                yield return null;
            }

            var tuning = Resources.FindObjectsOfTypeAll<GameTuning>().Single();
            Assert.That(tuning.NextStageDelay, Is.GreaterThan(0));
            Assert.That(Time.time - start, Is.EqualTo(tuning.NextStageDelay).Within(0.1f));
        }

        [UnityTest]
        public IEnumerator 右の表の得点はクリアで出てゲームオーバーでは出ない([Values] bool cleared)
        {
            yield return Play(GameMode.Learn, 2);
            _spawner.Begin(StageScript.Parse("0 A straight 0.5\n0.1 A straight 0.5"));
            yield return null;
            DefeatAll();
            yield return Frames(2);
            Assert.That(Rows()[2], Is.EqualTo("-"), "途中の得点が出ている");

            var life = Object.FindAnyObjectByType<PlayerBody>().Life;
            for (var start = Time.time; !_session.IsOver && Time.time - start < 5;)
            {
                if (cleared)
                {
                    DefeatAll();
                }
                else
                {
                    life.TakeHit(Time.time + ((10 - life.Remaining) * 100));
                }

                yield return null;
            }

            yield return Frames(2);
            Assert.That(_session.IsOver, Is.True);
            Assert.That(_session.IsCleared, Is.EqualTo(cleared));
            Assert.That(Rows()[2], Is.EqualTo(cleared ? $"{Yellow}400</color>" : "-"));
        }

        [UnityTest]
        public IEnumerator 左上の得点は符号表の上にあり同じ大きさで読める()
        {
            // 26文字がすべて並ぶ、符号表が一番高いステージ
            yield return Play(GameMode.Learn, 9);
            var board = (RectTransform)Object.FindAnyObjectByType<RunBoard>().transform;
            var canvas = board.GetComponentInParent<Canvas>();
            canvas.GetComponent<CanvasScaler>().enabled = false;
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.transform.localScale = Vector3.one;
            ((RectTransform)canvas.transform).sizeDelta = new Vector2(1920, 1080);
            Camera.main.aspect = 16f / 9;
            yield return Frames(3);

            var status = Object.FindObjectsByType<TMP_Text>().Single(text => text.name == "Status").rectTransform;
            var (shown, right, below) = (new Vector3[4], new Vector3[4], new Vector3[4]);
            board.GetWorldCorners(shown);
            status.GetWorldCorners(right);
            ((RectTransform)Object.FindAnyObjectByType<CodeTable>().transform).GetWorldCorners(below);
            var center = canvas.transform.position;
            Assert.That(shown[2].x - center.x, Is.EqualTo(center.x - right[0].x).Within(0.5f), "右の得点の表示と左右対称の位置にない");
            Assert.That(shown[0].y, Is.GreaterThan(center.y), "画面の上半分にない");
            Assert.That(shown[0].y, Is.GreaterThan(below[1].y), "符号表に重なっている");
            Assert.That(board.localScale.x, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator ボスのボーナスの文字が消えてから待ち始める()
        {
            yield return Play(GameMode.Normal, 2);
            _spawner.Begin(StageScript.Parse("0 TI boss"));
            var seen = -1f;
            for (var start = Time.time; StageChoice.Index == 2 && Time.time - start < 10;)
            {
                DefeatAll();
                yield return null;
                if (StageChoice.Index == 2 && GameObject.Find("Word Bonus") != null)
                {
                    seen = Time.time;
                }
            }

            var tuning = Resources.FindObjectsOfTypeAll<GameTuning>().Single();
            Assert.That(seen, Is.GreaterThan(0), "ボーナスの文字が出ていない");
            Assert.That(Time.time - seen, Is.EqualTo(tuning.NextStageDelay).Within(0.1f));
        }

        [UnityTest]
        public IEnumerator 最後のステージのクリアはどのモードでも結果を出す([Values] GameMode mode)
        {
            yield return Play(mode, 9);
            _spawner.Begin(StageScript.Parse(""));
            yield return Frames(4);
            Assert.That(_session.IsOver && _session.IsCleared, Is.True);
            Assert.That(Object.FindObjectsByType<MenuButton>().Select(button => button.Label), Is.EquivalentTo(new[] { "RETRY", "STAGE SELECT" }));
        }

        [UnityTest]
        public IEnumerator OPERATORの最後を初めてクリアしたときだけOVERLOADの解禁を知らせる()
        {
            foreach (var isFirst in new[] { true, false })
            {
                yield return Play(GameMode.Operator, 9);
                _spawner.Begin(StageScript.Parse(""));
                yield return Frames(4);
                var result = Object.FindObjectsByType<TMPro.TMP_Text>().Single(text => text.text.Contains("STAGE CLEAR")).text;
                Assert.That(result.Contains("OVERLOAD UNLOCKED"), Is.EqualTo(isFirst));
            }
        }

        [UnityTest]
        public IEnumerator 単語と壁とボスを含むステージを誤りなしで倒すと計算した理論値になる()
        {
            const string Table = "0 E straight 0.5\n0.2 [AN] straight 0.5\n0.4 ****X*** wall\n0.6 TI boss";
            yield return Play(GameMode.Learn, 0);
            _spawner.Begin(StageScript.Parse(Table));
            for (var start = Time.time; !_session.IsOver && Time.time - start < 10;)
            {
                DefeatAll();
                yield return null;
            }

            var tuning = Resources.FindObjectsOfTypeAll<GameTuning>().Single();
            var entry = RecordStore.Records.Scores(GameMode.Learn, 0).Single();
            Assert.That(entry.Points, Is.EqualTo(StageScript.Parse(Table).BestScore(tuning.ScoreRules)));
            Assert.That(entry.IsPerfect, Is.True);
            yield return null;
            Assert.That(Rows()[0], Is.EqualTo($"{Yellow}{entry.Points}</color>"));
        }

        [UnityTest]
        public IEnumerator 右の表には通しの得点を並べ遊んでいるステージは空けておく()
        {
            RunLog.Record(1, new ScoreEntry(1200, true, true));
            RunLog.Record(2, new ScoreEntry(700, false));
            yield return Play(GameMode.Normal, 2);
            Assert.That(Rows(), Is.EqualTo(new[] { "-", $"{Yellow}1200</color>", "-", "-", "-", "-", "-", "-", "-", "-" }), "再挑戦の前の得点が残っている");

            var enemy = _spawner.Spawn('A', new Vector2(0, 2));
            Defeat(enemy);
            yield return Frames(2);
            Assert.That(Rows()[2], Is.EqualTo("-"));

            StageChoice.Index = StageChoice.Tutorial;
            yield return SceneManager.LoadSceneAsync("Game");
            yield return null;
            Assert.That(Object.FindAnyObjectByType<RunBoard>() == null, Is.True, "チュートリアルに出ている");
        }

        [UnityTest]
        public IEnumerator ステージ選択から始めると通しの得点は最初からになる()
        {
            RunLog.Record(4, new ScoreEntry(1200, true));
            RecordStore.Add(GameMode.Learn, 0, new ScoreEntry(300, true, true));
            RecordStore.Add(GameMode.Learn, 0, new ScoreEntry(200, true));
            StageChoice.ChosenMode = GameMode.Learn;
            Menu.OpenSelection();
            yield return Frames(3);
            var points = Object.FindAnyObjectByType<StageInfo>().GetComponentsInChildren<TMP_Text>().Single(text => text.name == "Points").text;
            Assert.That(points, Does.StartWith($"{Yellow}300</color>\n200\n-"), "選択画面で理論値だけが黄色になっていない");

            UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject.GetComponent<Button>().onClick.Invoke();
            yield return Frames(3);
            Assert.That(Rows(), Is.EqualTo(Enumerable.Repeat("-", 10)));
        }

        [UnityTest]
        public IEnumerator 左上の得点は枠と符号表に重ならず縦長では隠れる([Values(21f / 9, 16f / 9, 4f / 3, 5f / 4, 9f / 16)] float aspect, [Values(0, 5, 9)] int current)
        {
            for (var stage = 0; stage < 10; stage++)
            {
                RunLog.Record(stage, new ScoreEntry(9999999, true, true));
            }

            yield return Play(GameMode.Learn, current);
            var board = (RectTransform)Object.FindAnyObjectByType<RunBoard>().transform;
            var canvas = board.GetComponentInParent<Canvas>();
            canvas.GetComponent<CanvasScaler>().enabled = false;
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.transform.localScale = Vector3.one;
            var screen = (RectTransform)canvas.transform;
            screen.sizeDelta = new Vector2(1080 * aspect, 1080);
            Camera.main.aspect = aspect;
            yield return Frames(3);
            if (aspect < 1)
            {
                Assert.That(board.localScale.x, Is.Zero);
                yield break;
            }

            // 5:4 では、文字の多いステージの符号表が画面の左を上まで使う
            Assert.That(board.localScale.x, aspect > 1.3f || current == 0 ? Is.GreaterThanOrEqualTo(0.4f) : Is.Zero.Or.GreaterThanOrEqualTo(0.4f));
            if (board.localScale.x == 0)
            {
                yield break;
            }

            var tuning = Resources.FindObjectsOfTypeAll<GameTuning>().Single();
            var field = FieldCamera.SizeOnCanvas(tuning.Field.size, Camera.main, screen).x / 2;
            var corners = new Vector3[4];
            board.GetWorldCorners(corners);
            var (min, max) = (screen.InverseTransformPoint(corners[0]), screen.InverseTransformPoint(corners[2]));
            Assert.That(max.x, Is.LessThan(-field), "枠に重なっている");
            Assert.That(min.x >= screen.rect.xMin && max.y <= screen.rect.yMax, Is.True, "画面からはみ出している");
            foreach (var text in board.GetComponentsInChildren<TMP_Text>())
            {
                Assert.That(text.preferredWidth, Is.LessThanOrEqualTo(text.rectTransform.rect.width));
                Assert.That(text.preferredHeight, Is.LessThanOrEqualTo(text.rectTransform.rect.height));
            }

            ((RectTransform)Object.FindAnyObjectByType<CodeTable>().transform).GetWorldCorners(corners);
            Assert.That(min.y, Is.GreaterThan(screen.InverseTransformPoint(corners[1]).y), "符号表に重なっている");
        }

        private static string Status()
        {
            return Object.FindObjectsByType<TMP_Text>().Single(text => text.name == "Status").text;
        }

        private static string[] Rows()
        {
            return Object.FindAnyObjectByType<RunBoard>().GetComponentsInChildren<TMP_Text>().Single(text => text.name == "Points").text.Split('\n');
        }

        private static IEnumerator Frames(int count)
        {
            for (var i = 0; i < count; i++)
            {
                yield return null;
            }
        }

        /// <summary>自機の銃が撃ったものとして、得点などに伝える。</summary>
        private static void Fire(Enemy enemy, MorseSymbol symbol)
        {
            var gun = Object.FindAnyObjectByType<PlayerGun>();
            var shot = new Shot(symbol, enemy.Target, enemy.Target.Strike(symbol));
            var fired = typeof(PlayerGun).GetField("Fired", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            ((System.Action<Shot>)fired.GetValue(gun))(shot);
        }

        private static void Defeat(Enemy enemy)
        {
            foreach (var symbol in enemy.Target.Code.ToArray())
            {
                Fire(enemy, symbol);
            }
        }

        /// <summary>画面にいる敵を、出現した順にすべて倒す。</summary>
        private void DefeatAll()
        {
            foreach (var enemy in _spawner.Enemies.Where(enemy => !enemy.Target.IsDefeated).ToArray())
            {
                Defeat(enemy);
                enemy.Shatter();
            }
        }

        private IEnumerator Play(GameMode mode, int stage)
        {
            StageChoice.ChosenMode = mode;
            StageChoice.Index = stage;
            yield return SceneManager.LoadSceneAsync("Game");
            yield return null;
            _spawner = Object.FindAnyObjectByType<EnemySpawner>();
            _session = Object.FindAnyObjectByType<GameSession>();
            foreach (var enemy in _spawner.Enemies)
            {
                Object.Destroy(enemy.gameObject);
            }

            yield return null;
        }
    }
}
