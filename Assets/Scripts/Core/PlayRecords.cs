using System.Collections.Generic;

namespace Morshoot.Core
{
    /// <summary>スコア表の1行</summary>
    public readonly struct ScoreEntry
    {
        public ScoreEntry(long points, bool isCleared, bool isPerfect = false)
        {
            Points = points;
            IsCleared = isCleared;
            IsPerfect = isPerfect;
        }

        public long Points { get; }

        /// <summary>クリアした挑戦なら true</summary>
        public bool IsCleared { get; }

        /// <summary>理論値を獲得した挑戦なら true</summary>
        public bool IsPerfect { get; }
    }

    /// <summary>
    /// モードとステージごとの、クリアとスコア表。ステージの解禁もここで決める。stage は STAGE 1 を0とする。
    /// 仕様: docs/core/04-stage-and-progression.md
    /// </summary>
    public sealed class PlayRecords
    {
        /// <summary>スコア表に残す数</summary>
        public const int TableSize = 5;

        // OPERATOR でここ(STAGE 10)をクリアすると、OVERLOAD が選べる
        private const int OverloadKey = 9;

        private readonly HashSet<(GameMode Mode, int Stage)> _cleared = new();
        private readonly Dictionary<(GameMode Mode, int Stage), List<ScoreEntry>> _scores = new();

        /// <summary>クリアしたか、スコアが残っているステージ</summary>
        public IEnumerable<(GameMode Mode, int Stage)> Played
        {
            get
            {
                var played = new HashSet<(GameMode Mode, int Stage)>(_cleared);
                played.UnionWith(_scores.Keys);
                return played;
            }
        }

        public bool IsCleared(GameMode mode, int stage)
        {
            return _cleared.Contains((mode, stage));
        }

        /// <summary>選べるモードなら true</summary>
        public bool IsOpen(GameMode mode)
        {
            return mode != GameMode.Overload || IsCleared(GameMode.Operator, OverloadKey);
        }

        /// <summary>選べるステージなら true</summary>
        public bool IsOpen(GameMode mode, int stage)
        {
            return mode == GameMode.Learn || (stage == 0 ? IsOpen(mode) : IsCleared(mode, stage - 1));
        }

        /// <summary>得点の高い順に並んだスコア表。記録がなければ空</summary>
        public IReadOnlyList<ScoreEntry> Scores(GameMode mode, int stage)
        {
            return _scores.TryGetValue((mode, stage), out var table) ? table : new List<ScoreEntry>();
        }

        /// <summary>結果が決まった挑戦を1つ加える。</summary>
        public void Add(GameMode mode, int stage, ScoreEntry entry)
        {
            if (entry.IsCleared)
            {
                MarkCleared(mode, stage);
            }

            if (entry.Points <= 0)
            {
                return;
            }

            if (!_scores.TryGetValue((mode, stage), out var table))
            {
                _scores[(mode, stage)] = table = new List<ScoreEntry>();
            }

            // 同じ得点なら、先に出した記録を上に残す
            var rank = table.FindIndex(other => other.Points < entry.Points);
            table.Insert(rank < 0 ? table.Count : rank, entry);
            if (table.Count > TableSize)
            {
                table.RemoveAt(TableSize);
            }
        }

        /// <summary>スコア表に残っていなくても、クリアしたことを覚える。</summary>
        public void MarkCleared(GameMode mode, int stage)
        {
            _cleared.Add((mode, stage));
        }
    }
}
