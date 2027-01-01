using UnityEngine;

namespace Morshoot.Game
{
    /// <summary>
    /// 長い単語のボスが現れるとき、プレイ領域を左右へ滑らかに広げる。一度広げたら、シーンが変わるまで保つ。
    /// 枠や自機などは、毎フレーム GameTuning.Field を読んで付いてくる。仕様: docs/core/03-enemies-and-boss.md「段階の変化」
    /// </summary>
    public sealed class FieldWidening : MonoBehaviour
    {
        [SerializeField] private GameTuning _tuning;

        private float _from;
        private float _to;
        private float _age;

        private void OnEnable()
        {
            _tuning.Widening = 0;
        }

        private void OnDisable()
        {
            // 設定アセットはシーンをまたいで残るため、次の挑戦に持ち越さない
            _tuning.Widening = 0;
        }

        private void Update()
        {
            if (_tuning.Widening != _to)
            {
                _age += Time.deltaTime;
                _tuning.Widening = Mathf.SmoothStep(_from, _to, _age / _tuning.BossChangeTime);
            }
        }

        /// <summary>もとの幅より extra だけ広くなるまで、文字が組み変わるのと同じ時間をかけて広げる。もう広ければ何もしない。</summary>
        public void Widen(float extra)
        {
            if (extra > _to)
            {
                (_from, _to, _age) = (_tuning.Widening, extra, 0);
            }
        }
    }
}
