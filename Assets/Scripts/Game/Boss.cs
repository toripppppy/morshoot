using Morshoot.Core;
using UnityEngine;

namespace Morshoot.Game
{
    /// <summary>
    /// 単語レベルの敵のうち、上部で止まって揺れ、弾を撃つもの。文字は WordEnemy が持つ。
    /// 仕様: docs/core/03-enemies-and-boss.md
    /// </summary>
    public sealed class Boss : MonoBehaviour
    {
        private GameTuning _tuning;
        private EnemyShots _shots;
        private WordEnemy _word;
        private StagePace _pace;
        private Entrance _entrance;
        private float _swayTime;
        private float _sinceShot;

        /// <summary>いま狙える部位。残っている文字のうち一番左。すべて撃破が確定していれば null</summary>
        public Enemy OpenPart => _word.OpenPart;

        /// <summary>残りが少なくなり、弾の間隔が短くなっていれば true</summary>
        public bool IsAngry => _word.StandingCount <= _tuning.BossAngryParts;

        /// <summary>生成の直後に、1回だけ呼ぶ。</summary>
        public void Begin(GameTuning tuning, EnemyShots shots, WordEnemy word, StagePace pace)
        {
            _pace = pace;
            _tuning = tuning;
            _shots = shots;
            _word = word;
        }

        /// <summary>左右に揺れる距離。長い単語では、端の文字がプレイ領域からはみ出さない幅まで抑える。</summary>
        public static float SwayWidth(int letters, GameTuning tuning)
        {
            var reach = StageScript.FormationOffset(letters - 1, letters) + Enemy.HalfHeight;
            return Mathf.Clamp(tuning.Field.xMax - reach, 0, tuning.BossSwayWidth);
        }

        private void Update()
        {
            if (transform.position.y > _tuning.BossStop)
            {
                var speed = _tuning.EnemySpeed * _pace.EnemySpeed;
                var y = transform.position.y - (speed * Time.deltaTime) - _entrance.Advance(_tuning, speed, Time.deltaTime);
                transform.position = new Vector3(transform.position.x, Mathf.Max(y, _tuning.BossStop));
                return;
            }

            _swayTime += Time.deltaTime;
            var x = SwayWidth(_word.Parts.Count, _tuning) * Mathf.Sin(2 * Mathf.PI * _swayTime / _tuning.BossSwayPeriod);
            transform.position = new Vector3(x, transform.position.y);
            Shoot();
        }

        private void Shoot()
        {
            _sinceShot += Time.deltaTime;
            var open = OpenPart;
            var interval = (IsAngry ? _tuning.BossAngryShotInterval : _tuning.BossShotInterval) * _pace.ShotInterval;
            if (open != null && _sinceShot >= interval)
            {
                _sinceShot = 0;
                _shots.Fire(open.transform.position);
            }
        }
    }
}
