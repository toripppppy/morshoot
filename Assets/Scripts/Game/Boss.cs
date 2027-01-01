using System;
using System.Collections.Generic;
using System.Linq;
using Morshoot.Core;
using UnityEngine;

namespace Morshoot.Game
{
    /// <summary>
    /// 単語レベルの敵のうち、上部で止まって揺れ、弾を撃つもの。文字は WordEnemy が持つ。
    /// すべて倒すと、残った文字が輪になって回り、次の段階の単語へ組み変わる。
    /// 仕様: docs/core/03-enemies-and-boss.md
    /// </summary>
    public sealed class Boss : MonoBehaviour
    {
        /// <summary>次に打つ文字の印を出す、文字の中心からの高さ</summary>
        private const float PointerHeight = 0.85f;

        /// <summary>画面の下の印を出す、枠の下端からの高さ</summary>
        private const float GuideHeight = 0.2f;

        // 文字の一部に見えないよう、色を変える
        private static readonly Color _pointerColor = new(1, 0.85f, 0);

        private GameTuning _tuning;
        private EnemyShots _shots;
        private BossAttacks _attacks;
        private LineRenderer _pointer;

        // 自機から目を離さずに真下へ入れるよう、枠の下端に出す印
        private LineRenderer _guide;
        private WordEnemy _word;
        private StagePace _pace;
        private Entrance _entrance;
        private EnemySpawner _spawner;
        private IReadOnlyList<BossPhase> _phases;
        private float _swayTime;
        private float _circleTime;

        // 組み変わる途中の状態
        private float _changeAge;
        private float _changeFromX;
        private Vector3[] _from;
        private bool[] _isNew;

        /// <summary>次の段階へ組み変わり始めたときに知らせる。</summary>
        public event Action Changed;

        /// <summary>いまの段階。最初を0とする</summary>
        public int Phase { get; private set; }

        /// <summary>いま狙える部位。残っている文字のうち、次に打つ1つ。すべて撃破が確定しているか、組み変わる途中か、まだ撃ち始めていなければ null</summary>
        public Enemy OpenPart => _word.IsGuarded ? null : _word.OpenPart;

        /// <summary>残りが少なくなり、弾の間隔が短くなっていれば true</summary>
        public bool IsAngry => _word.StandingCount <= _tuning.BossAngryParts;

        /// <summary>生成の直後に、1回だけ呼ぶ。</summary>
        public void Begin(GameTuning tuning, EnemyShots shots, WordEnemy word, StagePace pace, IReadOnlyList<BossPhase> phases, EnemySpawner spawner)
        {
            _pace = pace;
            _tuning = tuning;
            _shots = shots;
            _word = word;
            _phases = phases;
            _spawner = spawner;
            word.HasNext = phases.Count > 1;
            word.Emptied += ChangePhase;
            word.Scattered += () => _attacks.Stop();
            _pointer = spawner.DrawLine(transform, LineShapes.Pointer());
            _pointer.name = "Pointer";
            _pointer.SetColor(_pointerColor);
            _guide = spawner.DrawLine(transform, LineShapes.Guide());
            _guide.name = "Guide";
            _guide.SetColor(_pointerColor);
            MakeRoom();
            BeginPhase();
        }

        /// <summary>左右に揺れる距離。長い単語では、端の文字がプレイ領域からはみ出さない幅まで抑える。</summary>
        public static float SwayWidth(int letters, GameTuning tuning)
        {
            var reach = StageScript.FormationOffset(letters - 1, letters) + Enemy.HalfHeight;
            return Mathf.Clamp(tuning.Field.xMax - reach, 0, tuning.BossSwayWidth);
        }

        /// <summary>もとのプレイ領域に収まらない長い単語のために、領域を広げる長さ。収まるなら0</summary>
        public static float Widening(int letters, GameTuning tuning)
        {
            var reach = StageScript.FormationOffset(letters - 1, letters) + Enemy.HalfHeight;
            var width = tuning.Field.width - tuning.Widening;
            return 2 * reach <= width ? 0 : (2 * (reach + tuning.BossWideSwayWidth)) - width;
        }

        private BossPhase Current => _phases[Phase];

        private void Update()
        {
            var isArriving = transform.position.y > _tuning.BossStop;
            if (isArriving)
            {
                var speed = _tuning.EnemySpeed * _pace.EnemySpeed;
                var y = transform.position.y - (speed * Time.deltaTime) - _entrance.Advance(_tuning, speed, Time.deltaTime);
                transform.position = new Vector3(transform.position.x, Mathf.Max(y, _tuning.BossStop));
            }

            if (_word.IsChanging)
            {
                Reform();
            }
            else if (!isArriving)
            {
                _swayTime += Time.deltaTime;
                var x = SwayReach() * Mathf.Sin(2 * Mathf.PI * _swayTime / _tuning.BossSwayPeriod);
                transform.position = new Vector3(x, transform.position.y);
                if (Current.IsCircle)
                {
                    _circleTime += Time.deltaTime;
                    Line();
                }

                if (!_shots.enabled)
                {
                    // 自機の体力が尽きた
                    _attacks.Stop();
                }
                else if (_word.OpenPart == null)
                {
                    // 最後の1打を撃った時点で、新しい攻撃をやめる。出したものは、着弾まで残す
                    _attacks.Cease();
                }
                else
                {
                    _attacks.Advance(Time.deltaTime, IsAngry);
                    _word.IsGuarded = !_attacks.HasBegun;
                }
            }

            PointAtOpenPart();
        }

