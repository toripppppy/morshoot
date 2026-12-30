using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace Morshoot.Game
{
    /// <summary>枠の外の右側に、今回の通しプレイの得点をステージごとに並べる。仕様: docs/core/05-presentation.md</summary>
    public sealed class RunBoard : MonoBehaviour
    {
        // これより小さくしないと枠の外に収まらないなら、読めないため出さない
        private const float SmallestScale = 0.4f;

        private const float Margin = 20;

        [SerializeField] private GameTuning _tuning;
        [SerializeField] private Camera _camera;
        [SerializeField] private StageList _stages;
        [SerializeField] private Text _numbers;
        [SerializeField] private Text _points;

        private RectTransform _canvas;

        // 上の得点の表示と左端がそろう位置
        private Vector2 _home;

        private void Awake()
        {
            _canvas = (RectTransform)GetComponentInParent<Canvas>().transform;
            _home = ((RectTransform)transform).anchoredPosition;
            _numbers.text = string.Join("\n", Enumerable.Range(1, _stages.Count));
            gameObject.SetActive(!StageChoice.IsTutorial);
        }

        private void LateUpdate()
        {
            _points.text = string.Join("\n", Enumerable.Range(0, _stages.Count).Select(Points));

            var rect = (RectTransform)transform;
            var space = (_canvas.rect.width - FieldCamera.SizeOnCanvas(_tuning.Field.size, _camera, _canvas).x) / 2;
            var scale = Mathf.Min(1, (space - (2 * Margin)) / rect.rect.width);
            rect.localScale = scale < SmallestScale ? Vector3.zero : Vector3.one * scale;

            // 横に狭い画面では、枠に重ならないところまで右へ寄せる
            rect.anchoredPosition = new Vector2(Mathf.Max(_home.x, Margin + (rect.rect.width * scale) - space), _home.y);
        }

        private static string Points(int stage)
        {
            return RunLog.Of(stage) is { } entry ? ScoreStyle.Show(entry) : "-";
        }
    }
}
