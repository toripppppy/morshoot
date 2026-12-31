using System.Collections.Generic;
using UnityEngine;

namespace Morshoot.Tests
{
    /// <summary>AudioListener と同じ場所に置き、すべての音が混ざった後の左の音を録る。消音していても録れる。</summary>
    public class SoundRecorder : MonoBehaviour
    {
        private readonly List<float> _samples = new();

        public float[] Take()
        {
            lock (_samples)
            {
                return _samples.ToArray();
            }
        }

        // 音のスレッドから呼ばれる
        private void OnAudioFilterRead(float[] data, int channels)
        {
            lock (_samples)
            {
                for (var i = 0; i < data.Length; i += channels)
                {
                    _samples.Add(data[i]);
                }
            }
        }
    }
}
