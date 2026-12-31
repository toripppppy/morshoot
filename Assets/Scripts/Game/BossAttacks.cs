using System;
using System.Collections.Generic;
using System.Linq;
using Morshoot.Core;
using UnityEngine;

namespace Morshoot.Game
{
    /// <summary>
    /// ボスの1段階の攻撃。出現表に書いた攻撃を、それぞれの間隔で繰り返す。乱数は使わず、毎回同じ順に出す。
    /// 仕様: docs/core/03-enemies-and-boss.md「攻撃」
    /// </summary>
    public sealed class BossAttacks
    {
        /// <summary>雨の列の間隔。当たり判定の丸が、がんばれば弾の間を通れる広さにする</summary>
        public const float RainSpacing = 0.75f;

        private readonly GameTuning _tuning;
        private readonly EnemyShots _shots;
        private readonly EnemySpawner _spawner;
        private readonly Transform _center;
        private readonly WordEnemy _word;
        private readonly IReadOnlyList<BossAttack> _attacks;
        private readonly float[] _since;

        // それぞれの攻撃を始める時刻
        private readonly float[] _start;
        private readonly int[] _count;
        private readonly List<(float Time, Action Act)> _queue = new();
        private readonly List<GameObject> _warnings = new();
        private float _age;

        /// <summary>attacks が空なら、狙える文字から自機へ1発ずつ撃つ。</summary>
        public BossAttacks(GameTuning tuning, EnemyShots shots, EnemySpawner spawner, WordEnemy word, IReadOnlyList<BossAttack> attacks, StagePace pace)
        {
            _tuning = tuning;
            _shots = shots;
            _spawner = spawner;
            _word = word;
            _center = word.transform;
            var rest = tuning.BossRestTime;
            if (attacks.Count == 0)
            {
                rest = tuning.BossShotInterval * pace.ShotInterval;
                attacks = new[] { new BossAttack(BossAttackKind.Fan, rest, 1) };
            }

            _attacks = attacks;
            _count = new int[attacks.Count];
            _since = new float[attacks.Count];
            _start = attacks.Select((_, i) => rest + (tuning.BossStagger * i)).ToArray();
        }

        /// <summary>時間を進める。isAngry なら、弾の間隔を短くする。</summary>
        public void Advance(float deltaTime, bool isAngry)
        {
            _age += deltaTime;
            for (var i = 0; i < _attacks.Count; i++)
            {
                var attack = _attacks[i];

                // 壁と文字は、打つ時間が要るため、速くしない
                var isShot = attack.Kind is not (BossAttackKind.Wall or BossAttackKind.Spike);
                var interval = attack.Interval * (isAngry && isShot ? _tuning.BossAngryShotInterval / _tuning.BossShotInterval : 1);
                if (_age < _start[i])
                {
                    continue;
                }

                _since[i] = _count[i] == 0 ? interval : _since[i] + deltaTime;
                if (_since[i] >= interval)
                {
                    _since[i] = Mathf.Repeat(_since[i], interval);
                    Begin(attack, _count[i]++);
                }
            }

            foreach (var (_, act) in _queue.Where(entry => entry.Time <= _age).ToArray())
            {
                act();
            }

            _queue.RemoveAll(entry => entry.Time <= _age);
        }

        /// <summary>途中の攻撃をやめ、予告と、ボスが出した壁や文字を消す。</summary>
        public void Stop()
        {
            _queue.Clear();
            foreach (var warning in _warnings.Where(warning => warning != null))
            {
                UnityEngine.Object.Destroy(warning);
            }

            _warnings.Clear();
            _spawner.DismissSummoned();
        }

        /// <summary>number 回目の雨の、隙間の中心の横の位置</summary>
        private float RainGap(int number, float gap, Rect field)
        {
            return ((field.width - gap) / 2) * Mathf.Sin(number * _tuning.BossRainStep);
        }

        private void Begin(BossAttack attack, int number)
        {
            switch (attack.Kind)
            {
                case BossAttackKind.Fan:
                    Fan(attack.Amount);
                    break;
                case BossAttackKind.Ring:
                    Ring(attack.Amount, number);
                    break;
                case BossAttackKind.Rain:
                    Rain(attack.Amount, number);
                    break;
                case BossAttackKind.Snake:
                    Snake(attack.Amount);
                    break;
                case BossAttackKind.Bolt:
                    Bolt(attack.Amount);
                    break;
                case BossAttackKind.Spiral:
                    Spiral(attack.Amount, number);
                    break;
                case BossAttackKind.Breath:
                    Breath(attack.Amount, number);
                    break;
                case BossAttackKind.Heads:
                    Heads();
                    break;
                case BossAttackKind.Wall:
                    _spawner.SummonWall(attack.Letters[number % attack.Letters.Count], _tuning.BossStop - _tuning.BossSummonDepth);
                    break;
                case BossAttackKind.Spike:
                    Spike(attack.Letters[0][number % attack.Letters[0].Length]);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(attack), attack.Kind, "動きが決まっていない攻撃");
            }
        }

