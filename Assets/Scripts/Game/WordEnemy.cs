using System;
using System.Collections.Generic;
using System.Linq;
using Morshoot.Core;
using UnityEngine;

namespace Morshoot.Game
{
    /// <summary>
    /// 単語レベルの敵。横に並んだ文字を部品として子に持ち、一緒に動かす。
    /// 倒した部品は縮んで残り、すべて倒すとまとめて散る。仕様: docs/core/03-enemies-and-boss.md
    /// </summary>
    public sealed class WordEnemy : MonoBehaviour
    {
        private GameTuning _tuning;
        private IReadOnlyList<Enemy> _parts;
        private bool _isInOrder;
        private StagePace? _pace;
        private EnemyMotion _motion;
        private float _age;
        private Entrance _entrance;

        /// <summary>すべての部品に弾が着き、散ったときに知らせる。</summary>
        public event Action Scattered;

        /// <summary>次の段階が残ったまま、すべての部品に弾が着いたときに知らせる。</summary>
        public event Action Emptied;

        /// <summary>すべて倒しても散らず、次の単語に組み変わるなら true</summary>
        public bool HasNext { get; set; }

        /// <summary>次の単語へ組み変わる途中なら true。狙えず、触れてもダメージを受けない。</summary>
        public bool IsChanging { get; set; }

        /// <summary>現れてから撃ち始めるまでのボスなら true。どの文字も狙えないが、触れるとダメージを受ける。</summary>
        public bool IsGuarded { get; set; }

        /// <summary>これまでの全部の文字の打数</summary>
        public int Strokes { get; private set; }

        /// <summary>最後の1打で入ったボーナス。まだなら null</summary>
        public long? Bonus { get; set; }

        /// <summary>ボーナスに掛かった倍率</summary>
        public int BonusMultiplier { get; set; } = 1;

        /// <summary>狙える順番が右からなら true</summary>
        public bool IsReversed { get; set; }

        /// <summary>まとめて散るときに鳴らす音</summary>
        public Sound BreakSound { get; set; } = Sound.WordBreak;

        /// <summary>左から順に並んだ部品</summary>
        public IReadOnlyList<Enemy> Parts => _parts;

        /// <summary>まだ倒していない文字のうち、次に狙う端の1つ。いつもは一番左。すべて撃破が確定しているか、組み変わる途中なら null</summary>
        public Enemy OpenPart => IsChanging ? null : IsReversed ? _parts.LastOrDefault(IsStanding) : _parts.FirstOrDefault(IsStanding);

        /// <summary>まだ倒していない文字の数</summary>
        public int StandingCount => _parts.Count(IsStanding);

        /// <summary>生成の直後に、1回だけ呼ぶ。部品は左から順に渡す。isInOrder なら、端から順にしか狙えない。</summary>
        public void Begin(GameTuning tuning, IReadOnlyList<Enemy> parts, bool isInOrder)
        {
            _tuning = tuning;
            _isInOrder = isInOrder;
            Replace(parts);
        }

        /// <summary>部品を次の単語に入れ替える。前の部品を消すのは、呼ぶ側に任せる。</summary>
        public void Replace(IReadOnlyList<Enemy> parts)
        {
            _parts = parts;
            Strokes += parts.Sum(part => part.Target.Code.Count);
        }

        /// <summary>枠の上から飛び込み、直進か蛇行で下り始める。呼ばなければ、自分では動かない。</summary>
        public void Fall(EnemyMotion motion, StagePace pace)
        {
            _motion = motion;
            _pace = pace;
        }

        /// <summary>この部品を狙える順番なら true</summary>
        public bool IsOpen(Enemy part)
        {
            return !IsChanging && !IsGuarded && (!_isInOrder || OpenPart == part);
        }

        /// <summary>部品に最後の弾が着くたびに呼ぶ。すべてに着いたらまとめて散り、まだなら途中の音を鳴らす。</summary>
        public void OnPartFallen()
        {
            if (_parts.All(part => part == null || part.IsFallen))
            {
                if (HasNext)
                {
                    Emptied?.Invoke();
                    return;
                }

                foreach (var part in _parts.Where(part => part != null))
                {
                    part.Scatter();
                }

                SoundPlayer.Play(BreakSound);
                Scattered?.Invoke();
                Destroy(gameObject);
            }
            else
            {
                SoundPlayer.PlayWordCombo(_parts.Count(part => part != null && part.IsFallen));
            }
        }

        private static bool IsStanding(Enemy part)
        {
            return part != null && !part.Target.IsDefeated;
        }

        private void Update()
        {
            if (_parts.All(part => part == null))
            {
                Destroy(gameObject);
                return;
            }

            if (_pace is not { } pace)
            {
                return;
            }

            var speed = _tuning.EnemySpeed * pace.EnemySpeed;
            var fall = (speed * Time.deltaTime) + _entrance.Advance(_tuning, speed, Time.deltaTime);
            var before = Enemy.Sway(_motion, _age, _tuning);
            _age += Time.deltaTime;
            transform.position += new Vector3(Enemy.Sway(_motion, _age, _tuning) - before, -fall);

            // すべての撃破が確定していれば、弾が届くまで残す
            if (OpenPart != null && transform.position.y < _tuning.Field.yMin - 1)
            {
                Destroy(gameObject);
            }
        }
    }
}
