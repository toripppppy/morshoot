using System.Collections.Generic;
using Morshoot.Core;
using UnityEngine;

namespace Morshoot.Game
{
    /// <summary>敵と同じ線の文字で、単語を描く。題名に使う。</summary>
    public sealed class LineWord : MonoBehaviour
    {
        [SerializeField] private LineRenderer _strokePrefab;
        [SerializeField] private string _word = "MORSHOOT";
        [SerializeField, Min(0.1f)] private float _scale = 1.6f;

        private readonly List<Transform> _letters = new();

        public string Word => _word;

        /// <summary>文字の大きさ。敵の文字を1とする</summary>
        public float Scale => _scale;

        /// <summary>左から並んだ文字。まだ描いていなければ、ここで描く。</summary>
        public IReadOnlyList<Transform> Letters
        {
            get
            {
                if (_letters.Count == 0)
                {
                    Draw();
                }

                return _letters;
            }
        }

        /// <summary>単語の中での、左から index 番目(小数なら文字の間)の位置</summary>
        public Vector3 Slot(float index)
        {
            return new Vector3((index - ((_word.Length - 1) / 2f)) * StageScript.FormationSpacing * _scale, 0);
        }

        private void Draw()
        {
            for (var i = 0; i < _word.Length; i++)
            {
                var letter = new GameObject(_word[i].ToString()).transform;
                letter.SetParent(transform, false);
                letter.localPosition = Slot(i);
                letter.localScale = Vector3.one * _scale;
                foreach (var stroke in LineShapes.Letter(_word[i]))
                {
                    var line = Instantiate(_strokePrefab, letter);
                    line.SetShape(stroke);
                    line.widthMultiplier *= _scale;
                }

                _letters.Add(letter);
            }
        }
    }
}
