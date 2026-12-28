using Morshoot.Core;
using UnityEngine;

namespace Morshoot.Game
{
    /// <summary>文字の姿をした敵。上から下りてくる。</summary>
    public sealed class Enemy : MonoBehaviour
    {
        /// <summary>文字の中心から上下の端までの長さ</summary>
        public const float HalfHeight = 0.5f;

        private const float HalfWidth = 0.4f;

        [SerializeField] private GameTuning _tuning;
        [SerializeField] private LineRenderer _strokePrefab;
        [SerializeField] private CodeLabel _label;

        private EnemyMotion _motion;
        private float _age;

        public char Letter { get; private set; }

        public CodedTarget Target { get; private set; }

        /// <summary>文字の一部でもプレイ領域の高さに入っていれば true。狙えるのはこの間だけ。</summary>
        public bool IsInField
        {
            get
            {
                var y = transform.position.y;
                return y - HalfHeight <= _tuning.Field.yMax && y + HalfHeight >= _tuning.Field.yMin;
            }
        }

        /// <summary>自機の当たり判定の円に触れていれば true。撃破が確定した敵には触れない。</summary>
        public bool Touches(Vector2 center, float radius)
        {
            var offset = center - (Vector2)transform.position;
            var half = new Vector2(HalfWidth, HalfHeight);
            var nearest = Vector2.Max(-half, Vector2.Min(half, offset));
            return !Target.IsDefeated && (offset - nearest).sqrMagnitude <= radius * radius;
        }

        /// <summary>生成の直後に、1回だけ呼ぶ。</summary>
        public void Spawn(char letter, EnemyMotion motion)
        {
            if (!MorseCode.TryGet(letter, out var code))
            {
                throw new System.ArgumentOutOfRangeException(nameof(letter), letter, "符号表にない文字");
            }

            Letter = letter;
            _motion = motion;
            Target = new CodedTarget(code);
            foreach (var stroke in LineShapes.Letter(letter))
            {
                Instantiate(_strokePrefab, transform).SetShape(stroke);
            }

            _label.Show(Target);
        }

        /// <summary>最後の弾が着弾したとき、弾から呼ばれる。</summary>
        public void Shatter()
        {
            Destroy(gameObject);
        }

        private void Update()
        {
            var before = Sway();
            _age += Time.deltaTime;
            transform.position += new Vector3(Sway() - before, -_tuning.EnemySpeed * Time.deltaTime);

            // 撃破が確定した敵は、弾が届くまで残す
            if (!Target.IsDefeated && transform.position.y < _tuning.Field.yMin - 1)
            {
                Destroy(gameObject);
            }
        }

        /// <summary>出現した位置から左右にずれる距離</summary>
        private float Sway()
        {
            return _motion == EnemyMotion.Weave ? _tuning.WeaveWidth * Mathf.Sin(2 * Mathf.PI * _age / _tuning.WeavePeriod) : 0;
        }
    }
}
