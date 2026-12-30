using System.Collections.Generic;
using Morshoot.Core;
using UnityEngine;

namespace Morshoot.Game
{
    /// <summary>
    /// 今の文字に対して打った符号を、自機のそばに並べる。
    /// 打ち終えたか誤ったときは少し残し、次の1打が来たらすぐ新しい並びに変える。
    /// </summary>
    public sealed class KeyedCodeView : MonoBehaviour
    {
        [SerializeField] private GameTuning _tuning;
        [SerializeField] private PlayerGun _gun;
        [SerializeField] private LineRenderer _symbolPrefab;
        [SerializeField] private float _scale = 0.36f;
        [SerializeField] private float _gap = 0.16f;
        [SerializeField] private float _offset = 0.6f;
        [SerializeField] private Color _color = Color.white;
        [SerializeField] private Color _wrongColor = Color.red;

        private readonly List<GameObject> _lines = new();
        private CodedTarget _target;
        private bool _finished;
        private float _clearAt;
        private float _width;

        private void OnEnable()
        {
            _gun.Fired += OnFired;
        }

        private void OnDisable()
        {
            _gun.Fired -= OnFired;
            Clear();
        }

        private void LateUpdate()
        {
            // 敵が画面の外へ出るか、弾を外して打ちかけが最初に戻ったら、表示も消す
            if (_finished ? Time.time >= _clearAt : !_gun.IsKeying(_target))
            {
                Clear();
            }

            var player = _gun.transform.position;
            var fitsRight = player.x + _offset + _width <= _tuning.Field.xMax;
            transform.position = player + (Vector3.right * (fitsRight ? _offset : -_offset - _width));
        }

        private void OnFired(Shot shot)
        {
            if (shot.Result == null)
            {
                return;
            }

            if (_finished || shot.Target != _target)
            {
                Clear();
            }

            _target = shot.Target;
            var wrong = shot.Result == StrikeResult.Rejected;
            Append(shot.Symbol, wrong);
            if (shot.Result != StrikeResult.Hit)
            {
                _finished = true;
                _clearAt = Time.time + _tuning.KeyedCodeLinger;
            }
        }

        private void Append(MorseSymbol symbol, bool wrong)
        {
            var symbolWidth = _symbolPrefab.SymbolWidth(symbol, _scale);
            var left = _lines.Count == 0 ? 0 : _width + _gap;
            var center = left + (symbolWidth / 2);
            _width = left + symbolWidth;

            var line = AddLine(center, wrong);
            line.SetSymbol(symbol);
            if (wrong)
            {
                // 色だけに頼らず、斜線を重ねて誤りを示す
                AddLine(center, true).SetShape(LineShapes.Slash());
            }
        }

        private LineRenderer AddLine(float x, bool wrong)
        {
            var line = Instantiate(_symbolPrefab, transform);
            line.transform.localPosition = new Vector3(x, 0);
            line.transform.localScale = Vector3.one * _scale;
            line.SetColor(wrong ? _wrongColor : _color);
            _lines.Add(line.gameObject);
            return line;
        }

        private void Clear()
        {
            foreach (var line in _lines)
            {
                Destroy(line);
            }

            _lines.Clear();
            _target = null;
            _finished = false;
            _width = 0;
        }
    }
}
