using Morshoot.Core;
using Morshoot.Game;
using Unity.Pipeline.Commands;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Morshoot.EditorTools
{
    /// <summary>解禁に関わらずステージを試す Unity CLI のコマンド。使い方: docs/core/06-development.md</summary>
    internal static class StageCommands
    {
        private const string TrialKey = "Records Trial";
        private const int StageCount = 10;

        [CliGroupCommand("stage", "再生中のゲームで、解禁していないステージも始める。再生を止めるまで、遊んだ記録は別の場所に残す。", Effect = CommandEffect.Additive)]
        internal static ExitCode Open(
            CommandContext cmd,
            [CliArg("stage", "ステージの番号。1から10", Required = true)] int stage,
            [CliArg("mode", "モード")] GameMode mode = GameMode.Overload,
            [CliArg("boss", "道中を飛ばし、ボスから始める。再挑戦と次のステージでも飛ばす")] bool boss = false)
        {
            if (!EditorApplication.isPlaying)
            {
                cmd.Log.Error("再生していない。先に unity command editor.playmode start を実行する。");
                return ExitCode.Failed;
            }

            if (stage is < 1 or > StageCount)
            {
                cmd.Log.Error($"ステージは1から{StageCount}にする: {stage}");
                return ExitCode.InvalidUsage;
            }

            SeparateRecords();
            SceneManager.sceneLoaded -= SkipToBoss;
            if (boss)
            {
                SceneManager.sceneLoaded += SkipToBoss;
            }

            StageChoice.ChosenMode = mode;
            StageChoice.Index = stage - 1;
            RunLog.Begin();
            Time.timeScale = 1;
            SceneManager.LoadScene("Game");
            cmd.Result.Write(new { mode = mode.ToString(), stage, boss });
            return ExitCode.Success;
        }

        // 本物の記録に触れず、試している間はどのステージも選べるようにする
        private static void SeparateRecords()
        {
            if (RecordStore.Key == TrialKey)
            {
                return;
            }

            PlayerPrefs.DeleteKey(TrialKey);
            RecordStore.Key = TrialKey;
            foreach (var mode in new[] { GameMode.Normal, GameMode.Operator, GameMode.Overload })
            {
                for (var i = 0; i < StageCount; i++)
                {
                    RecordStore.Records.MarkCleared(mode, i);
                }
            }

            EditorApplication.playModeStateChanged += End;
        }

        private static void SkipToBoss(Scene scene, LoadSceneMode load)
        {
            if (!StageChoice.IsTutorial && Object.FindAnyObjectByType<EnemySpawner>() is { } spawner)
            {
                spawner.SkipToBoss();
            }
        }

        private static void End(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.EnteredEditMode)
            {
                EditorApplication.playModeStateChanged -= End;
                SceneManager.sceneLoaded -= SkipToBoss;
                PlayerPrefs.DeleteKey(TrialKey);
                RecordStore.Key = null;
            }
        }
    }
}
