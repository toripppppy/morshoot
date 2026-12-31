using System.Linq;
using UnityEngine;

namespace Morshoot.Game
{
    /// <summary>
    /// 曲を途切れずに繰り返す。MP3 は前後にわずかな無音が付き、そのまま繰り返すとつなぎ目が途切れる。
    /// そのため2つの音源を交互に使い、曲の長さちょうどの間隔で、前の周の終わりに次の周の頭を重ねる。
    /// </summary>
    public sealed class LoopingMusic : MonoBehaviour
    {
        // 鳴らし始めを予約するための余裕(秒)
        private const double Lead = 0.05;

        [Tooltip("交互に使う2つの音源")]
        [SerializeField] private AudioSource[] _sources;

        private int _loopSamples;
        private int _next;

        /// <summary>鳴らしている曲。なければ null</summary>
        public AudioClip Clip { get; private set; }

        /// <summary>次の周を始める時刻(AudioSettings.dspTime)</summary>
        public double NextStart { get; private set; }

        public float Volume
        {
            set
            {
                foreach (var source in _sources)
                {
                    source.volume = value;
                }
            }
        }

        private bool IsPlaying => _sources.Any(source => source.isPlaying);

        /// <summary>曲を頭から鳴らす。loopSamples は繰り返す間隔で、0なら曲のファイルの長さにする。同じ曲を鳴らしていれば、何もしない。</summary>
        public void Play(AudioClip clip, int loopSamples)
        {
            if (Clip == clip)
            {
                return;
            }

            Clip = clip;
            foreach (var source in _sources)
            {
                source.Stop();
                source.clip = clip;
            }

            if (clip != null)
            {
                _loopSamples = loopSamples > 0 ? loopSamples : clip.samples;
                Restart();
            }
        }

        private void Update()
        {
            if (Clip == null)
            {
                return;
            }

            // ヘッドホンの抜き差しなどで出力先が変わると、予約ごと止まる。長く固まって予約に遅れたときも、始め直す
            if (!IsPlaying)
            {
                Restart();
            }
            else if (!_sources[_next].isPlaying)
            {
                Schedule();
            }
        }

        private void Restart()
        {
            NextStart = AudioSettings.dspTime + Lead;
            Schedule();
        }

        // 予約した音源は、鳴り始める前から isPlaying が true になる
        private void Schedule()
        {
            _sources[_next].timeSamples = 0;
            _sources[_next].PlayScheduled(NextStart);
            NextStart += (double)_loopSamples / Clip.frequency;
            _next = (_next + 1) % _sources.Length;
        }
    }
}
