using System;
using System.Collections.Generic;
using Morshoot.Core;
using UnityEngine;

namespace Morshoot.Game
{
    /// <summary>
    /// 標的の符号をお手本として並べ、打ち終えた分を光らせる。慣れた文字ではお手本を消し、受け取った弾だけを並べる。
    /// 誤った1打は赤く見せ、少し後に最初の状態へ戻す。
    /// </summary>
    public sealed class CodeLabel : MonoBehaviour
    {
        [SerializeField] private LineRenderer _symbolPrefab;
        [SerializeField] private float _scale = 0.3f;
        [SerializeField] private float _gap = 0.12f;
        [SerializeField] private Color _waiting = Color.gray;
        [SerializeField] private Color _done = Color.white;
        [SerializeField] private Color _wrong = new(1, 0.25f, 0.3f);

        private readonly List<LineRenderer> _symbols = new();
        private CodedTarget _target;
        private Func<bool> _hidesCode;
        private GameTuning _tuning;

        // 幅を収めるための縮小。1なら元の大きさ
        private float _fit = 1;

        // 赤く見せている、誤った1打
        private int _mistakeAt = -1;
        private float _mistakeUntil;
        private LineRenderer _received;

        /// <summary>生成の直後に、1回だけ呼ぶ。maxWidth を超える長い符号は、形を保って縮める。</summary>
        public void Show(CodedTarget target, Func<bool> hidesCode, GameTuning tuning, float maxWidth)
        {
            _tuning = tuning;
            target.Rejected += OnRejected;
            _hidesCode = hidesCode;
            _target = target;
            var width = -_gap;
            foreach (var symbol in target.Code)
            {
                width += Width(symbol) + _gap;
            }

            _fit = Mathf.Min(1, maxWidth / width);
            var x = -width * _fit / 2;
            foreach (var symbol in target.Code)
            {
                _symbols.Add(AddSymbol(symbol, x));
                x += Width(symbol) + (_gap * _fit);
            }
        }

        /// <summary>撃破したとき、符号のすべてを打ち終えた色で見せ、以後は変えない。</summary>
        public void ShowAll()
        {
            ClearMistake();
            foreach (var symbol in _symbols)
            {
                symbol.enabled = true;
                symbol.SetColor(_done);
            }

            enabled = false;
        }

        private void LateUpdate()
        {
            // 次の1打が正しければ、赤い表示を待たずに新しい並びにする
            if (_mistakeAt >= 0 && (Time.time >= _mistakeUntil || _target.Progress > 0))
            {
                ClearMistake();
            }

            // 誤ると再び表示するため、毎フレーム確かめる。赤く見せている間は、受け取った弾だけのままにする
            var hidesModel = _received != null || _hidesCode();
            var done = _mistakeAt >= 0 ? _mistakeAt : _target.Progress;
            for (var i = 0; i < _symbols.Count; i++)
            {
                _symbols[i].enabled = !hidesModel || i < done;
                _symbols[i].SetColor(i < done ? _done : i == _mistakeAt ? _wrong : _waiting);
            }
        }

        private void OnRejected(MorseSymbol symbol, int correct)
        {
            ClearMistake();
            _mistakeAt = correct;
            _mistakeUntil = Time.time + _tuning.KeyedCodeLinger;
            if (_hidesCode())
            {
                // お手本がないため、受け取った弾そのものを、続きの場所に並べる
                var left = _symbols[correct].transform.localPosition.x - (Width(_target.Code[correct]) / 2);
                _received = AddSymbol(symbol, left);
                _received.SetColor(_wrong);
            }
        }

        private void ClearMistake()
        {
            _mistakeAt = -1;
            if (_received != null)
            {
                Destroy(_received.gameObject);
            }

            _received = null;
        }

        private LineRenderer AddSymbol(MorseSymbol symbol, float left)
        {
            var line = Instantiate(_symbolPrefab, transform);
            line.SetSymbol(symbol);
            line.transform.localPosition = new Vector3(left + (Width(symbol) / 2), 0);
            line.transform.localScale = Vector3.one * (_scale * _fit);
            line.widthMultiplier *= _fit;
            return line;
        }

        private float Width(MorseSymbol symbol)
        {
            return _symbolPrefab.SymbolWidth(symbol, _scale) * _fit;
        }
    }
}
