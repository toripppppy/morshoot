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

        // お手本を出さないモードでは、結果でも見せない
        private static string Notation(char letter)
        {
            return StageChoice.Mode.NeverShowsCode() ? "" : MorseCode.Notation(letter) + "  ";
        }

        private string Status()
        {
            return StageChoice.IsTutorial
                ? $"{Words.Get("title.tutorial")}\n\n{_tutorial.Step} / {Tutorial.StepCount}"
                : $"{Words.Get("stage.name", _session.Stage + 1)}\n{Words.Of(StageChoice.Mode)}"
                    + $"\n\n{Words.Get("hud.score")}\n{_score.Score.Points}"
                    + $"\n\n{Words.Get("hud.combo")}  {_score.Score.Combo}\nx{_score.Multiplier}"
                    + $"\n\n{Words.Get("hud.life")}  {_player.Life.Remaining}";
        }

        /// <summary>結果画面。誤りの多い文字を並べ、次に練習する文字が分かるようにする。</summary>
        private string Result()
        {
            if (StageChoice.IsTutorial)
            {
                return $"<size=64>{Words.Get("result.tutorial_clear")}</size>\n\n{Words.Get("result.ready")}";
            }

            var accuracy = _score.Keying.AccuracyPercent is { } percent ? $"{percent}%" : "-";
            var mistakes = _score.Keying.Mistakes.Take(ShownMistakes).Select(mistake => $"{mistake.Letter}  {Notation(mistake.Letter)}x{mistake.Count}");
            return $"<size=64>{Words.Get(_session.IsCleared ? "result.stage_clear" : "result.game_over")}</size>"
                + (_session.HasOpenedOverload ? $"\n{Words.Get("result.overload_open")}" : "")
                + $"\n\n{Words.Get("hud.score")}  {_score.Score.Points}\n{Words.Get("result.max_combo")}  {_score.Score.MaxCombo}\n{Words.Get("result.accuracy")}  {accuracy}"
                + $"\n\n{Words.Get("result.mistakes")}\n{string.Join("\n", mistakes.DefaultIfEmpty(Words.Get("result.none")))}";
        }
    }
}
