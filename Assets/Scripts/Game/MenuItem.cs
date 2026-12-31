using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Morshoot.Game
{
    /// <summary>メニューで選べるもの。選んでいる間は枠を太くする。マウスを乗せても選べる。</summary>
    public abstract class MenuItem : MonoBehaviour, ISelectHandler, IDeselectHandler, IPointerEnterHandler, IPointerMoveHandler
    {
        private const float ThinFrame = 4;
        private const float ThickFrame = 12;

        [SerializeField] private TMP_Text _label;

        // 枠の内側を塗る面。縁を残すことで、枠に見せる
        [SerializeField] private RectTransform _inside;

        /// <summary>選んだとき。まだ決定はしていない</summary>
        public event Action Selected;

        public string Label
        {
            get => _label.text;
            set => _label.text = value;
        }

        /// <summary>枠の太さ</summary>
        public float Frame => _inside.offsetMin.x;

        protected Color LabelColor
        {
            set => _label.color = value;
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
            // つまみを引いている間に、通り過ぎたほかのものを選ばない
            if (eventData.delta != Vector2.zero && !eventData.dragging)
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
