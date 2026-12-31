using UnityEngine;

namespace Morshoot.Game
{
    /// <summary>敵の弾。打ち落とせず、避けるもの。文字や符号と見間違えないよう、ひし形で描く。</summary>
    [RequireComponent(typeof(LineRenderer))]
    public sealed class EnemyShot : MonoBehaviour
    {
        [SerializeField] private GameTuning _tuning;

        private Vector2 _direction;
        private float _speedRate;
        private float _weave;
        private float _period;
        private float _age;

        // うねりを除いた位置
        private Vector2 _center;

        /// <summary>生成の直後に、1回だけ呼ぶ。向きが定まらないときは下へ飛ぶ。weave は左右にうねる幅、period は1往復する時間(秒)</summary>
        public void Launch(Vector2 direction, float speedRate, float weave = 0, float period = 1)
        {
            _weave = weave;
            _period = period;
            _center = transform.position;
            _speedRate = speedRate;
            _direction = direction == Vector2.zero ? Vector2.down : direction.normalized;
            GetComponent<LineRenderer>().SetShape(LineShapes.Diamond());
            transform.localScale = Vector3.one * (2 * _tuning.ShotRadius);
        }

        /// <summary>自機の当たり判定の円に触れていれば true</summary>
        public bool Touches(Vector2 center, float radius)
        {
            var reach = radius + _tuning.ShotRadius;
            return (center - (Vector2)transform.position).sqrMagnitude <= reach * reach;
        }

        /// <summary>いまから seconds 秒後にいる位置</summary>
        public Vector2 PositionAfter(float seconds)
        {
            var sway = _weave * Mathf.Sin(2 * Mathf.PI * (_age + seconds) / _period);
            return _center + (_direction * (_tuning.ShotSpeed * _speedRate * seconds)) + (Vector2.Perpendicular(_direction) * sway);
        }

        private void Update()
        {
            _center += _direction * (_tuning.ShotSpeed * _speedRate * Time.deltaTime);
            _age += Time.deltaTime;
            transform.position = PositionAfter(0);
            if (!_tuning.Field.Contains(transform.position))
            {
                Destroy(gameObject);
            }
        }
    }
}
