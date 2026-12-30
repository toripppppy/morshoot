using System.Linq;
using Morshoot.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Morshoot.Game
{
    /// <summary>画面の文字表示。見た目は仮。</summary>
    public sealed class Hud : MonoBehaviour
    {
        [SerializeField] private GameSession _session;
        [SerializeField] private PlayerBody _player;
        [SerializeField] private ScoreKeeper _score;
        [SerializeField] private Text _status;
        [SerializeField] private Text _message;
        [SerializeField] private Text _codeTable;

        // 結果の文字を読めるよう、残った敵や自機を暗く沈める幕
        [SerializeField] private Image _backdrop;

        private void Awake()
        {
            // 縦長の画面でもプレイ領域の下に収まるよう、3文字ずつ並べる
            const int columns = 3;
            var cells = MorseCode.Letters.Select((letter, i) => $"{letter} {MorseCode.Notation(letter)}{(i % columns == columns - 1 ? "\n" : "      ")}");
            _codeTable.text = string.Concat(cells).TrimEnd();
        }

        private void LateUpdate()
        {
            // 結果に重なって読めなくなるため、終わったら消す
            _status.text = _session.IsOver ? "" : $"SCORE\n{_score.Score.Points}\n\nCOMBO  {_score.Score.Combo}\nx{_score.Multiplier}\n\nLIFE  {_player.Life.Remaining}";
            _backdrop.enabled = _session.IsOver;
            _message.text = _session.IsOver ? Result() : "";
        }

        /// <summary>結果画面。誤りの多い文字を、正しい符号と一緒に並べ、次に練習する文字が分かるようにする。</summary>
        private string Result()
        {
            var accuracy = _score.Keying.AccuracyPercent is { } percent ? $"{percent}%" : "-";
            var mistakes = _score.Keying.Mistakes.Select(mistake => $"{mistake.Letter}  {MorseCode.Notation(mistake.Letter)}  x{mistake.Count}");
            return (_session.IsCleared ? "STAGE CLEAR" : "GAME OVER")
                + $"\n<size=40>\nSCORE  {_score.Score.Points}\nMAX COMBO  {_score.Score.MaxCombo}\nACCURACY  {accuracy}"
                + $"\n\nMISTAKES\n{string.Join("\n", mistakes.DefaultIfEmpty("NONE"))}\n\nPRESS ENTER</size>";
        }
    }
}
