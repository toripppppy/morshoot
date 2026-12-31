using System.Collections.Generic;
using System.Linq;
using Morshoot.Core;
using TMPro;
using UnityEngine;

namespace Morshoot.Game
{
    /// <summary>
    /// 画面の端の符号表。このステージの文字だけを、列を揃えて並べる。LEARN とチュートリアルだけで出す。
    /// 戦場の左か下の、文字が大きく見えるほうに置く。
    /// </summary>
    public sealed class CodeTable : MonoBehaviour
    {
        // 縮めないときの、1文字分の広さと、その中で符号を書き始める位置
        private const float CellWidth = 150;
        private const float CellHeight = 44;
        private const float CodeOffset = 48;
        private const float Margin = 20;

        [SerializeField] private GameTuning _tuning;
        [SerializeField] private EnemySpawner _spawner;
        [SerializeField] private Camera _camera;

        // 並べる文字の見本。複製して使う
        [SerializeField] private TMP_Text _cell;

        private readonly List<(TMP_Text Letter, TMP_Text Code)> _cells = new();
        private RectTransform _rect;
        private RectTransform _canvas;
        private Vector2 _arrangedFor;

        private void Awake()
        {
            gameObject.SetActive(StageChoice.Mode == GameMode.Learn);
        }

        private void Start()
        {
            _rect = (RectTransform)transform;
            _canvas = (RectTransform)GetComponentInParent<Canvas>().transform;
            foreach (var letter in _spawner.Letters.OrderBy(letter => letter))
            {
                _cells.Add((AddText(letter.ToString()), AddText(MorseCode.Notation(letter))));
            }
        }

        private void LateUpdate()
        {
            // 戦場の左と下の、空いている広さ
            var space = (_canvas.rect.size - FieldCamera.SizeOnCanvas(_tuning.Field.size, _camera, _canvas)) / 2;
            if (space != _arrangedFor)
            {
                _arrangedFor = space;
                Arrange(space);
            }
        }

        private void Arrange(Vector2 space)
        {
            var side = new Vector2(space.x, _canvas.rect.height);
            var below = new Vector2(_canvas.rect.width, space.y);
            var best = (Columns: 1, Scale: 0f);

            // 同じ大きさで収まるなら、先に試したほうを使う
            best = Better(best, 2, side);
            best = Better(best, 1, side);
            best = Better(best, 3, side);

            for (var columns = 4; columns <= 9; columns++)
            {
                best = Better(best, columns, below);
            }

            var rows = RowsFor(best.Columns);
            var size = new Vector2(CellWidth, CellHeight) * best.Scale;
            _rect.anchoredPosition = Vector2.one * (Margin / 2);
            _rect.sizeDelta = new Vector2(best.Columns * size.x, rows * size.y);
            for (var i = 0; i < _cells.Count; i++)
            {
                // 上から下へ読み、次の列へ移る
                var corner = new Vector2(i / rows * size.x, -(i % rows) * size.y);
                Place(_cells[i].Letter, corner, best.Scale);
                Place(_cells[i].Code, corner + (CodeOffset * best.Scale * Vector2.right), best.Scale);
            }
        }

        private (int Columns, float Scale) Better((int Columns, float Scale) best, int columns, Vector2 space)
        {
            var fit = (space - (Margin * Vector2.one)) / new Vector2(columns * CellWidth, RowsFor(columns) * CellHeight);
            var scale = Mathf.Min(1, fit.x, fit.y);
            return scale > best.Scale ? (columns, scale) : best;
        }

        private int RowsFor(int columns)
        {
            return Mathf.CeilToInt((float)_cells.Count / columns);
        }

        private TMP_Text AddText(string shown)
        {
            var text = Instantiate(_cell, transform);
            text.text = shown;
            text.gameObject.SetActive(true);
            return text;
        }

        private static void Place(TMP_Text text, Vector2 corner, float scale)
        {
            text.rectTransform.anchoredPosition = corner;
            text.rectTransform.localScale = Vector3.one * scale;
        }
    }
}
