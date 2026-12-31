using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Morshoot.Game
{
    /// <summary>画面を選ぶボタン。選んでいる間は枠を太くする。マウスを乗せても選べる。鍵がかかっている間は、選べても決定できない。</summary>
    [RequireComponent(typeof(Button), typeof(Image))]
    public sealed class MenuButton : MonoBehaviour, ISelectHandler, IDeselectHandler, IPointerEnterHandler, IPointerMoveHandler
    {
        private const float ThinFrame = 4;
        private const float ThickFrame = 12;

        private static readonly Color _lockedColor = new(0.55f, 0.55f, 0.55f);

        [SerializeField] private TMP_Text _label;

        // 枠の内側を塗る面。縁を残すことで、枠に見せる
        [SerializeField] private RectTransform _inside;

        private bool _isLocked;

        /// <summary>決定したとき</summary>
        public event Action Chosen;

        /// <summary>選んだとき。まだ決定はしていない</summary>
        public event Action Selected;

        /// <summary>true の間は暗くし、決定しても何も起こさない。</summary>
        public bool IsLocked
        {
            get => _isLocked;
            set
            {
                _isLocked = value;
                _label.color = GetComponent<Image>().color = value ? _lockedColor : Color.white;
            }
        }

        /// <summary>決定したときに鳴らす音</summary>
        public Sound Sound { get; set; } = Sound.MenuClick;

        public string Label
        {
            get => _label.text;
            set => _label.text = value;
        }

        /// <summary>枠の太さ</summary>
        public float Frame => _inside.offsetMin.x;

        private void Awake()
        {
            GetComponent<Button>().onClick.AddListener(Choose);
        }

        private void Choose()
        {
            if (!IsLocked)
            {
                SoundPlayer.Play(Sound);
                Chosen?.Invoke();
            }
        }

        // 選んだまま隠れても、次に開いたときに太い枠を残さない
        private void OnDisable()
        {
            SetFrame(ThinFrame);
        }

        public void Select()
        {
            EventSystem.current.SetSelectedGameObject(gameObject);
        }

        void ISelectHandler.OnSelect(BaseEventData eventData)
        {
            SetFrame(ThickFrame);
            Selected?.Invoke();
        }

        void IDeselectHandler.OnDeselect(BaseEventData eventData)
        {
            SetFrame(ThinFrame);
        }

        void IPointerEnterHandler.OnPointerEnter(PointerEventData eventData)
        {
            SelectIfMoved(eventData);
        }

        void IPointerMoveHandler.OnPointerMove(PointerEventData eventData)
        {
            SelectIfMoved(eventData);
        }

        // 止まっているポインタの下にボタンが現れただけでは選ばない。キーボードで選んだものを横取りしないため
        private void SelectIfMoved(PointerEventData eventData)
        {
            if (eventData.delta != Vector2.zero)
            {
                Select();
            }
        }

        private void SetFrame(float width)
        {
            _inside.offsetMin = Vector2.one * width;
            _inside.offsetMax = Vector2.one * -width;
        }
    }
}
