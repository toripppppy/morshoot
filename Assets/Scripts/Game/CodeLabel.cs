using System;
using System.Collections.Generic;
using Morshoot.Core;
using UnityEngine;

namespace Morshoot.Game
{
    /// <summary>標的の符号を並べ、打ち終えた分を光らせる。慣れた文字では、打ち終えた分だけを見せる。</summary>
    public sealed class CodeLabel : MonoBehaviour
    {
        [SerializeField] private LineRenderer _symbolPrefab;
        [SerializeField] private float _scale = 0.3f;
        [SerializeField] private float _gap = 0.12f;
        [SerializeField] private Color _waiting = Color.gray;
        [SerializeField] private Color _done = Color.white;

        private readonly List<LineRenderer> _symbols = new();
        private CodedTarget _target;
        private Func<bool> _isMastered;

        public void Show(CodedTarget target, Func<bool> isMastered)
        {
            _isMastered = isMastered;
            _target = target;
            var width = -_gap;
            foreach (var symbol in target.Code)
            {
                width += Width(symbol) + _gap;
            }

            var x = -width / 2;
            foreach (var symbol in target.Code)
            {
                var line = Instantiate(_symbolPrefab, transform);
                line.SetSymbol(symbol);
                line.transform.localPosition = new Vector3(x + (Width(symbol) / 2), 0);
                line.transform.localScale = Vector3.one * _scale;
                _symbols.Add(line);
                x += Width(symbol) + _gap;
            }
        }

        private void LateUpdate()
        {
            // 誤ると再び表示するため、毎フレーム確かめる
            var isMastered = _isMastered();
            for (var i = 0; i < _symbols.Count; i++)
            {
                _symbols[i].enabled = !isMastered || i < _target.Progress;
                _symbols[i].SetColor(i < _target.Progress ? _done : _waiting);
            }
        }

        private float Width(MorseSymbol symbol)
        {
            return _symbolPrefab.SymbolWidth(symbol, _scale);
        }
    }
}
