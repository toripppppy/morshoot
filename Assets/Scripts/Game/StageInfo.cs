using System.Linq;
using Morshoot.Core;
using TMPro;
using UnityEngine;

namespace Morshoot.Game
{
    /// <summary>ステージ選択の右半分。選んでいるステージの名前、スコア表、登場する文字を見せる。</summary>
    public sealed class StageInfo : MonoBehaviour
    {
        [SerializeField] private StageList _stages;
        [SerializeField] private TMP_Text _name;

        // スコア表の列。数字の桁が揃うよう、得点とクリアの印を分ける
        [SerializeField] private TMP_Text _points;
        [SerializeField] private TMP_Text _marks;

        [SerializeField] private TMP_Text _letters;

        [Tooltip("そのステージで初めて出る文字の色")]
        [SerializeField] private Color _newLetter = new(1, 0.85f, 0);

        public void Show(GameMode mode, int stage)
        {
            _name.text = Words.Get("stage.name", stage + 1);
            var scores = RecordStore.Records.Scores(mode, stage);
            var rows = Enumerable.Range(0, PlayRecords.TableSize).ToArray();
            _points.text = string.Join("\n", rows.Select(row => row < scores.Count ? ScoreStyle.Show(scores[row]) : "-"));
            _marks.text = string.Join("\n", rows.Select(row => row < scores.Count && scores[row].IsCleared ? Words.Get("stage.cleared") : ""));

            var known = _stages.LettersBefore(stage).ToHashSet();
            var color = ColorUtility.ToHtmlStringRGB(_newLetter);
            _letters.text = string.Join(" ", _stages.Load(stage).Letters.OrderBy(letter => letter)
                .Select(letter => known.Contains(letter) ? letter.ToString() : $"<color=#{color}>{letter}</color>"));
        }
    }
}
