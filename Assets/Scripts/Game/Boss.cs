using System.Collections.Generic;
using System.Linq;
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
        private float _swayTime;
        private float _sinceShot;

        /// <summary>いま狙える部位。残っている文字のうち一番左。すべて撃破が確定していれば null</summary>
        public Enemy OpenPart => _parts.FirstOrDefault(part => part != null && !part.Target.IsDefeated);

        /// <summary>残りが少なくなり、弾の間隔が短くなっていれば true</summary>
        public bool IsAngry => _parts.Count(part => part != null && !part.Target.IsDefeated) <= _tuning.BossAngryParts;

        /// <summary>生成の直後に、1回だけ呼ぶ。部位は左から順に渡す。</summary>
        public void Begin(GameTuning tuning, EnemyShots shots, IReadOnlyList<Enemy> parts)
        {
            _tuning = tuning;
            _shots = shots;
            _parts = parts;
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
                var y = transform.position.y - (_tuning.EnemySpeed * Time.deltaTime);
                transform.position = new Vector3(transform.position.x, Mathf.Max(y, _tuning.BossStop));
                return;
            }

            _swayTime += Time.deltaTime;
            var x = _tuning.BossSwayWidth * Mathf.Sin(2 * Mathf.PI * _swayTime / _tuning.BossSwayPeriod);
            transform.position = new Vector3(x, transform.position.y);
            Shoot();
        }

        private void Shoot()
        {
            _sinceShot += Time.deltaTime;
            var open = OpenPart;
            if (open != null && _sinceShot >= (IsAngry ? _tuning.BossAngryShotInterval : _tuning.BossShotInterval))
            {
                _sinceShot = 0;
                _shots.Fire(open.transform.position);
            }
        }
    }
}
