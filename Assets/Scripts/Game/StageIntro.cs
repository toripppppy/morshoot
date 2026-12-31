using TMPro;
using UnityEngine;

namespace Morshoot.Game
{
    /// <summary>ステージの始めに、枠の中へステージ名を出し、左右へ離しながら消す。仕様: docs/core/05-presentation.md</summary>
    [RequireComponent(typeof(TMP_Text))]
    public sealed class StageIntro : MonoBehaviour
    {
        /// <summary>戦場の上での、文字の大きさ</summary>
        private const float LetterSize = 0.6f;

        // 全体の時間のうち、現れ終わる時点と、消え始める時点
        private const float ShownAt = 0.25f;
        private const float LeavesAt = 0.6f;

        // 読み込みで1フレームが長引いても、表示が飛ばないようにする
        private const float LongestStep = 0.05f;

        [SerializeField] private GameTuning _tuning;
        [SerializeField] private Camera _camera;
        [SerializeField] private RectTransform _canvas;
        [SerializeField] private GameSession _session;

        private TMP_Text _text;
        private float _width;
        private float _age;

        private void Awake()
        {
            _text = GetComponent<TMP_Text>();
            _text.text = Words.Get("stage.intro", StageChoice.Index + 1);
            _width = _text.preferredWidth;
            _text.canvasRenderer.SetAlpha(0);
            gameObject.SetActive(!StageChoice.IsTutorial);
        }

        private void LateUpdate()
        {
            _age += Mathf.Min(Time.deltaTime, LongestStep);

            // 結果の文字に重ねない
            if (_session.IsOver || _age >= _tuning.StageIntroTime)
            {
                gameObject.SetActive(false);
                return;
            }

            var progress = _age / _tuning.StageIntroTime;
            var leaving = Mathf.InverseLerp(LeavesAt, 1, progress);
            _text.canvasRenderer.SetAlpha(Mathf.Min(Mathf.InverseLerp(0, ShownAt, progress), 1 - leaving));

            // ゆっくり動き出し、消えるころに一番速くなる。枠の外へは出さない
            var unit = FieldCamera.SizeOnCanvas(Vector2.one, _camera, _canvas).y;
            var scale = LetterSize * unit / _text.fontSize;
            var room = (_tuning.Field.width * unit / (_width * scale)) - 1;
            var spread = _width * Mathf.Max(0, room) * leaving * leaving;

            // 字間は、文字の大きさの100分の1を単位とする
            _text.characterSpacing = 100 * spread / (_text.text.Length * _text.fontSize);
            _text.rectTransform.anchoredPosition = (Vector2)((Vector3)_tuning.Field.center - _camera.transform.position) * unit;
            _text.rectTransform.localScale = Vector3.one * scale;
        }
    }
}
