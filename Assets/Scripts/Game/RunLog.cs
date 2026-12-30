using System.Collections.Generic;
using Morshoot.Core;
using Unity.Scripting.LifecycleManagement;

namespace Morshoot.Game
{
    /// <summary>ステージ選択から始めた、今回の通しプレイの得点。続けて遊ぶ間、シーンをまたいで残す。保存はしない。</summary>
    [AutoStaticsCleanup]
    public static partial class RunLog
    {
        private static Dictionary<int, ScoreEntry> _entries;

        private static Dictionary<int, ScoreEntry> Entries => _entries ??= new Dictionary<int, ScoreEntry>();

        /// <summary>新しい通しプレイを始める。</summary>
        public static void Begin()
        {
            Entries.Clear();
        }

        /// <summary>クリアして決まった得点。まだなら null。stage は STAGE 1 を0とする。</summary>
        public static ScoreEntry? Of(int stage)
        {
            return Entries.TryGetValue(stage, out var entry) ? entry : null;
        }

        public static void Record(int stage, ScoreEntry entry)
        {
            Entries[stage] = entry;
        }

        /// <summary>再挑戦では、前の結果を消して数え直す。</summary>
        public static void Forget(int stage)
        {
            Entries.Remove(stage);
        }
    }
}
