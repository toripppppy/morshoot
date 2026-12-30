using Morshoot.Core;
using UnityEngine;

namespace Morshoot.Game
{
    /// <summary>文字の姿をした敵。上から下りてくる。</summary>
    public sealed class Enemy : MonoBehaviour
    {
        /// <summary>文字の中心から上下の端までの長さ</summary>
        public const float HalfHeight = 0.5f;

        /// <summary>隣の文字の符号とつながって見えないよう、隊列の間隔より狭くする。区切りは、符号の中の隙間より広く取る。</summary>
        private const float FormationCodeWidth = StageScript.FormationSpacing - 0.28f;

        private const float HalfWidth = 0.4f;

        [SerializeField] private GameTuning _tuning;
        [SerializeField] private LineRenderer _strokePrefab;
        [SerializeField] private CodeLabel _label;

        private EnemyMotion _motion;
        private EnemyShots _shots;
        private Boss _boss;
        private StagePace _pace;
        private Entrance _entrance;
        private bool _isEntering;
        private float _age;
        private float _stayed;
        private float _sinceShot;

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

        /// <summary>いま狙えるなら true。ボスの文字は、順番が来るまで狙えない。</summary>
        public bool IsTargetable => IsInField && (_boss == null || _boss.OpenPart == this);

        /// <summary>自機の当たり判定の円に触れていれば true。撃破が確定した敵には触れない。</summary>
        public bool Touches(Vector2 center, float radius)
        {
            var offset = center - (Vector2)transform.position;
            var half = new Vector2(HalfWidth, HalfHeight);
            var nearest = Vector2.Max(-half, Vector2.Min(half, offset));
            return !Target.IsDefeated && (offset - nearest).sqrMagnitude <= radius * radius;
        }

        /// <summary>生成の直後に、1回だけ呼ぶ。</summary>
        public void Spawn(char letter, EnemyMotion motion, EnemyShots shots, ScoreKeeper score, bool isInFormation, StagePace pace)
        {
            _pace = pace;
            _motion = motion;
            _shots = shots;
            Show(letter, score, isInFormation);
        }

        /// <summary>枠の上に出した直後に呼ぶ。文字の全体が見える位置まで、一瞬で飛び込む。</summary>
        public void Enter()
        {
            _isEntering = true;
        }

        /// <summary>生成の直後に、Spawn の代わりに1回だけ呼ぶ。自分では動かず、ボスに付いて動く。</summary>
        public void SpawnAsPart(char letter, Boss boss, ScoreKeeper score)
        {
            _boss = boss;
            Show(letter, score, true);
        }

        private void Show(char letter, ScoreKeeper score, bool isInFormation)
        {
            if (!MorseCode.TryGet(letter, out var code))
            {
                throw new System.ArgumentOutOfRangeException(nameof(letter), letter, "符号表にない文字");
            }

            Letter = letter;
            Target = new CodedTarget(code);
            foreach (var stroke in LineShapes.Letter(letter))
            {
                Instantiate(_strokePrefab, transform).SetShape(stroke);
            }

            _label.Show(Target, () => score.HidesCode(Target), _tuning, isInFormation ? FormationCodeWidth : float.PositiveInfinity);
        }

        /// <summary>最後の弾が着弾したとき、弾から呼ばれる。</summary>
        public void Shatter()
        {
            if (_tuning.ShatterTime > 0)
            {
                var effect = new GameObject("Defeat Effect").AddComponent<DefeatEffect>();
                effect.transform.position = transform.position;
                _label.ShowAll();
                effect.Play(Letter, _strokePrefab, _label.transform, _tuning);
            }

            Destroy(gameObject);
        }

        private void Update()
        {
            if (_boss != null)
            {
                return;
            }

            if (_motion == EnemyMotion.Shooter && transform.position.y <= _tuning.ShooterStop && _stayed < _tuning.ShooterStay)
            {
                StayAndShoot();
                return;
            }

            var before = Sway();
            _age += Time.deltaTime;
            var speed = _tuning.EnemySpeed * _pace.EnemySpeed;
            var fall = speed * Time.deltaTime;
            if (_isEntering)
            {
                fall += _entrance.Advance(_tuning, speed, Time.deltaTime);
            }

            transform.position += new Vector3(Sway() - before, -fall);

            // 撃破が確定した敵は、弾が届くまで残す
            if (!Target.IsDefeated && transform.position.y < _tuning.Field.yMin - 1)
            {
                Destroy(gameObject);
            }
        }

        private void StayAndShoot()
        {
            _stayed += Time.deltaTime;
            _sinceShot += Time.deltaTime;

            // 撃破が確定した敵は、弾が届くまで残るが、もう撃たない
            var interval = _tuning.ShotInterval * _pace.ShotInterval;
            if (_sinceShot >= interval && !Target.IsDefeated)
            {
                _sinceShot -= interval;
                _shots.Fire(transform.position);
            }
        }

        /// <summary>出現した位置から左右にずれる距離</summary>
        private float Sway()
        {
            return _motion == EnemyMotion.Weave ? _tuning.WeaveWidth * Mathf.Sin(2 * Mathf.PI * _age / _tuning.WeavePeriod) : 0;
        }
    }
}
