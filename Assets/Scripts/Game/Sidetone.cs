using System;
using UnityEngine;

namespace Morshoot.Game
{
    /// <summary>
    /// 符号のボタンを押している間だけ、信号音を鳴らす。
    /// 鳴り始めを遅らせないため、音は無音のまま流し続け、音量だけを変える。
    /// </summary>
    [RequireComponent(typeof(AudioSource), typeof(KeyInput))]
    public sealed class Sidetone : MonoBehaviour
    {
        [SerializeField] private GameTuning _tuning;

        private KeyInput _key;
        private AudioSource _source;
        private AudioClip _clip;
        private int _frequency;
        private bool _held;
        private float _soundUntil;

        private void Awake()
        {
            _key = GetComponent<KeyInput>();
            _source = GetComponent<AudioSource>();
            _source.loop = true;
            _source.volume = 0;
        }

        private void OnEnable()
        {
            _key.Pressed += OnPressed;
            _key.Released += OnReleased;
            _key.Cancelled += Silence;
            AudioSettings.OnAudioConfigurationChanged += OnAudioConfigurationChanged;
            StartTone();
        }

        private void OnDisable()
        {
            _key.Pressed -= OnPressed;
            _key.Released -= OnReleased;
            _key.Cancelled -= Silence;
            AudioSettings.OnAudioConfigurationChanged -= OnAudioConfigurationChanged;
            Silence();
            _source.Stop();
        }

        private void OnDestroy()
        {
            Destroy(_clip);
        }

        private void Update()
        {
            if (_frequency != _tuning.ToneFrequency)
            {
                StartTone();
            }

            _source.volume = _held || Time.unscaledTime < _soundUntil ? _tuning.ToneVolume * VolumeStore.Rate(VolumeKind.Effects) : 0;
        }

        /// <summary>つなぎ目なく繰り返せる、1秒分の正弦波を作る。</summary>
        public static AudioClip CreateTone(int frequency, int sampleRate)
        {
            var samples = new float[sampleRate];
            for (var i = 0; i < samples.Length; i++)
            {
                samples[i] = (float)Math.Sin(2 * Math.PI * frequency * i / sampleRate);
            }

            var clip = AudioClip.Create("Sidetone", samples.Length, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        /// <summary>ヘッドホンの抜き差しなどで出力先が変わると、流している音が止まるため、作り直す。</summary>
        private void OnAudioConfigurationChanged(bool deviceWasChanged)
        {
            StartTone();
        }

        private void StartTone()
        {
            var old = _clip;
            _frequency = _tuning.ToneFrequency;
            _clip = CreateTone(_frequency, AudioSettings.outputSampleRate);
            _source.clip = _clip;
            _source.Play();
            Destroy(old);
        }

        private void OnPressed(double time)
        {
            _held = true;

            // 1フレームのうちに離されるほど短い1打も、聞こえるようにする
            _soundUntil = Time.unscaledTime + _tuning.MinToneTime;
        }

        private void OnReleased(double time)
        {
            _held = false;
        }

        private void Silence()
        {
            _held = false;
            _soundUntil = 0;
            _source.volume = 0;
        }
    }
}
