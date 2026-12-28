using System;
using System.Linq;
using Morshoot.Game;
using Unity.Pipeline.Commands;
using UnityEditor;

namespace Morshoot.EditorTools
{
    /// <summary>調整する数値を、再生中に変える Unity CLI のコマンド。使い方: docs/core/06-development.md</summary>
    internal static class TuneCommands
    {
        private const string Group = "tune";
        private const string AssetPath = "Assets/Settings/GameTuning.asset";

        [CliGroupCommand(Group, "ゲームの調整値を一覧にする。saved は、まだ保存していない値だけに付く。", Effect = CommandEffect.ReadOnly)]
        internal static ExitCode Get(CommandContext cmd, [CliArg("name", "数値の名前。省くとすべて")] string name = null)
        {
            return Run(cmd, store =>
            {
                foreach (var each in name == null ? store.Names : new[] { name })
                {
                    WriteEntry(cmd, store, each);
                }
            });
        }

        [CliGroupCommand(Group, "調整値を変える。再生中のゲームにすぐ効く。ファイルには書かない。", Effect = CommandEffect.Idempotent)]
        internal static ExitCode Set(
            CommandContext cmd,
            [CliArg("name", "数値の名前", Required = true)] string name,
            [CliArg("value", "新しい値", Required = true)] string value)
        {
            return Run(cmd, store =>
            {
                store.Set(name, value);
                WriteEntry(cmd, store, name);
            });
        }

        [CliGroupCommand(Group, "気に入った値をファイルに保存する。name か all のどちらかを指定する。", Effect = CommandEffect.Destructive)]
        internal static ExitCode Save(
            CommandContext cmd,
            [CliArg("name", "保存する数値の名前")] string name = null,
            [CliArg("all", "すべての値を保存する")] bool all = false)
        {
            if (name == null != all)
            {
                cmd.Log.Error("保存する値を --name で1つ選ぶか、--all ですべてを選ぶ。");
                return ExitCode.InvalidUsage;
            }

            return Run(cmd, store =>
            {
                var names = all ? store.Names.ToArray() : new[] { name };
                store.Save(names);
                foreach (var each in names)
                {
                    WriteEntry(cmd, store, each);
                }
            });
        }

        [CliGroupCommand(Group, "調整値を、保存されている値に戻す。", Effect = CommandEffect.Destructive)]
        internal static ExitCode Reset(CommandContext cmd, [CliArg("name", "数値の名前。省くとすべて")] string name = null)
        {
            return Run(cmd, store =>
            {
                var names = name == null ? store.Names.ToArray() : new[] { name };
                store.Reset(names);
                foreach (var each in names)
                {
                    WriteEntry(cmd, store, each);
                }
            });
        }

        private static ExitCode Run(CommandContext cmd, Action<TuningStore> action)
        {
            var tuning = AssetDatabase.LoadAssetAtPath<GameTuning>(AssetPath);
            if (tuning == null)
            {
                cmd.Log.Error($"設定アセットがない: {AssetPath}");
                return ExitCode.NotFound;
            }

            try
            {
                action(new TuningStore(tuning));
                return ExitCode.Success;
            }
            catch (ArgumentException e)
            {
                cmd.Log.Error(e.Message);
                return ExitCode.InvalidUsage;
            }
        }

        private static void WriteEntry(CommandContext cmd, TuningStore store, string name)
        {
            var (value, saved) = (store.Get(name), store.GetSaved(name));
            cmd.Result.WriteRecord(new { name, value, saved = value == saved ? null : saved, about = store.Describe(name) });
        }
    }
}
