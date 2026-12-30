using System;
using System.Linq;
using Morshoot.Core;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Morshoot.Game
{
    /// <summary>解禁とスコア表を PlayerPrefs に保存する。仕様: docs/core/06-development.md</summary>
    [AutoStaticsCleanup]
    public static partial class RecordStore
    {
        /// <summary>遊んだ記録の保存先</summary>
        public const string DefaultKey = "Records";

        // 形式を変えたら上げる
        private const int Version = 1;

        private static string _key;
        private static PlayRecords _records;

        /// <summary>保存先の名前。テストでは差し替えて、遊んだ記録に触れない。</summary>
        public static string Key
        {
            get => _key ?? DefaultKey;
            set
            {
                _key = value;
                _records = null;
            }
        }

        public static PlayRecords Records => _records ??= Read(PlayerPrefs.GetString(Key));

        /// <summary>結果が決まった挑戦を加え、すぐに保存する。</summary>
        public static void Add(GameMode mode, int stage, ScoreEntry entry)
        {
            Records.Add(mode, stage, entry);
            PlayerPrefs.SetString(Key, Write(Records));
            PlayerPrefs.Save();
        }

        private static string Write(PlayRecords records)
        {
            var stages = records.Played.Select(played => new SavedStage
            {
                mode = played.Mode.ToString(),
                stage = played.Stage + 1,
                isCleared = records.IsCleared(played.Mode, played.Stage),
                scores = records.Scores(played.Mode, played.Stage).Select(entry => new SavedScore { points = entry.Points, isCleared = entry.IsCleared }).ToArray(),
            });
            return JsonUtility.ToJson(new SavedRecords { version = Version, stages = stages.ToArray() });
        }

        // 読めない内容は捨て、最初の状態から始める
        private static PlayRecords Read(string json)
        {
            var records = new PlayRecords();
            foreach (var saved in Parse(json))
            {
                if (!Enum.TryParse<GameMode>(saved.mode, out var mode) || !Enum.IsDefined(typeof(GameMode), mode) || saved.stage < 1)
                {
                    continue;
                }

                if (saved.isCleared)
                {
                    records.MarkCleared(mode, saved.stage - 1);
                }

                foreach (var score in saved.scores ?? Array.Empty<SavedScore>())
                {
                    records.Add(mode, saved.stage - 1, new ScoreEntry(score.points, score.isCleared));
                }
            }

            return records;
        }

        private static SavedStage[] Parse(string json)
        {
            try
            {
                var saved = JsonUtility.FromJson<SavedRecords>(json);
                return saved is { version: Version, stages: not null } ? saved.stages : Array.Empty<SavedStage>();
            }
            catch (ArgumentException)
            {
                return Array.Empty<SavedStage>();
            }
        }

        [Serializable]
        private sealed class SavedRecords
        {
            public int version;
            public SavedStage[] stages;
        }

        [Serializable]
        private sealed class SavedStage
        {
            public string mode;

            // STAGE 1 を1とする
            public int stage;
            public bool isCleared;
            public SavedScore[] scores;
        }

        [Serializable]
        private sealed class SavedScore
        {
            public long points;
            public bool isCleared;
        }
    }
}
