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

        private void Awake()
        {
            for (var i = 0; i < _word.Length; i++)
            {
                var letter = new GameObject(_word[i].ToString()).transform;
                letter.SetParent(transform, false);
                letter.localPosition = new Vector3(StageScript.FormationOffset(i, _word.Length) * _scale, 0);
                letter.localScale = Vector3.one * _scale;
                foreach (var stroke in LineShapes.Letter(_word[i]))
                {
                    var line = Instantiate(_strokePrefab, letter);
                    line.SetShape(stroke);
                    line.widthMultiplier *= _scale;
                }
            }
        }
    }
}
