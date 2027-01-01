using Morshoot.Core;
using UnityEngine;

namespace Morshoot.Game
{
    /// <summary>文字の姿をした敵。上から下りてくる。単語レベルの敵の部品にもなる。</summary>
    public sealed class Enemy : MonoBehaviour
    {
        /// <summary>文字の中心から上下の端までの長さ</summary>
        public const float HalfHeight = 0.5f;

        /// <summary>隣の文字の符号とつながって見えないよう、符号の間に空ける幅。符号の中の隙間より広く取る。</summary>
        public const float CodeSeparation = 0.28f;

        private const float HalfWidth = 0.4f;

        [SerializeField] private GameTuning _tuning;
        [SerializeField] private LineRenderer _strokePrefab;
        [SerializeField] private CodeLabel _label;

        private EnemyMotion _motion;
        private EnemyShots _shots;
        private WordEnemy _word;
        private Wall _wall;
        private StagePace _pace;
        private Entrance _entrance;
        private bool _isEntering;
        private float _fallRate = 1;
        private float _harmlessUntil;
        private float _age;
        private float _stayed;
        private float _sinceShot;
        private int _volleys;

        // 縮み始めたときの線と、もとの太さ
        private SizedLines _lines;
        private float _shrinkAge;

        public char Letter { get; private set; }

        public CodedTarget Target { get; private set; }

        /// <summary>文字の一部でもプレイ領域の高さに入っていれば true。狙えるのはこの間だけ。</summary>
        public bool IsInField
        {
            get
            {
                var y = transform.position.y;
                var half = _wall == null ? HalfHeight : Wall.HalfHeight;
                return y - half <= _tuning.Field.yMax && y + half >= _tuning.Field.yMin;
            }
        }

        /// <summary>いま狙えるなら true。ボスの文字は、順番が来るまで狙えない。</summary>
        public bool IsTargetable => IsInField && (_word == null || _word.IsOpen(this));

        /// <summary>この文字が部品になっている単語。文字レベルの敵なら null</summary>
        public WordEnemy Word => _word;

        /// <summary>壁なら、その白いブロック。壁でなければ null</summary>
        public Wall Wall => _wall;

        /// <summary>ボスが出したものなら true。倒した数と得点には入れない。</summary>
        public bool IsSummoned { get; private set; }

        /// <summary>道中での撃ち方。null なら、射手は自機へ1発ずつ撃ち、ほかは撃たない</summary>
        public BossAttack Attack { get; set; }

        /// <summary>倒したときに入った得点。ボスが出したものなら0</summary>
        public long Points { get; set; }

        /// <summary>倒したときに掛かった倍率</summary>
        public int Multiplier { get; set; } = 1;

        /// <summary>壁でない敵に、最後の弾が着いたときに知らせる。</summary>
        public event System.Action Shattered;

        /// <summary>最後の弾が着いていれば true。単語の部品なら、縮んで残っている</summary>
        public bool IsFallen { get; private set; }

        /// <summary>自機の当たり判定の円に触れていれば true。撃破が確定しても、最後の弾が着くまでは触れる。</summary>
        public bool Touches(Vector2 center, float radius)
        {
            if (Time.time < _harmlessUntil)
            {
                return false;
            }

            if (_wall != null)
            {
                return !IsFallen && _wall.Touches(center, radius);
            }

            if (_word != null && _word.IsChanging)
            {
                return false;
            }

            var offset = center - (Vector2)transform.position;
            var half = new Vector2(HalfWidth, HalfHeight);
            var nearest = Vector2.Max(-half, Vector2.Min(half, offset));
            return !IsFallen && (offset - nearest).sqrMagnitude <= radius * radius;
        }

        /// <summary>生成の直後に、1回だけ呼ぶ。隣に文字が並ぶなら、その間隔を spacing に渡す。</summary>
        public void Spawn(char letter, EnemyMotion motion, EnemyShots shots, ScoreKeeper score, float spacing, StagePace pace)
        {
            _pace = pace;
            _motion = motion;
            _shots = shots;
            Show(letter, score, spacing);
        }

        /// <summary>生成の直後に、ボスが出したことを記す。現れてすぐは、触れてもダメージを受けない。fallRate は、下りる速さの倍率</summary>
        public void MarkSummoned(float fallRate = 1)
        {
            IsSummoned = true;
            _fallRate = fallRate;
            _harmlessUntil = Time.time + _tuning.WallOpenTime;
        }

        /// <summary>ボスの段階が終わったとき、音を鳴らさずに崩す。</summary>
        public void Dismiss()
        {
            if (_wall != null)
            {
                _wall.Crumble(_tuning);
            }

            PlayEffect(null);
            Destroy(gameObject);
        }

        /// <summary>枠の上に出した直後に呼ぶ。文字の全体が見える位置まで、一瞬で飛び込む。</summary>
        public void Enter()
        {
            _isEntering = true;
        }

        /// <summary>生成の直後に、Spawn の代わりに1回だけ呼ぶ。自分では動かず、単語に付いて動く。</summary>
        public void SpawnAsPart(char letter, WordEnemy word, ScoreKeeper score)
        {
            _word = word;
            Show(letter, score, StageScript.FormationSpacing);
        }

        /// <summary>生成の直後に、Spawn の代わりに1回だけ呼ぶ。shape は「**W**___」のような壁の形</summary>
        public void SpawnAsWall(char letter, Wall wall, string shape, ScoreKeeper score, StagePace pace)
        {
            _pace = pace;
            _motion = EnemyMotion.Straight;
            Show(letter, score, StageScript.WallSpacing + CodeSeparation);
            foreach (Transform child in transform)
            {
                if (child != _label.transform)
                {
                    child.localScale = Vector3.one * Wall.LetterScale;
                }
            }

            _label.transform.localPosition = new Vector3(0, Wall.CodeHeight);
            _wall = wall;
            wall.Build(shape, _strokePrefab);
        }

