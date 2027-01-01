using System;
using UnityEngine;
using UnityEngine.UI;

namespace Morshoot.Game
{
    /// <summary>画面を選ぶボタン。鍵がかかっている間は、選べても決定できない。</summary>
    [RequireComponent(typeof(Button), typeof(Image))]
    public sealed class MenuButton : MenuItem
    {
        private static readonly Color _lockedColor = new(0.55f, 0.55f, 0.55f);

        private bool _isLocked;

        /// <summary>決定したとき</summary>
        public event Action Chosen;

        /// <summary>true の間は暗くし、決定しても外れの音を鳴らすだけにする。</summary>
        public bool IsLocked
        {
            get => _isLocked;
            set
            {
                _isLocked = value;
                LabelColor = GetComponent<Image>().color = value ? _lockedColor : Color.white;
            }
        }

        /// <summary>決定したときに鳴らす音</summary>
        public Sound Sound { get; set; } = Sound.MenuClick;

        private void Awake()
        {
            GetComponent<Button>().onClick.AddListener(Choose);
        }

        private void Choose()
        {
            if (IsLocked)
            {
                SoundPlayer.Play(Sound.AttackMiss);
                return;
            }

            SoundPlayer.Play(Sound);
            Chosen?.Invoke();
        }
    }
}