        /// <summary>狙える文字から、自機へ扇の形に撃つ。1発なら狙い撃ち</summary>
        private void Fan(float count)
        {
            var from = Muzzle();
            for (var i = 0; i < count; i++)
            {
                _shots.Fire(from, Quaternion.Euler(0, 0, (i - ((count - 1) / 2)) * _tuning.BossFanAngle) * _shots.ToPlayer(from));
            }
        }

        /// <summary>中心から円の形に撃つ。1回ごとに、間を埋めるように半分ずらす</summary>
        private void Ring(float count, int number)
        {
            for (var i = 0; i < count; i++)
            {
                _shots.Fire(_center.position, Down((i + (number % 2 * 0.5f)) * 360 / count));
            }
        }

        /// <summary>ボスの下から横一列に降らせる。1か所だけ、gap の幅の隙間を空ける</summary>
        private void Rain(float gap, int number)
        {
            var field = _tuning.Field;
            var open = RainGap(number, gap, field);
            for (var x = field.xMin + (RainSpacing / 2); x < field.xMax; x += RainSpacing)
            {
                if (Mathf.Abs(x - open) >= gap / 2)
                {
                    _shots.Fire(new Vector2(x, _tuning.BossStop - _tuning.BossRainDepth), Vector2.down);
                }
            }
        }

        /// <summary>自機のいた所へ、うねる弾を続けて撃つ</summary>
        private void Snake(float count)
        {
            var toward = _shots.ToPlayer(Muzzle());
            for (var i = 0; i < count; i++)
            {
                After(i * _tuning.BossSnakeGap, () => _shots.Fire(Muzzle(), toward, 1, _tuning.BossSnakeWidth, _tuning.BossSnakePeriod));
            }
        }

        /// <summary>自機の真上と、その左右の列に、線で知らせてから雷を落とす</summary>
        private void Bolt(float count)
        {
            var field = _tuning.Field;
            for (var i = 0; i < count; i++)
            {
                // 0、+1、-1、+2、-2 の順に、自機から離していく
                var side = (i + 1) / 2 * (i % 2 == 0 ? -1 : 1);
                var x = _shots.Player.x + (side * _tuning.BossBoltSpacing);
                if (x < field.xMin || x > field.xMax)
                {
                    continue;
                }

                var warning = _spawner.DrawLine(null, LineShapes.Lightning(field.height));
                warning.transform.position = new Vector3(x, field.center.y);
                warning.name = "Bolt Warning";
                warning.SetColor(Color.gray);
                _warnings.Add(warning.gameObject);
                After(_tuning.BossWarningTime, () => UnityEngine.Object.Destroy(warning.gameObject));
                for (var j = 0; j < _tuning.BossBoltShots; j++)
                {
                    After(_tuning.BossWarningTime + (j * _tuning.BossBoltShotGap), () => _shots.Fire(new Vector2(x, field.yMax - 0.01f), Vector2.down, _tuning.BossBoltSpeed));
                }
            }
        }

        /// <summary>中心から、向きを回しながら撃ち続ける</summary>
        private void Spiral(float arms, int number)
        {
            for (var i = 0; i < arms; i++)
            {
                _shots.Fire(_center.position, Down((i * 360 / arms) + (number * _tuning.BossSpiralAngle)), _tuning.BossSpiralSpeed);
            }
        }

        /// <summary>下向きの扇を、端から端まで振りながら撃つ。1回ごとに、振る向きを逆にする</summary>
        private void Breath(float count, int number)
        {
            var side = number % 2 == 0 ? 1 : -1;
            for (var i = 0; i < count; i++)
            {
                var ratio = i / Mathf.Max(1, count - 1);
                After(ratio * _tuning.BossBreathTime, () => _shots.Fire(Muzzle(), Down(side * Mathf.Lerp(-_tuning.BossBreathAngle, _tuning.BossBreathAngle, ratio))));
            }
        }

        /// <summary>残っている文字が、そろって自機の方へ平行に撃つ。倒した文字のところが隙間になる</summary>
        private void Heads()
        {
            foreach (var part in _word.Parts.Where(part => part != null && !part.Target.IsDefeated))
            {
                _shots.Fire(part.transform.position, _shots.ToPlayer(_center.position));
            }
        }

        /// <summary>自機の真上へ、文字を棘として落とす</summary>
        private void Spike(char letter)
        {
            var reach = _tuning.Field.xMax - Enemy.HalfHeight;
            _spawner.SummonLetter(letter, new Vector2(Mathf.Clamp(_shots.Player.x, -reach, reach), _tuning.BossStop - _tuning.BossSummonDepth), _tuning.BossSpikeSpeed);
        }

        private Vector2 Muzzle()
        {
            var open = _word.OpenPart;
            return open == null ? _center.position : open.transform.position;
        }

        /// <summary>真下から angle 度だけ回した向き</summary>
        private static Vector2 Down(float angle)
        {
            return Quaternion.Euler(0, 0, angle) * Vector2.down;
        }

        private void After(float seconds, Action act)
        {
            _queue.Add((_age + seconds, act));
        }
    }
}
