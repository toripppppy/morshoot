using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Morshoot.Game
{
    /// <summary>
    /// 倒した敵の周りのどこか1か所に、入った得点を落とす。倍率が2以上なら、横に黄色で添える。
    /// 得点の入らない敵(ボスが出したもの)では何も出さず、見分けられるようにする。仕様: docs/core/05-presentation.md
    /// </summary>
    public sealed class ScoreDropDisplay : MonoBehaviour
    {
        /// <summary>戦場の上での、文字の大きさ</summary>
        private const float LetterSize = 0.45f;
        private const float PointsAlpha = 0.6f;

        // 敵の中心から、落ちる場所までの距離。散るときに下から中心へ浮かぶ符号と重ねない
        private const float Above = 0.8f;
        private const float Below = 1.45f;
        private const float Aside = 0.8f;
        private const float PartAbove = 0.9f;
        private const float PartAside = 0.3f;

        private const float DropHeight = 0.5f;
        private const float BounceHeight = 0.12f;

        // 全体の時間のうち、着くまでと、弾み終わるまで
        private const float LandAt = 0.25f;
        private const float RestAt = 0.45f;

        [SerializeField] private GameTuning _tuning;
        [SerializeField] private Camera _camera;
        [SerializeField] private RectTransform _canvas;
        [SerializeField] private GameSession _session;

        // 複製のもと。黄色で、いつもは隠しておく
        [SerializeField] private TMP_Text _template;

        private readonly List<(TMP_Text Text, Vector2 Landing, float Start, float Alpha)> _shown = new();

        /// <summary>倒した敵の得点を落とす。0点なら出さない。単語の文字なら、隣の文字や下の符号に重ねず、下りていく単語も追いつかないよう、上に落とす。</summary>
        public void Show(Enemy enemy)
        {
            // 練習では得点を見せない
            if (enemy.Points <= 0 || StageChoice.IsTutorial)
            {
                return;
            }

            var points = Add("Score Drop", enemy.Points.ToString());
            points.color = Color.white;
            var multiplier = enemy.Multiplier > 1 ? Add("Multiplier Drop", $"x{enemy.Multiplier}") : null;

            var gap = multiplier == null ? 0 : LetterSize / 3;
            var pointsWidth = Width(points);
            var width = pointsWidth + gap + (multiplier == null ? 0 : Width(multiplier));

            var area = _tuning.Field;
            var half = new Vector2(width, LetterSize) / 2;
            var lowest = area.min + half;
            var highest = area.max - half - new Vector2(0, DropHeight);
            var at = (Vector2)enemy.transform.position;
            var way = enemy.Word == null
                ? new Vector2(Random.Range(-Aside, Aside), IsAbove(at.y, lowest.y, highest.y) ? Above : -Below)
                : new Vector2(Random.Range(-PartAside, PartAside), PartAbove);
            var center = Vector2.Max(lowest, Vector2.Min(highest, at + way));

            var left = center.x - half.x;
            Drop(points, new Vector2(left + (pointsWidth / 2), center.y), PointsAlpha);
            if (multiplier != null)
            {
                Drop(multiplier, new Vector2(center.x + half.x - (Width(multiplier) / 2), center.y), 1);
            }
        }

        /// <summary>上と下のどちらに落とすか。枠に収まるほうを選び、どちらも収まるなら、その都度変える。</summary>
        private static bool IsAbove(float y, float lowest, float highest)
        {
            return y - Below < lowest || (y + Above <= highest && Random.value < 0.5f);
        }

        private TMP_Text Add(string label, string content)
        {
            var text = Instantiate(_template, _template.transform.parent);
            text.name = label;
            text.text = content;
            text.gameObject.SetActive(true);
            return text;
        }

        private static float Width(TMP_Text text)
        {
            return text.preferredWidth * LetterSize / text.fontSize;
        }

        private void Drop(TMP_Text text, Vector2 landing, float alpha)
        {
            _shown.Add((text, landing, Time.time, alpha));
            Place(_shown[^1]);
        }

        private void LateUpdate()
        {
            for (var i = _shown.Count - 1; i >= 0; i--)
            {
                // 結果の文字に重ねない
                if (_session.IsOver || Time.time - _shown[i].Start >= _tuning.ScoreDropTime)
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

        private void Place((TMP_Text Text, Vector2 Landing, float Start, float Alpha) shown)
        {
            var progress = (Time.time - shown.Start) / _tuning.ScoreDropTime;
            var unit = FieldCamera.SizeOnCanvas(Vector2.one, _camera, _canvas).y;
            var at = shown.Landing + (Vector2.up * Height(progress)) - (Vector2)_camera.transform.position;
            shown.Text.rectTransform.anchoredPosition = at * unit;
            shown.Text.rectTransform.localScale = Vector3.one * (LetterSize * unit / shown.Text.fontSize);

            // 色は、ボスの反転の演出が変える。落ち着いてから薄くする
            shown.Text.canvasRenderer.SetAlpha(shown.Alpha * Mathf.InverseLerp(1, RestAt, progress));
        }

        /// <summary>落ちる場所からの高さ。だんだん速く落ち、1回だけ小さく弾む。</summary>
        private static float Height(float progress)
        {
            if (progress < LandAt)
            {
                var fallen = progress / LandAt;
                return DropHeight * (1 - (fallen * fallen));
            }

            return BounceHeight * Mathf.Sin(Mathf.PI * Mathf.InverseLerp(LandAt, RestAt, progress));
        }
    }
}