        private void Show(char letter, ScoreKeeper score, float spacing)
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

            _label.Show(Target, () => score.HidesCode(Target), _tuning, spacing > 0 ? spacing - CodeSeparation : float.PositiveInfinity);
        }

        /// <summary>最後の弾が着弾したとき、弾から呼ばれる。</summary>
        public void Shatter()
        {
            if (IsFallen)
            {
                return;
            }

            IsFallen = true;
            if (_wall != null)
            {
                PlayEffect(null);
                _wall.Crumble(_tuning);
                SoundPlayer.Play(Sound.WallBreak);
                Destroy(gameObject);
            }
            else if (_word == null)
            {
                _label.ShowAll();
                PlayEffect(_label.transform);
                SoundPlayer.Play(Sound.LetterBreak);
                Shattered?.Invoke();
                Destroy(gameObject);
            }
            else
            {
                // 単語の部品は、すべて倒すまで縮んで残る
                _label.ShowAll();
                RememberLines();
                Shattered?.Invoke();
                _word.OnPartFallen();
            }
        }

        /// <summary>単語がまとめて散るときに、単語から呼ばれる。消すのは単語に任せる。</summary>
        public void Scatter()
        {
            PlayEffect(null);
        }

        private void PlayEffect(Transform code)
        {
            if (_tuning.ShatterTime > 0)
            {
                var effect = new GameObject("Defeat Effect").AddComponent<DefeatEffect>();
                effect.transform.position = transform.position;
                effect.transform.localScale = Vector3.one * (_wall == null ? 1 : Wall.LetterScale);
                effect.Play(Letter, _strokePrefab, code, _tuning);
            }
        }

        private void Update()
        {
            if (_word != null)
            {
                if (IsFallen)
                {
                    Shrink();
                }

                return;
            }

            if (_motion == EnemyMotion.Shooter && transform.position.y <= _tuning.ShooterStop && _stayed < _tuning.ShooterStay)
            {
                StayAndShoot();
                return;
            }

            var before = Sway(_motion, _age, _tuning);
            _age += Time.deltaTime;
            var speed = _tuning.EnemySpeed * _pace.EnemySpeed * _fallRate;
            var fall = speed * Time.deltaTime;
            if (_isEntering)
            {
                fall += _entrance.Advance(_tuning, speed, Time.deltaTime);
            }

            transform.position += new Vector3(Sway(_motion, _age, _tuning) - before, -fall);

            if (Attack != null && _motion != EnemyMotion.Shooter)
            {
                ShootFalling();
            }

            // 撃破が確定した敵は、弾が届くまで残す
            if (!Target.IsDefeated && transform.position.y < _tuning.Field.yMin - 1)
            {
                Destroy(gameObject);
            }
        }

        private void Shrink()
        {
            _shrinkAge += Time.deltaTime;
            Resize(Mathf.SmoothStep(1, _tuning.FallenScale, Mathf.InverseLerp(0, _tuning.ShrinkTime, _shrinkAge)));
        }

        /// <summary>単語が組み変わる間、文字の大きさを変える。0なら隠す。</summary>
        public void Regrow(float scale)
        {
            if (_lines == null)
            {
                RememberLines();
            }

            gameObject.SetActive(scale > 0);
            Resize(scale);
        }

        public void ShowCode(bool isShown)
        {
            _label.gameObject.SetActive(isShown);
        }

        private void RememberLines()
        {
            _lines = new SizedLines(this);
        }

        private void Resize(float scale)
        {
            transform.localScale = Vector3.one * scale;
            _lines.Resize(scale);
        }

        private void StayAndShoot()
        {
            _stayed += Time.deltaTime;
            _sinceShot += Time.deltaTime;

            // 撃破が確定した敵は、弾が届くまで残るが、もう撃たない
            var interval = Attack?.Interval ?? (_tuning.ShotInterval * _pace.ShotInterval);
            if (_sinceShot >= interval && !Target.IsDefeated)
            {
                _sinceShot -= interval;
                Shoot();
                _volleys++;
            }
        }

        /// <summary>下りながら撃つ。避けられない弾を撃たないよう、自機に近づいたらやめる。</summary>
        private void ShootFalling()
        {
            if (_age < _tuning.EnemyFirstShot + (_volleys * Attack.Interval))
            {
                return;
            }

            if (!Target.IsDefeated && _shots.ToPlayer(transform.position).magnitude >= _tuning.EnemyHoldDistance)
            {
                Shoot();
            }

            // 撃たなかった回も数え、離れたとたんにまとめて撃たないようにする
            _volleys++;
        }

        private void Shoot()
        {
            if (Attack?.Kind == BossAttackKind.Ring)
            {
                _shots.FireRing(transform.position, Attack.Amount, _volleys);
            }
            else
            {
                _shots.FireFan(transform.position, Attack?.Amount ?? 1, _tuning.BossFanAngle);
            }
        }

        /// <summary>下り始めてから age 秒後に、出現した位置から左右にずれる距離</summary>
        public static float Sway(EnemyMotion motion, float age, GameTuning tuning)
        {
            return motion == EnemyMotion.Weave ? tuning.WeaveWidth * Mathf.Sin(2 * Mathf.PI * age / tuning.WeavePeriod) : 0;
        }
    }
}
