using System.Linq;
using Morshoot.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Morshoot.Game
{
    /// <summary>画面の文字表示。見た目は仮。</summary>
    public sealed class Hud : MonoBehaviour
    {
        // 誤りの多い順に出す文字の数。練習する文字を絞り、画面に収めるため
        private const int ShownMistakes = 8;

        // 読み込みで1フレームが長引いても、幕が急に消えないようにする
        private const float LongestStep = 0.05f;

        [SerializeField] private GameTuning _tuning;
        [SerializeField] private GameSession _session;
        [SerializeField] private PlayerBody _player;
        [SerializeField] private ScoreKeeper _score;
        [SerializeField] private Tutorial _tutorial;
        [SerializeField] private TMP_Text _status;
        [SerializeField] private TMP_Text _message;

        // 結果の文字を読めるよう、残った敵や自機を暗く沈める幕
        [SerializeField] private Image _backdrop;

        private float _curtain;
        private float _curtainAge;

        private void Awake()
        {
            _curtain = _backdrop.color.a;
        }

        private void LateUpdate()
        {
            // 結果に重なって読めなくなるため、終わったら消す
            _status.text = _session.IsOver ? "" : Status();
            DrawCurtain();
            _message.text = _session.IsOver ? Result() : "";
        }

        // 次のステージへ続けて進んだときは、前の結果の幕を上げながら始める
        private void DrawCurtain()
        {
            _curtainAge += Mathf.Min(Time.deltaTime, LongestStep);
            var rest = _session.IsContinued ? Mathf.Clamp01(1 - (_curtainAge / Mathf.Max(0.001f, _tuning.CurtainTime))) : 0;
            var color = _backdrop.color;
            color.a = _curtain * (_session.IsOver ? 1 : rest);
            _backdrop.color = color;
            _backdrop.enabled = color.a > 0;
        }

        // OPERATOR では、結果でもお手本を見せない
        private static string Notation(char letter)
        {
            return StageChoice.Mode == GameMode.Operator ? "" : MorseCode.Notation(letter) + "  ";
        }

        private string Status()
        {
            return StageChoice.IsTutorial
                ? $"TUTORIAL\n\n{_tutorial.Step} / {Tutorial.StepCount}"
                : $"STAGE {_session.Stage + 1}\n{StageChoice.Mode.ToString().ToUpperInvariant()}\n\nSCORE\n{_score.Score.Points}\n\nCOMBO  {_score.Score.Combo}\nx{_score.Multiplier}\n\nLIFE  {_player.Life.Remaining}";
        }

        /// <summary>結果画面。誤りの多い文字を並べ、次に練習する文字が分かるようにする。</summary>
        private string Result()
        {
            if (StageChoice.IsTutorial)
            {
                return "<size=64>TUTORIAL CLEAR</size>\n\nYOU ARE READY FOR STAGE 1";
            }

            var accuracy = _score.Keying.AccuracyPercent is { } percent ? $"{percent}%" : "-";
            var mistakes = _score.Keying.Mistakes.Take(ShownMistakes).Select(mistake => $"{mistake.Letter}  {Notation(mistake.Letter)}x{mistake.Count}");
            return $"<size=64>{(_session.IsCleared ? "STAGE CLEAR" : "GAME OVER")}</size>"
                + $"\n\nSCORE  {_score.Score.Points}\nMAX COMBO  {_score.Score.MaxCombo}\nACCURACY  {accuracy}"
                + $"\n\nMISTAKES\n{string.Join("\n", mistakes.DefaultIfEmpty("NONE"))}";
        }
    }
}
