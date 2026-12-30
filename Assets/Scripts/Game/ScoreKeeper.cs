using Morshoot.Core;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Morshoot.Game
{
    /// <summary>撃った結果から、得点とコンボ、打鍵の正確さ、文字ごとの慣れを数える。</summary>
    [AutoStaticsCleanup]
    public sealed partial class ScoreKeeper : MonoBehaviour
    {
        private static LetterStudy _carried;

        [SerializeField] private GameTuning _tuning;
        [SerializeField] private PlayerGun _gun;
        [SerializeField] private EnemySpawner _spawner;

        private LetterStudy _study;

        public Score Score { get; } = new();

        public KeyingRecord Keying { get; } = new();

        /// <summary>次に倒したときの倍率</summary>
        public int Multiplier => Score.Multiplier(_tuning.ScoreRules);

        /// <summary>慣れた文字なら true</summary>
        public bool IsMastered(char letter)
        {
            return _study.IsMastered(letter, _tuning.DefeatsToMaster);
        }

        /// <summary>標的の符号の表示を消すなら true</summary>
        public bool HidesCode(CodedTarget target)
        {
            return StageChoice.Mode switch
            {
                GameMode.Learn => false,
                GameMode.Operator => true,
                _ => _study.HidesCode(target, _tuning.DefeatsToMaster),
            };
        }

        /// <summary>ゲームのシーンを離れる直前に呼び、文字の慣れを次の挑戦へ引き継ぐ。ほかは引き継がない。</summary>
        public void CarryOverStudy()
        {
            // ほかのモードや練習で倒した数は数えず、それまでの慣れを残す
            if (StageChoice.Mode == GameMode.Normal)
            {
                _carried = _study;
            }
        }

        private void Awake()
        {
            if (StageChoice.Mode != GameMode.Normal)
            {
                _study = new LetterStudy();
                return;
            }

            _study = _carried ?? new LetterStudy();
            _carried = null;
        }

        private void OnEnable()
        {
            _gun.Fired += OnFired;
        }

        private void OnDisable()
        {
            _gun.Fired -= OnFired;
        }

        private void OnFired(Shot shot)
        {
            // 慣れを数える前に見る。表示を消すきっかけになった撃破では、まだ符号が見えていたため
            var fromMemory = shot.Target != null && HidesCode(shot.Target);
            var multiplier = Multiplier;
            var defeated = shot.Result == StrikeResult.Defeated ? _spawner.EnemyOf(shot.Target) : null;
            var wall = defeated == null ? null : defeated.Wall;
            var points = Score.Record(shot, _tuning.ScoreRules, fromMemory, wall != null);
            if (wall != null)
            {
                wall.Points = points;
            }

            if (defeated != null && defeated.Word is { OpenPart: null, Bonus: null } word)
            {
                word.Bonus = Score.AddWordBonus(word.Strokes, multiplier, _tuning.ScoreRules);
            }

            Keying.Record(shot);
            _study.Record(shot);
        }
    }
}
