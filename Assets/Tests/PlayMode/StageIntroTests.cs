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
    /// <summary>ステージの始まりの表示と、次のステージへのつなぎを、実際のシーンで確かめる。</summary>
    public class StageIntroTests : SteadyInputTestFixture
    {
        private GameTuning _tuning;

        public override void Setup()
        {
            base.Setup();
            SeparateRecords.Clear();
        }

        public override void TearDown()
        {
            StageChoice.Index = 0;
            StageChoice.ChosenMode = null;
            SeparateRecords.Clear();
            base.TearDown();
        }

        [UnityTest]
        public IEnumerator ステージ名が現れて左右へ離れながら設定した時間で消え枠から出ない([Values(0, 9)] int stage)
        {
            yield return Play(stage);
            var intro = Object.FindAnyObjectByType<StageIntro>();
            var text = intro.GetComponent<TMP_Text>();
            Assert.That(text.text, Is.EqualTo($"--- STAGE {stage + 1} ---"));

            var alphas = new System.Collections.Generic.List<float>();
            var widths = new System.Collections.Generic.List<float>();
            var start = Time.time;
            while (intro.isActiveAndEnabled)
            {
                alphas.Add(text.canvasRenderer.GetAlpha());
                Canvas.ForceUpdateCanvases();
                widths.Add(Width(text));
                Assert.That(Time.time - start, Is.LessThan(_tuning.StageIntroTime + 1), "消えない");
                yield return null;
            }

            Assert.That(Time.time - start, Is.EqualTo(_tuning.StageIntroTime).Within(0.1f));
            var peak = alphas.IndexOf(alphas.Max());
            Assert.That(alphas[peak], Is.EqualTo(1));
            Assert.That(alphas[0], Is.LessThan(0.2f), "急に現れた");
            Assert.That(alphas.Take(peak + 1), Is.Ordered);
            Assert.That(alphas[^1], Is.LessThan(0.2f), "急に消えた");
            Assert.That(widths[^1], Is.GreaterThan(widths[0] * 1.3f), "左右へ離れていない");

            var field = FieldCamera.SizeOnCanvas(_tuning.Field.size, Camera.main, (RectTransform)text.canvas.transform).x;
            Assert.That(widths.Max(), Is.LessThanOrEqualTo(field), "枠からはみ出した");
        }

        [UnityTest]
        public IEnumerator チュートリアルと結果画面では出さない([Values] bool tutorial)
        {
            yield return Play(tutorial ? StageChoice.Tutorial : 0);
            if (!tutorial)
            {
                Assert.That(Object.FindAnyObjectByType<StageIntro>() != null, Is.True);
                yield return Clear();
            }

            Assert.That(Object.FindAnyObjectByType<StageIntro>() == null, Is.True);
        }

        [UnityTest]
        public IEnumerator 次のステージは自機の位置を保ち幕を上げながら始まる()
        {
            yield return Play(0);
            yield return Clear();
            var at = new Vector3(2.5f, 1.5f);
            Object.FindAnyObjectByType<PlayerBody>().transform.position = at;
            var before = Backdrop().color.a;
            Object.FindAnyObjectByType<GameSession>().PlayNext();
            yield return null;
            yield return null;
            Assert.That(StageChoice.Index, Is.EqualTo(1));
            Assert.That(Object.FindAnyObjectByType<PlayerBody>().transform.position, Is.EqualTo(at));
            Assert.That(Backdrop().enabled, Is.True, "幕が急に消えた");
            Assert.That(Backdrop().color.a, Is.InRange(before * 0.7f, before));

            var last = Backdrop().color.a;
            for (var start = Time.time; Time.time - start < _tuning.CurtainTime + 0.1f;)
            {
                yield return null;
                Assert.That(Backdrop().color.a, Is.LessThanOrEqualTo(last));
                last = Backdrop().color.a;
            }

            Assert.That(Backdrop().enabled, Is.False);

            // 幕を上げた後でも、次の結果では同じ濃さに戻る
            yield return Clear();
            Assert.That(Backdrop().color.a, Is.EqualTo(before).Within(0.001f));
        }

        [UnityTest]
        public IEnumerator 読み込みで1フレームが長引いても幕とステージ名は飛ばない()
        {
            yield return Play(0);
            yield return Clear();
            var before = Backdrop().color.a;
            Object.FindAnyObjectByType<GameSession>().PlayNext();
            Time.captureDeltaTime = 0.3f;
            yield return null;
            Assert.That(Object.FindAnyObjectByType<GameSession>().IsContinued, Is.True, "まだ次のステージになっていない");
            Assert.That(Time.deltaTime, Is.EqualTo(0.3f).Within(0.01f), "長いフレームになっていない");

            // 次のフレームで、長いフレームの LateUpdate の結果を見る
            Time.captureDeltaTime = 1 / 60f;
            yield return null;
            Assert.That(Backdrop().color.a, Is.GreaterThan(before * 0.7f), "幕が飛んだ");
            Assert.That(Object.FindAnyObjectByType<StageIntro>().GetComponent<TMP_Text>().canvasRenderer.GetAlpha(), Is.LessThan(0.5f), "ステージ名が急に現れた");
        }

        [UnityTest]
        public IEnumerator 再挑戦では引き継がず最初の位置から始まる()
        {
            yield return Play(0);
            var home = Object.FindAnyObjectByType<PlayerBody>().transform.position;
            yield return Clear();
            Object.FindAnyObjectByType<PlayerBody>().transform.position = new Vector3(2.5f, 1.5f);
            Object.FindAnyObjectByType<GameSession>().PlayNext();
            yield return null;
            yield return null;
            Object.FindAnyObjectByType<GameSession>().Retry();
            yield return null;
            yield return null;
            Assert.That(Object.FindAnyObjectByType<PlayerBody>().transform.position, Is.EqualTo(home));
            Assert.That(Backdrop().enabled, Is.False);
        }

        private static Image Backdrop()
        {
            return Object.FindAnyObjectByType<Hud>().transform.Find("Backdrop").GetComponent<Image>();
        }

        /// <summary>画面に描かれている文字の、左端から右端まで。</summary>
        private static float Width(TMP_Text text)
        {
            var letters = text.textInfo.characterInfo.Take(text.textInfo.characterCount).Where(letter => letter.isVisible).ToArray();
            return (letters[^1].topRight.x - letters[0].bottomLeft.x) * text.transform.localScale.x;
        }

        private static IEnumerator Clear()
        {
            var spawner = Object.FindAnyObjectByType<EnemySpawner>();
            spawner.Begin(StageScript.Parse(""));
            foreach (var enemy in spawner.Enemies)
            {
                Object.Destroy(enemy.gameObject);
            }

            for (var i = 0; i < 4; i++)
            {
                yield return null;
            }

            Assert.That(Object.FindAnyObjectByType<GameSession>().IsCleared, Is.True);
        }

        private IEnumerator Play(int stage)
        {
            // クリア画面が出るモードで確かめる
            StageChoice.ChosenMode = GameMode.Learn;
            StageChoice.Index = stage;
            yield return SceneManager.LoadSceneAsync("Game");
            yield return null;
            _tuning = Resources.FindObjectsOfTypeAll<GameTuning>().Single();
        }
    }
}
