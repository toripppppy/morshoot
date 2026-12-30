using UnityEngine;

namespace Morshoot.Game
{
    /// <summary>
    /// 枠の上から文字の全体が見える位置まで、一瞬で飛び込む動き。滑らかに普段の速さへ移る。
    /// 仕様: docs/core/03-enemies-and-boss.md「登場」
    /// </summary>
    public struct Entrance
    {
        private float _age;

        /// <summary>時間を進め、普段の速さで進む分に加えて、この間に下りる距離を返す。</summary>
        public float Advance(GameTuning tuning, float speed, float deltaTime)
        {
            var before = Extra(tuning, speed, _age);
            _age += deltaTime;
            return Extra(tuning, speed, _age) - before;
        }

        /// <summary>現れてから age 秒後までに、普段の速さより余分に下りた距離</summary>
        private static float Extra(GameTuning tuning, float speed, float age)
        {
            var total = Mathf.Max(0, tuning.EntranceDistance - (speed * tuning.EntranceTime));
            var left = 1 - Mathf.InverseLerp(0, tuning.EntranceTime, age);
            return total * (1 - (left * left));
        }
    }
}