        private void PointAtOpenPart()
        {
            var open = OpenPart;
            _pointer.enabled = _guide.enabled = open != null;
            if (open != null)
            {
                _pointer.transform.position = open.transform.position + (Vector3.up * PointerHeight);
                _guide.transform.position = new Vector3(open.transform.position.x, _tuning.Field.yMin + GuideHeight);
            }
        }

        private void MakeRoom()
        {
            _spawner.WidenField(Current.IsCircle ? 0 : Widening(Current.Letters.Length, _tuning));
        }

        /// <summary>並びと打つ順と攻撃を、いまの段階のものにする。撃ち始めるまでは狙わせない。</summary>
        private void BeginPhase()
        {
            _word.IsReversed = Current.IsReversed;
            _word.IsGuarded = true;
            _circleTime = 0;
            Line();
            _attacks = new BossAttacks(_tuning, _shots, _spawner, _word, Current.Attacks, _pace);
        }

        private float SwayReach()
        {
            return Current.IsCircle
                ? Mathf.Clamp(_tuning.Field.xMax - _tuning.BossCircleRadius - Enemy.HalfHeight, 0, _tuning.BossSwayWidth)
                : SwayWidth(_word.Parts.Count, _tuning);
        }

        /// <summary>文字を、いまの段階の並びに置く。</summary>
        private void Line()
        {
            for (var i = 0; i < _word.Parts.Count; i++)
            {
                if (_word.Parts[i] != null)
                {
                    _word.Parts[i].transform.localPosition = Slot(i);
                }
            }
        }

        /// <summary>いまの段階の並びでの、i 番目の文字の位置。輪では、上から時計回りに並べ、時計回りに回す。</summary>
        private Vector3 Slot(int i)
        {
            var count = Current.Letters.Length;
            return Current.IsCircle
                ? WordRing.OnCircle(((float)i / count) + (_circleTime / _tuning.BossCirclePeriod)) * _tuning.BossCircleRadius
                : new Vector3(StageScript.FormationOffset(i, count), 0);
        }

        /// <summary>前の単語の文字のうち、次も使うものを残し、ほかは散らす。</summary>
        private void ChangePhase()
        {
            var before = _phases[Phase].Letters;
            var after = _phases[++Phase].Letters;
            _word.HasNext = Phase + 1 < _phases.Count;
            _word.IsChanging = true;
            _changeAge = 0;
            _changeFromX = transform.position.x;
            _attacks.Stop();
            _shots.Clear();
            _circleTime = 0;
            MakeRoom();
            SoundPlayer.Play(Sound.WordBreak);

            // 残る文字も、符号を最初から打ち直せるよう、同じ場所に作り直す
            var old = _word.Parts;
            var carried = BossPhase.Carry(before, after);
            _isNew = carried.Select(index => index < 0).ToArray();
            _from = carried.Select(index => index < 0 ? Vector3.zero : old[index].transform.localPosition).ToArray();
            for (var i = 0; i < old.Count; i++)
            {
                if (!carried.Contains(i))
                {
                    old[i].Scatter();
                }

                Destroy(old[i].gameObject);
            }

            _word.Replace(after.Select((letter, i) => _spawner.SpawnPart(letter, _word, _from[i])).ToArray());
            Arrange(0);
            Changed?.Invoke();
        }

        private void Reform()
        {
            _changeAge += Time.deltaTime;
            var progress = Mathf.Clamp01(_changeAge / _tuning.BossChangeTime);
            transform.position = new Vector3(Mathf.SmoothStep(_changeFromX, 0, progress), transform.position.y);
            Arrange(progress);
            if (progress >= 1)
            {
                // 揺れも攻撃も、中央から始め直す
                _word.IsChanging = false;
                _swayTime = 0;
                BeginPhase();
            }
        }

        /// <summary>組み変わりの進み具合(0〜1)に合わせて、文字を輪から次の並びへ動かす。</summary>
        private void Arrange(float progress)
        {
            var parts = _word.Parts;
            for (var i = 0; i < parts.Count; i++)
            {
                parts[i].transform.localPosition = WordRing.Position(progress, (float)i / parts.Count, Vector2.one * _tuning.BossChangeRadius, _isNew[i] ? null : _from[i], Slot(i));
                parts[i].Regrow(WordRing.Size(progress, _isNew[i], _tuning.FallenScale));

                // 組み変わり終わるまで、符号は見せない
                parts[i].ShowCode(progress >= 1);
            }
        }
    }
}
