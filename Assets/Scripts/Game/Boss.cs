using System.Collections.Generic;
using System.Linq;
using Morshoot.Core;
using UnityEngine;

namespace Morshoot.Game
{
    /// <summary>
    /// 横に並んだ文字のボス。文字は部位として子に持ち、一緒に動かす。左から順に壊す。
    /// 仕様: docs/core/03-enemies-and-boss.md
    /// </summary>
    public sealed class Boss : MonoBehaviour
    {
        private GameTuning _tuning;
        private EnemyShots _shots;
        private IReadOnlyList<Enemy> _parts;
        private StagePace _pace;
        private Entrance _entrance;
        private float _swayTime;
        private float _sinceShot;

        /// <summary>いま狙える部位。残っている文字のうち一番左。すべて撃破が確定していれば null</summary>
        public Enemy OpenPart => _parts.FirstOrDefault(part => part != null && !part.Target.IsDefeated);

        /// <summary>残りが少なくなり、弾の間隔が短くなっていれば true</summary>
        public bool IsAngry => _parts.Count(part => part != null && !part.Target.IsDefeated) <= _tuning.BossAngryParts;

        /// <summary>生成の直後に、1回だけ呼ぶ。部位は左から順に渡す。</summary>
        public void Begin(GameTuning tuning, EnemyShots shots, IReadOnlyList<Enemy> parts, StagePace pace)
        {
            _pace = pace;
            _tuning = tuning;
            _shots = shots;
            _parts = parts;
        }

        /// <summary>左右に揺れる距離。長い単語では、端の文字がプレイ領域からはみ出さない幅まで抑える。</summary>
        public static float SwayWidth(int letters, GameTuning tuning)
        {
            var reach = StageScript.FormationOffset(letters - 1, letters) + Enemy.HalfHeight;
            return Mathf.Clamp(tuning.Field.xMax - reach, 0, tuning.BossSwayWidth);
        }

        private void Update()
        {
            if (_parts.All(part => part == null))
            {
                Destroy(gameObject);
                return;
            }

            if (transform.position.y > _tuning.BossStop)
            {
                var speed = _tuning.EnemySpeed * _pace.EnemySpeed;
                var y = transform.position.y - (speed * Time.deltaTime) - _entrance.Advance(_tuning, speed, Time.deltaTime);
                transform.position = new Vector3(transform.position.x, Mathf.Max(y, _tuning.BossStop));
                return;
            }

            _swayTime += Time.deltaTime;
            var x = SwayWidth(_parts.Count, _tuning) * Mathf.Sin(2 * Mathf.PI * _swayTime / _tuning.BossSwayPeriod);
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
