using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Morshoot.Game
{
    /// <summary>単語をすべて倒した場所と、壁を壊した場所に、ボーナスの得点を浮かべる。仕様: docs/core/05-presentation.md</summary>
    public sealed class WordBonusDisplay : MonoBehaviour
    {
        /// <summary>戦場の上での、文字の大きさ</summary>
        private const float LetterSize = 0.6f;

        /// <summary>消えるまでに上へ動く距離</summary>
        private const float Rise = 0.6f;

        /// <summary>枠の上端から、少なくともこれだけ下に出す。</summary>
        private const float TopMargin = 1.5f;

        [SerializeField] private GameTuning _tuning;
        [SerializeField] private Camera _camera;
        [SerializeField] private RectTransform _canvas;
        [SerializeField] private GameSession _session;

        // 複製のもと。いつもは隠しておく
        [SerializeField] private TMP_Text _template;

        private readonly List<(TMP_Text Text, Vector3 From, float Start)> _shown = new();

        public bool IsShowing => _shown.Count > 0;

        /// <summary>戦場の上の位置に、得点を出す。multiplier は掛かった倍率で、2以上なら添える。titleKey は、上に添える言葉の名前。0点なら出さない。</summary>
        public void Show(Vector3 position, long points, string titleKey = "bonus.word", int multiplier = 1)
        {
            if (points <= 0)
            {
                return;
            }

            var text = Instantiate(_template, _template.transform.parent);
            text.name = "Word Bonus";
            text.text = $"{Words.Get(titleKey)}\n+{points}{(multiplier > 1 ? $" x{multiplier}" : "")}";
            text.gameObject.SetActive(true);

            // 端の壁でも、文字が枠からはみ出さないようにする
            var reach = Mathf.Max(0, _tuning.Field.xMax - (text.preferredWidth * LetterSize / text.fontSize / 2));
            _shown.Add((text, new Vector3(Mathf.Clamp(position.x, -reach, reach), Mathf.Min(position.y, _tuning.Field.yMax - TopMargin)), Time.time));
            Place(_shown[^1]);
        }

        private void LateUpdate()
        {
            for (var i = _shown.Count - 1; i >= 0; i--)
            {
                // 結果の文字に重ねない
                if (_session.IsOver || Time.time - _shown[i].Start >= _tuning.WordBonusTime)
                {
                    Destroy(_shown[i].Text.gameObject);
                    _shown.RemoveAt(i);
                }
                else
                {
                    Place(_shown[i]);
                }
            }
        }

        private void Place((TMP_Text Text, Vector3 From, float Start) shown)
        {
            var progress = (Time.time - shown.Start) / _tuning.WordBonusTime;
            var unit = FieldCamera.SizeOnCanvas(Vector2.one, _camera, _canvas).y;
            var at = shown.From + (Vector3.up * (Rise * progress)) - _camera.transform.position;
            shown.Text.rectTransform.anchoredPosition = (Vector2)at * unit;
            shown.Text.rectTransform.localScale = Vector3.one * (LetterSize * unit / shown.Text.fontSize);

            // 色は、ボスの反転の演出が変える。読む時間を取れるよう、後半になってから薄くする
            shown.Text.canvasRenderer.SetAlpha(Mathf.Min(1, 2 * (1 - progress)));
        }
    }
}
