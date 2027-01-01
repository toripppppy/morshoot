using System.Collections.Generic;
using UnityEngine;

namespace Morshoot.Game
{
    /// <summary>
    /// 撃破の演出。文字は破片になって散り、1文字の敵では、打った符号が文字のあった場所に浮かび上がる。
    /// 見せるだけで、当たり判定や標的には関わらない。
    /// </summary>
    public sealed class DefeatEffect : MonoBehaviour
    {
        /// <summary>破片の長さの上限</summary>
        private const float PieceLength = 0.4f;

        /// <summary>敵や弾を隠さないよう、奥に描く。</summary>
        private const int SortingOrder = -1;

        private const float CodeGrowth = 1.6f;

        private readonly List<Piece> _pieces = new();
        private Transform _code;
        private Vector3 _codeFrom;
        private LineRenderer[] _symbols;
        private float[] _symbolWidths;
        private float _duration;
        private float _age;

        /// <summary>生成の直後に、1回だけ呼ぶ。code は敵の下に出ていた符号で、このオブジェクトが引き取る。浮かべないなら null。thickness は、線の太さの倍率</summary>
        public void Play(char letter, LineRenderer strokePrefab, Transform code, GameTuning tuning, float thickness = 1)
        {
            _duration = tuning.ShatterTime;
            foreach (var (from, to) in LineShapes.Split(LineShapes.Letter(letter), PieceLength))
            {
                var center = (from + to) / 2;
                var line = Instantiate(strokePrefab, transform);
                line.transform.localPosition = center;
                line.SetShape(new[] { from - center, to - center });
                line.widthMultiplier *= thickness;
                line.sortingOrder = SortingOrder;

                // 弾に突き上げられたように、外側と少し上へ散らす。左右で逆に回す
                var travel = (center.normalized + (Vector3.up * 0.4f)) * tuning.ShatterDistance;
                _pieces.Add(new Piece(line, center, travel, center.x < 0 ? 200 : -200));
            }

            if (code == null)
            {
                return;
            }

            _code = code;
            _code.SetParent(transform, true);
            _codeFrom = _code.localPosition;
            _symbols = _code.GetComponentsInChildren<LineRenderer>();
            _symbolWidths = new float[_symbols.Length];
            for (var i = 0; i < _symbols.Length; i++)
            {
                _symbolWidths[i] = _symbols[i].widthMultiplier;
            }
        }

        private void Update()
        {
            _age += Time.deltaTime;
            if (_age >= _duration)
            {
                Destroy(gameObject);
                return;
            }

            // 勢いよく飛び出して、ゆっくり止まる
            var progress = _age / _duration;
            var eased = 1 - Mathf.Pow(1 - progress, 3);
            foreach (var piece in _pieces)
            {
                piece.Line.transform.SetLocalPositionAndRotation(piece.From + (piece.Travel * eased), Quaternion.Euler(0, 0, piece.Spin * eased));
                piece.Line.widthMultiplier = piece.Width * (1 - progress);
            }

            if (_code == null)
            {
                return;
            }

            // 符号は読めるよう、後半になってから細くする
            _code.localPosition = Vector3.Lerp(_codeFrom, Vector3.zero, eased);
            _code.localScale = Vector3.one * Mathf.Lerp(1, CodeGrowth, eased);
            for (var i = 0; i < _symbols.Length; i++)
            {
                _symbols[i].widthMultiplier = _symbolWidths[i] * Mathf.Lerp(1, CodeGrowth, eased) * Mathf.Min(1, 2 * (1 - progress));
            }
        }

        private readonly struct Piece
        {
            public Piece(LineRenderer line, Vector3 from, Vector3 travel, float spin)
            {
                Line = line;
                From = from;
                Travel = travel;
                Spin = spin;
                Width = line.widthMultiplier;
            }

            public LineRenderer Line { get; }

            public Vector3 From { get; }

            public Vector3 Travel { get; }

            public float Spin { get; }

            public float Width { get; }
        }
    }
}
