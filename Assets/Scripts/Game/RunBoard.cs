using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace Morshoot.Game
{
    /// <summary>枠の外の右下に、今回の通しプレイの得点をステージごとに並べる。仕様: docs/core/05-presentation.md</summary>
    public sealed class RunBoard : MonoBehaviour
    {
        // これより小さくしないと枠の外に収まらないなら、読めないため出さない
        private const float SmallestScale = 0.4f;

        private const float Margin = 20;

        [SerializeField] private GameTuning _tuning;
        [SerializeField] private Camera _camera;
        [SerializeField] private StageList _stages;
        [SerializeField] private GameSession _session;
        [SerializeField] private ScoreKeeper _score;
        [SerializeField] private Text _numbers;
        [SerializeField] private Text _points;

        private RectTransform _canvas;

        private void Awake()
        {
            _canvas = (RectTransform)GetComponentInParent<Canvas>().transform;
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
        }

        private string Points(int stage)
        {
            return RunLog.Of(stage) is { } entry ? ScoreStyle.Show(entry) : stage == _session.Stage ? _score.Score.Points.ToString() : "-";
        }
    }
}
