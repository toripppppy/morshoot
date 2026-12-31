using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Morshoot.Game
{
    /// <summary>音量のスライダー。左右のキーでも、つまみを引いても変えられる。変えるとすぐに保存する。</summary>
    [RequireComponent(typeof(Slider))]
    public sealed class VolumeSlider : MenuItem
    {
        [SerializeField] private VolumeKind _kind;
        [SerializeField] private TMP_Text _number;

        private Slider _slider;

        private void Awake()
        {
            _slider = GetComponent<Slider>();
            _slider.wholeNumbers = true;
            _slider.minValue = 0;
            _slider.maxValue = VolumeStore.Max;
            _slider.SetValueWithoutNotify(VolumeStore.Level(_kind));
            _slider.onValueChanged.AddListener(Choose);
            ShowNumber();
        }

        private void Choose(float level)
        {
            VolumeStore.Choose(_kind, Mathf.RoundToInt(level));
            ShowNumber();

            // 新しい大きさを、その場で聞いて確かめられるようにする
            if (_kind == VolumeKind.Effects)
            {
                SoundPlayer.Play(Sound.MenuClick);
            }
        }

        private void ShowNumber()
        {
            _number.text = VolumeStore.Level(_kind).ToString();
        }
    }
}
