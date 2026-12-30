using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Morshoot.Core;
using Morshoot.Game;
using Unity.Pipeline.Commands;
using UnityEditor;
using Object = UnityEngine.Object;

namespace Morshoot.EditorTools
{
    /// <summary>符号を自動で打つ Unity CLI のコマンド。使い方: docs/core/06-development.md</summary>
    internal static class MorseCommands
    {
        private const string Group = "morse";

        [CliGroupCommand(Group, "再生中のゲームで、文字列の符号を自動で打つ。打ち終わると、発射された弾を報告する。", Effect = CommandEffect.Additive)]
        internal static async Task<ExitCode> Play(
            CommandContext cmd,
            [CliArg("text", "打つ文字。空白は単語の区切り", Required = true)] string text,
            [CliArg("unit", "短点の長さ(秒)。省くと、長短の境界の半分")] double? unit = null,
            [CliArg("jitter", "長さのばらつき。0.2 なら ±20%")] double jitter = 0,
            [CliArg("mistakes", "1打ごとに長短を打ち間違える確率。0〜1")] double mistakes = 0,
            [CliArg("seed", "乱数の種。同じ値なら同じ打ち方になる")] int seed = 0)
        {
            var gun = EditorApplication.isPlaying ? Object.FindAnyObjectByType<PlayerGun>() : null;
            if (gun == null)
            {
                cmd.Log.Error("自機のあるシーンを再生していない。先に unity command editor.playmode start を実行する。");
                return ExitCode.Failed;
            }

            MorseScore score;
            try
            {
                score = new MorseScore(text, unit ?? gun.DashThreshold / 2, jitter, mistakes, seed);
            }
            catch (ArgumentException e)
            {
                cmd.Log.Error(e.Message);
                return ExitCode.InvalidUsage;
            }

            using var performer = new MorsePerformer(score, gun);
            while (!performer.IsFinished)
            {
                cmd.CancellationToken.ThrowIfCancellationRequested();
                if (!EditorApplication.isPlaying || gun == null)
                {
                    cmd.Log.Error("打ち終わる前に再生が止まった。");
                    return ExitCode.Failed;
                }

                await Task.Yield();
            }

            var shots = performer.Shots;
            cmd.Result.Write(new
            {
                text = score.Letters,
                played = string.Join(" ", score.Strokes.GroupBy(stroke => stroke.LetterIndex, stroke => stroke.Symbol).Select(Format)),
                fired = Format(shots.Select(shot => shot.Symbol)),
                asPlayed = shots.Select(shot => shot.Symbol).SequenceEqual(score.Strokes.Select(stroke => stroke.Symbol)),
                hit = shots.Count(shot => shot.Result is StrikeResult.Hit or StrikeResult.Defeated),
                defeated = shots.Count(shot => shot.Result == StrikeResult.Defeated),
                rejected = shots.Count(shot => shot.Result == StrikeResult.Rejected),
                noTarget = shots.Count(shot => shot.Result == null),
            });
            return ExitCode.Success;
        }

        private static string Format(IEnumerable<MorseSymbol> symbols)
        {
            return string.Concat(symbols.Select(symbol => symbol == MorseSymbol.Dot ? '.' : '-'));
        }
    }
}
