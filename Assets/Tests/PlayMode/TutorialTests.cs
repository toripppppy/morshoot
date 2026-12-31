using System.Collections;
using System.Linq;
using Morshoot.Core;
using Morshoot.EditorTools;
using Morshoot.Game;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Morshoot.Tests
{
    /// <summary>チュートリアルが、できるまで次へ進まないことと、終わった後の移動を確かめる。</summary>
    public class TutorialTests : SteadyInputTestFixture
    {
        private Keyboard _keyboard;
        private PlayerGun _gun;
        private PlayerBody _player;
        private EnemySpawner _spawner;
        private Tutorial _tutorial;
        private GameSession _session;
        private MorsePerformer _performer;

        public override void TearDown()
        {
            Time.timeScale = 1;
            _performer?.Dispose();
            _performer = null;
            _keyboard = null;
            SeparateKeys.Clear();
            StageChoice.Index = 0;
            StageChoice.ChosenMode = null;
            base.TearDown();
        }

        [UnityTest]
        public IEnumerator 五つの段階をできた順に進み最後に終わる()
        {
            yield return Open();
            Assert.That(ShownText(), Does.Contain("MOVE UNDER").And.Contain("TUTORIAL\n\n1 / 5").And.Not.Contain("LIFE"));
            yield return Frames(60);
            Assert.That(_tutorial.Step, Is.EqualTo(1), "動いていないのに進んだ");

            yield return MoveUnder();
            Assert.That(_tutorial.Step, Is.EqualTo(2));
            Assert.That(ShownText(), Does.Contain("TAP FOR A DOT"));
            Assert.That(Diagram(), Is.EqualTo("."));

            yield return Defeat('E');
            Assert.That(_tutorial.Step, Is.EqualTo(3));
            Assert.That(ShownText(), Does.Contain("HOLD FOR A DASH"));
            Assert.That(Diagram(), Is.EqualTo("-"));

            yield return Defeat('T');
            Assert.That(_tutorial.Step, Is.EqualTo(4));
            Assert.That(ShownText(), Does.Contain("STARTS THE LETTER OVER"));
            Assert.That(Diagram(), Is.EqualTo(".-"));

            yield return Defeat('A');
            Assert.That(_tutorial.Step, Is.EqualTo(5));
            Assert.That(Diagram(), Is.Empty);
            yield return Defeat('N');
            Assert.That(_tutorial.Step, Is.EqualTo(5));
            Assert.That(_session.IsOver, Is.False);
            yield return Defeat('S');
            yield return Until(() => _session.IsOver);
            yield return Frames(3);
            Assert.That(ShownText(), Does.Contain("TUTORIAL CLEAR").And.Not.Contain("SCORE"));
            Assert.That(Labels(), Is.EqualTo(new[] { "START", "TITLE" }));
            Assert.That(Selected(), Is.EqualTo("START"));
        }

        [UnityTest]
        public IEnumerator 二キーでは選んだキーの名前で案内しそのキーで最後まで進める()
        {
            KeyBindings.Mode = KeyingMode.TwoKeys;
            KeyBindings.Choose(KeyRole.Dot, "j");
            yield return Open();
            yield return MoveUnder();
            Assert.That(ShownText(), Does.Contain("PRESS FOR A DOT\nJ OR"));
            yield return Strike('E');
            Assert.That(_tutorial.Step, Is.EqualTo(3));
            Assert.That(ShownText(), Does.Contain("PRESS FOR A DASH\nM OR"));
            yield return Strike('T');
            Assert.That(_tutorial.Step, Is.EqualTo(4));
            Assert.That(ShownText(), Does.Contain("A DOT, THEN A DASH").And.Not.Contain("HOLD"));
            yield return Strike('A');
            yield return Strike('N');
            yield return Strike('S');
            yield return Until(() => _session.IsOver);
            Assert.That(_session.IsCleared, Is.True);
        }

        [UnityTest]
        public IEnumerator 一キーでも変えたキーの名前で案内する()
        {
            KeyBindings.Choose(KeyRole.Single, "leftCtrl");
            yield return Open();
            yield return MoveUnder();
            Assert.That(ShownText(), Does.Contain("TAP FOR A DOT\nLEFT CTRL OR"));
        }

        [UnityTest]
        public IEnumerator 誤って打つと進まず正しく打ち直すと進む()
        {
            yield return Open();
            yield return MoveUnder();
            yield return MoveUnder();
            yield return Perform("T");
            Assert.That(_tutorial.Step, Is.EqualTo(2));
            Assert.That(Current().Target.WasMistaken, Is.True);
            yield return Defeat('E');
            Assert.That(_tutorial.Step, Is.EqualTo(3));
        }

        [UnityTest]
        public IEnumerator 敵は設定した倍率の速さで下りる()
        {
            yield return Open();
            yield return Until(() => _spawner.Enemies.Count > 0);
            var tuning = Resources.FindObjectsOfTypeAll<GameTuning>().Single();
            var enemy = Current();
            var from = enemy.transform.position.y;
            var start = Time.time;
            yield return Frames(60);
            Assert.That(from - enemy.transform.position.y, Is.EqualTo(tuning.EnemySpeed * tuning.TutorialSpeed * (Time.time - start)).Within(0.02f));
        }

        [UnityTest]
        public IEnumerator 真下に入る前に端から倒すと段階2もできたことになる()
        {
            yield return Open();
            yield return Until(() => _spawner.Enemies.Count > 0);
            _player.transform.position = new Vector3(Current().transform.position.x + 0.5f, -4);
            yield return Frames(3);
            Assert.That(_tutorial.Step, Is.EqualTo(1));
            yield return Perform("E");
            Assert.That(_tutorial.Step, Is.EqualTo(3));
            yield return Until(() => _spawner.Enemies.Any(enemy => enemy.Letter == 'T'));
        }

        [UnityTest]
        public IEnumerator 倒した敵がその場で消えても次へ進む()
        {
            yield return Open();
            yield return MoveUnder();
            var enemy = Current();
            enemy.Target.Strike(MorseSymbol.Dot);
            Object.DestroyImmediate(enemy.gameObject);
            yield return Frames(3);
            Assert.That(_tutorial.Step, Is.EqualTo(3));
            Assert.That(Current().Letter, Is.EqualTo('T'));
        }

        [UnityTest]
        public IEnumerator 倒さずに下へ抜けると同じ敵がまた出る()
        {
            yield return Open();
            yield return MoveUnder();
            var first = Current();
            _player.transform.position += Vector3.right * 4;
            Time.timeScale = 5;
            yield return Until(() => first == null);
            yield return Until(() => _spawner.Enemies.Count > 0);
            Assert.That(Current().Letter, Is.EqualTo('E'));
            Assert.That(Current().transform.position.y, Is.GreaterThan(1));
            Assert.That(_tutorial.Step, Is.EqualTo(2));
        }

        [UnityTest]
        public IEnumerator 敵に触れても体力は減らない()
        {
            yield return Open();
            yield return Until(() => _spawner.Enemies.Count > 0);
            _player.GetComponent<PlayerMover>().enabled = false;
            var life = _player.Life.Remaining;
            _player.transform.position = Current().transform.position;
            yield return Frames(10);
            Assert.That(_player.Life.Remaining, Is.EqualTo(life));
            Assert.That(_session.IsOver, Is.False);
        }

        [UnityTest]
        public IEnumerator 終わった後は難易度選択かタイトルへ進める([Values] bool title)
        {
            yield return Open();
            _session.CompleteTutorial();
            yield return Frames(4);
            if (title)
            {
                yield return Tap(_keyboard.rightArrowKey);
                Assert.That(Selected(), Is.EqualTo("TITLE"));
            }

            yield return Tap(_keyboard.enterKey);
            Assert.That(StageChoice.Index, Is.Zero);
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("Menu"));
            Assert.That(Selected(), Is.EqualTo(title ? "START" : "LEARN"));
            if (title)
            {
                yield return Tap(_keyboard.enterKey);
            }

            yield return Tap(_keyboard.enterKey);
            yield return Tap(_keyboard.enterKey);
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("Game"));
            Assert.That(ShownText(), Does.Contain("STAGE 1\nLEARN\n\nSCORE"));
            Assert.That(ShownText(), Does.Not.Contain("MOVE UNDER"), "ステージに案内が残っている");
        }

        [UnityTest]
        public IEnumerator 途中でEscを押すとタイトルへ戻りステージ選択も開ける()
        {
            yield return Open();
            yield return Tap(_keyboard.escapeKey);
            Assert.That(Selected(), Is.EqualTo("START"));
            yield return Tap(_keyboard.enterKey);
            Assert.That(Selected(), Is.EqualTo("LEARN"));
            yield return Tap(_keyboard.enterKey);
            Assert.That(Selected(), Is.EqualTo("STAGE 1"));
        }

        [UnityTest]
        public IEnumerator 練習で倒した数は慣れに数えずそれまでの慣れは残る()
        {
            StageChoice.Index = 0;
            yield return SceneManager.LoadSceneAsync("Game");
            yield return Frames(2);
            var tuning = Resources.FindObjectsOfTypeAll<GameTuning>().Single();
            Study('M', tuning.DefeatsToMaster);
            Object.FindAnyObjectByType<GameSession>().LeaveToSelection();
            yield return Frames(3);

            yield return Open();
            Assert.That(Object.FindAnyObjectByType<ScoreKeeper>().IsMastered('M'), Is.False, "練習では、いつも符号を見せる");
            Study('E', tuning.DefeatsToMaster);
            _session.CompleteTutorial();
            _session.LeaveToModes();
            yield return Frames(3);
            StageChoice.ChosenMode = GameMode.Normal;
            yield return SceneManager.LoadSceneAsync("Game");
            yield return Frames(2);
            Assert.That(Object.FindAnyObjectByType<ScoreKeeper>().IsMastered('M'), Is.True);
            Assert.That(Object.FindAnyObjectByType<ScoreKeeper>().IsMastered('E'), Is.False);
        }

        [UnityTest]
        public IEnumerator どの画面比でも案内は戦場の幅に収まり図と敵に重ならない([Values(21f / 9, 16f / 9, 1, 9f / 16)] float aspect)
        {
            yield return Open();
            yield return Until(() => _spawner.Enemies.Count > 0);
            var canvas = Object.FindAnyObjectByType<Hud>().GetComponentInParent<Canvas>();
            canvas.GetComponent<CanvasScaler>().enabled = false;
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.transform.localScale = Vector3.one;
            ((RectTransform)canvas.transform).sizeDelta = new Vector2(1080 * aspect, 1080);
            Camera.main.aspect = aspect;
            yield return MoveUnder();
            yield return Frames(3);

            var guide = Object.FindObjectsByType<TMP_Text>().Single(text => text.name == "Guide");
            var corners = new Vector3[4];
            guide.rectTransform.GetWorldCorners(corners);
            var bottom = ToField(canvas, corners[0]);
            var top = ToField(canvas, corners[2]);
            var field = Resources.FindObjectsOfTypeAll<GameTuning>().Single().Field;
            Assert.That(bottom.x >= field.xMin - 0.01f && top.x <= field.xMax + 0.01f && top.y <= field.yMax, Is.True);

            // 一番長い案内でも、枠に収まる
            guide.text = "TAP, THEN HOLD\nA MISTAKE STARTS THE LETTER OVER";
            Assert.That(guide.preferredWidth, Is.LessThanOrEqualTo(guide.rectTransform.rect.width));
            Assert.That(guide.preferredHeight, Is.LessThanOrEqualTo(guide.rectTransform.rect.height));

            var symbols = GameObject.Find("Tutorial Diagram").GetComponentsInChildren<LineRenderer>();
            Assert.That(symbols.Select(line => line.startColor), Is.All.EqualTo(Color.white), "背景に紛れて見えにくい");
            Assert.That(symbols.Max(line => line.bounds.max.y), Is.LessThan(bottom.y));
            Assert.That(symbols.Min(line => line.bounds.min.y), Is.GreaterThan(2 + Enemy.HalfHeight));
        }

        private static Vector2 ToField(Canvas canvas, Vector3 corner)
        {
            var rect = ((RectTransform)canvas.transform).rect;
            var at = ((Vector2)canvas.transform.InverseTransformPoint(corner) - rect.min) / rect.size;
            return Camera.main.ViewportToWorldPoint(at);
        }

        /// <summary>案内の図を、短点は「.」、長点は「-」で返す。</summary>
        private static string Diagram()
        {
            return string.Concat(GameObject.Find("Tutorial Diagram").GetComponentsInChildren<LineRenderer>().OrderBy(line => line.transform.position.x)
                .Select(line => line.bounds.size.x > line.bounds.size.y * 1.5f ? '-' : '.'));
        }

        private static void Study(char letter, int count)
        {
            var study = (LetterStudy)typeof(ScoreKeeper).GetField("_study", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(Object.FindAnyObjectByType<ScoreKeeper>());
            MorseCode.TryGet(letter, out var code);
            for (var i = 0; i < count; i++)
            {
                study.Record(new Shot(MorseSymbol.Dot, new CodedTarget(code), StrikeResult.Defeated));
            }
        }

        private static string ShownText()
        {
            return string.Join("\n", Object.FindObjectsByType<TMP_Text>().Select(text => text.text));
        }

        private static string[] Labels()
        {
            return Object.FindObjectsByType<MenuButton>().OrderBy(button => button.transform.position.x).Select(button => button.Label).ToArray();
        }

        private static string Selected()
        {
            var selected = EventSystem.current.currentSelectedGameObject;
            return selected == null ? null : selected.GetComponent<MenuButton>().Label;
        }

        private static IEnumerator Frames(int count)
        {
            for (var i = 0; i < count; i++)
            {
                yield return null;
            }
        }

        private static IEnumerator Until(System.Func<bool> condition)
        {
            var start = Time.time;
            while (!condition())
            {
                Assert.That(Time.time - start, Is.LessThan(30), "待っても起きない");
                yield return null;
            }
        }

        private Enemy Current()
        {
            return _spawner.Enemies.Single(enemy => !enemy.Target.IsDefeated);
        }

        private IEnumerator MoveUnder()
        {
            yield return Until(() => _spawner.Enemies.Any(enemy => !enemy.Target.IsDefeated));
            _player.transform.position = new Vector3(Current().transform.position.x, -4);
            yield return Frames(3);
        }

        private IEnumerator Defeat(char letter)
        {
            yield return MoveUnder();
            Assert.That(Current().Letter, Is.EqualTo(letter));
            yield return Perform(letter.ToString());
        }

        /// <summary>「・」は J、「−」は M のキーで打つ。</summary>
        private IEnumerator Strike(char letter)
        {
            yield return MoveUnder();
            Assert.That(Current().Letter, Is.EqualTo(letter));
            MorseCode.TryGet(letter, out var code);
            foreach (var symbol in code)
            {
                yield return Tap(symbol == MorseSymbol.Dot ? _keyboard.jKey : _keyboard.mKey);
            }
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
            yield return Frames(3);
            _performer.Dispose();
            _performer = null;
        }

        private IEnumerator Tap(ButtonControl button)
        {
            Press(button);
            yield return Frames(3);
            Release(button);
            yield return Frames(3);
        }

        /// <summary>タイトルのボタンから開く。</summary>
        private IEnumerator Open()
        {
            _keyboard ??= InputSystem.AddDevice<Keyboard>();
            yield return SceneManager.LoadSceneAsync("Menu");
            yield return Frames(3);
            yield return Tap(_keyboard.downArrowKey);
            Assert.That(Selected(), Is.EqualTo("TUTORIAL"));
            yield return Tap(_keyboard.enterKey);
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("Game"));
            _gun = Object.FindAnyObjectByType<PlayerGun>();
            _player = Object.FindAnyObjectByType<PlayerBody>();
            _spawner = Object.FindAnyObjectByType<EnemySpawner>();
            _tutorial = Object.FindAnyObjectByType<Tutorial>();
            _session = Object.FindAnyObjectByType<GameSession>();
        }
    }
}
