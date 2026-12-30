using System.Collections;
using System.Linq;
using System.Reflection;
using Morshoot.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Morshoot.Tests
{
    public class SidetoneTests : InputTestFixture
    {
        private Keyboard _keyboard;
        private Sidetone _sidetone;
        private AudioSource _source;
        private GameTuning _tuning;
        private GameTuning _trialTuning;

        [Test]
        public void テストの間はエディタが消音されている()
        {
            Assert.That(UnityEditor.EditorUtility.audioMasterMute, Is.True);
        }

        [UnityTest]
        public IEnumerator 押している間だけ鳴る()
        {
            yield return LoadGame();
            Assert.That(_source.isPlaying, Is.True);
            Assert.That(_source.volume, Is.Zero);

            Press(_keyboard.spaceKey);
            yield return null;
            Assert.That(_source.volume, Is.EqualTo(_tuning.ToneVolume).Within(0.001f));
            Assert.That(_source.volume, Is.GreaterThan(0));

            // 長点が出た後も、離すまでは鳴り続ける
            yield return Wait(_tuning.DashThreshold + 0.1f);
            Assert.That(_source.volume, Is.GreaterThan(0));

            Release(_keyboard.spaceKey);
            yield return null;
            yield return null;
            Assert.That(_source.volume, Is.Zero);
        }

        [UnityTest]
        public IEnumerator 一瞬の1打も鳴ってから止まる()
        {
            yield return LoadGame();

            Press(_keyboard.spaceKey);
            Release(_keyboard.spaceKey);
            yield return null;
            Assert.That(_source.volume, Is.GreaterThan(0));

            yield return Wait(_tuning.MinToneTime + 0.05f);
            Assert.That(_source.volume, Is.Zero);
        }

        [UnityTest]
        public IEnumerator 画面から離れると止まる()
        {
            yield return LoadGame();
            Press(_keyboard.spaceKey);
            yield return null;
            Assert.That(_source.volume, Is.GreaterThan(0));

            _sidetone.SendMessage("OnApplicationFocus", false);
            Assert.That(_source.volume, Is.Zero);
            yield return null;
            yield return null;
            Assert.That(_source.volume, Is.Zero);
        }

        [UnityTest]
        public IEnumerator 音声の出力先が変わっても鳴り続ける()
        {
            yield return LoadGame();

            // ヘッドホンの抜き差しなどで、音声の仕組み全体が作り直された状況
            Assert.That(AudioSettings.Reset(AudioSettings.GetConfiguration()), Is.True);
            yield return null;
            Assert.That(_source.isPlaying, Is.True);
            Assert.That(_source.volume, Is.Zero);

            Press(_keyboard.spaceKey);
            yield return null;
            Assert.That(_source.volume, Is.GreaterThan(0));
        }

        [UnityTest]
        public IEnumerator シーンでは設定した高さの音を繰り返す()
        {
            yield return LoadGame();
            Assert.That(_source.loop, Is.True);
            Assert.That(CountRises(_source.clip), Is.EqualTo(_tuning.ToneFrequency));

            // 元の設定アセットを変えないよう、写しの高さを変えて読ませる
            var tuning = _trialTuning = Object.Instantiate(_tuning);
            JsonUtility.FromJsonOverwrite("{\"_toneFrequency\":730}", tuning);
            typeof(Sidetone).GetField("_tuning", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(_sidetone, tuning);
            yield return null;
            yield return null;
            Assert.That(_source.isPlaying, Is.True);
            Assert.That(CountRises(_source.clip), Is.EqualTo(730), "再生中に変えた高さが反映されない");

            AudioSettings.Reset(AudioSettings.GetConfiguration());
            yield return null;
            Assert.That(CountRises(_source.clip), Is.EqualTo(730));
        }

        [TestCase(600, 48000)]
        [TestCase(701, 44100)]
        public void 設定した高さの音がつなぎ目なく繰り返す(int frequency, int sampleRate)
        {
            var clip = Sidetone.CreateTone(frequency, sampleRate);
            var samples = Samples(clip);
            var rises = CountRises(clip);
            Object.Destroy(clip);

            Assert.That(samples.Length, Is.EqualTo(sampleRate));
            Assert.That(samples.Max(), Is.InRange(0.99f, 1));
            Assert.That(rises, Is.EqualTo(frequency));

            var maxStep = 0f;
            for (var i = 0; i < samples.Length; i++)
            {
                maxStep = Mathf.Max(maxStep, Mathf.Abs(samples[(i + 1) % samples.Length] - samples[i]));
            }

            Assert.That(maxStep, Is.LessThan(2 * Mathf.PI * frequency / sampleRate * 1.01f), "継ぎ目で音が飛ぶ");
        }

        private static float[] Samples(AudioClip clip)
        {
            var samples = new float[clip.samples];
            clip.GetData(samples, 0);
            return samples;
        }

        /// <summary>1秒間に下から上へ0を横切る回数。音の高さになる。末尾から先頭への継ぎ目も含める。</summary>
        private static int CountRises(AudioClip clip)
        {
            var samples = Samples(clip);
            return samples.Where((x, i) => x < -0.0001f && samples[(i + 1) % samples.Length] >= -0.0001f).Count();
        }

        public override void TearDown()
        {
            Object.DestroyImmediate(_trialTuning);
            base.TearDown();
        }

        private IEnumerator LoadGame()
        {
            _keyboard = InputSystem.AddDevice<Keyboard>();
            yield return SceneManager.LoadSceneAsync("Game");
            yield return null;
            _sidetone = Object.FindAnyObjectByType<Sidetone>();
            _source = _sidetone.GetComponent<AudioSource>();
            _tuning = Resources.FindObjectsOfTypeAll<GameTuning>().Single();
        }

        private static IEnumerator Wait(float seconds)
        {
            var until = Time.unscaledTime + seconds;
            while (Time.unscaledTime < until)
            {
                yield return null;
            }

            yield return null;
        }
    }
}
