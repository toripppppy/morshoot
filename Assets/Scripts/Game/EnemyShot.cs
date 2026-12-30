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

        /// <summary>生成の直後に、1回だけ呼ぶ。向きが定まらないときは下へ飛ぶ。</summary>
        public void Launch(Vector2 direction, float speedRate)
        {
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

        private void Update()
        {
            transform.position += (Vector3)(_direction * (_tuning.ShotSpeed * _speedRate * Time.deltaTime));
            if (!_tuning.Field.Contains(transform.position))
            {
                Destroy(gameObject);
            }
        }
    }
}
