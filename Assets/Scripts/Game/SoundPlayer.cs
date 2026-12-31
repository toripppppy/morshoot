using System;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Morshoot.Game
{
    /// <summary>
    /// 効果音と音楽を鳴らす。起動したときに Resources のプレハブから1つだけ作り、場面が変わっても残す。
    /// 決定の音が、場面の切り替えで途切れないようにするため。信号音は Sidetone が鳴らす。
    /// 仕様: docs/core/05-presentation.md「音」
    /// </summary>
    [AutoStaticsCleanup]
    public sealed partial class SoundPlayer : MonoBehaviour
    {
        /// <summary>Resources の中の、プレハブの名前</summary>
        public const string PrefabName = "Sound Player";

        private static SoundPlayer _instance;

        [SerializeField] private GameTuning _tuning;
        [SerializeField] private AudioSource _effects;
        [SerializeField] private AudioSource _music;

        [Header("効果音")]
        [SerializeField] private AudioClip _letterBreak;
        [SerializeField] private AudioClip _wordBreak;
        [SerializeField] private AudioClip _bossBreak;
        [SerializeField] private AudioClip _wallBreak;
        [SerializeField] private AudioClip _attackCorrect;
        [SerializeField] private AudioClip _attackMiss;
        [SerializeField] private AudioClip _playerDamaged;
        [SerializeField] private AudioClip _menuStart;
        [SerializeField] private AudioClip _menuClick;

        [Header("音楽(空なら無音)")]
        [Tooltip("タイトル、難易度選択、ステージ選択で繰り返す曲")]
        [SerializeField] private AudioClip _menuMusic;
        [Tooltip("ステージとチュートリアルで繰り返す曲")]
        [SerializeField] private AudioClip _stageMusic;

        /// <summary>効果音を鳴らすたびに知らせる。</summary>
        public event Action<Sound> Played;

        /// <summary>音が重なっても、前の音は途中で切らない。</summary>
        public static void Play(Sound sound)
        {
            if (_instance != null)
            {
                _instance.PlayEffect(sound);
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Create()
        {
            _instance = Instantiate(Resources.Load<SoundPlayer>(PrefabName));
            _instance.name = PrefabName;
            DontDestroyOnLoad(_instance.gameObject);
        }

        private void OnEnable()
        {
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        private void Update()
        {
            // 再生中に数値を調整できるよう、毎フレーム読み直す
            _music.volume = _tuning.MusicVolume * VolumeStore.Rate(VolumeKind.Music);
        }

        private void PlayEffect(Sound sound)
        {
            _effects.volume = _tuning.EffectVolume * VolumeStore.Rate(VolumeKind.Effects);
            _effects.PlayOneShot(ClipOf(sound));
            Played?.Invoke(sound);
        }

        private AudioClip ClipOf(Sound sound)
        {
            return sound switch
            {
                Sound.LetterBreak => _letterBreak,
                Sound.WordBreak => _wordBreak,
                Sound.BossBreak => _bossBreak,
                Sound.WallBreak => _wallBreak,
                Sound.AttackCorrect => _attackCorrect,
                Sound.AttackMiss => _attackMiss,
                Sound.PlayerDamaged => _playerDamaged,
                Sound.MenuStart => _menuStart,
                Sound.MenuClick => _menuClick,
                _ => throw new ArgumentOutOfRangeException(nameof(sound), sound, "音が決まっていない"),
            };
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            PlayMusic(scene.name == "Menu" ? _menuMusic : _stageMusic);
        }

        // 次のステージや再挑戦で場面を読み直しても、同じ曲なら頭に戻さない
        private void PlayMusic(AudioClip clip)
        {
            if (_music.clip == clip && _music.isPlaying)
            {
                return;
            }

            _music.Stop();
            _music.clip = clip;
            if (clip != null)
            {
                _music.volume = _tuning.MusicVolume * VolumeStore.Rate(VolumeKind.Music);
                _music.Play();
            }
        }
    }
}
