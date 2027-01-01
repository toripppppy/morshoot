using System.Collections.Generic;
using System.Linq;
using Morshoot.Core;
using Morshoot.Game;
using UnityEngine;

namespace Morshoot.Tests
{
    /// <summary>
    /// ボスと自動で戦う係。人に近い速さで符号を打つ。dodges が false なら、狙う文字の真下へ動いて打つだけで、弾を避けない。
    /// 見えているものだけで判断する。難しさの目安にするもので、人の代わりにはならない。
    /// </summary>
    public sealed class BossPlayer
    {
        // 仕様の「文字を打つ時間」と同じ
        private const double StrokeTime = 0.35;
        private const double FastStrokeTime = 0.26;
        private const double DotTime = 0.08;
        private const double DashTime = 0.22;
        private const double FastDashTime = 0.18;

        /// <summary>周りを見て、行き先を決め直す間隔(秒)</summary>
        private const float ThinkTime = 0.1f;

        /// <summary>何秒先までの弾を読むか</summary>
        private const float Foresight = 1.4f;
        private const float ForesightStep = 0.07f;
        private const float Margin = 0.12f;

        private readonly PlayerGun _gun;
        private readonly KeyInput _key;
        private readonly EnemySpawner _spawner;
        private readonly EnemyShots _shots;
        private readonly GameTuning _tuning;
        private readonly bool _dodges;
        private readonly double _readTime;
        private readonly double _strokeTime;
        private readonly double _dashTime;
        private readonly float _home;
        private readonly Dictionary<Enemy, float> _lastHeights = new();

        private Vector2 _goal;
        private float _sinceThought = ThinkTime;
        private CodedTarget _reading;
        private double _nextPress;
        private double? _release;

        /// <summary>readTime は、次の文字を読むのにかける時間(秒)。isFast なら、熟練した通信士の速さで打つ</summary>
        public BossPlayer(PlayerGun gun, EnemySpawner spawner, EnemyShots shots, GameTuning tuning, bool dodges, double readTime, bool isFast = false)
        {
            _strokeTime = isFast ? FastStrokeTime : StrokeTime;
            _dashTime = isFast ? FastDashTime : DashTime;
            _readTime = readTime;
            _gun = gun;
            _key = gun.GetComponent<KeyInput>();
            _key.IsAutomated = true;
            _spawner = spawner;
            _shots = shots;
            _tuning = tuning;
            _dodges = dodges;
            _home = gun.transform.position.y;
            _goal = gun.transform.position;
        }

        private Vector2 Position => _gun.transform.position;

        /// <summary>1フレームに1回呼ぶ。now は入力の時刻</summary>
        public void Step(double now, float deltaTime)
        {
            _sinceThought += deltaTime;
            if (_sinceThought >= ThinkTime)
            {
                var falls = Falls(_sinceThought);
                _sinceThought = 0;
                var aim = AimX();
                _goal = _dodges ? SafePlace(aim, falls) : new Vector2(aim, _home);
            }

            _gun.transform.position = Vector2.MoveTowards(Position, _goal, _tuning.PlayerSpeed * deltaTime);
            Type(now);
        }

        private void Type(double now)
        {
            if (_release is { } release)
            {
                if (now >= release)
                {
                    _key.Release(release);
                    _release = null;
                }

                return;
            }

            var target = Overhead();
            if (target == null)
            {
                return;
            }

            if (target.Target != _reading)
            {
                _reading = target.Target;
                _nextPress = System.Math.Max(_nextPress, now + _readTime);
            }

            if (now >= _nextPress)
            {
                _key.Press(now);
                _release = now + (target.Target.Code[target.Target.Progress] == MorseSymbol.Dot ? DotTime : _dashTime);
                _nextPress = now + _strokeTime;
            }
        }

        /// <summary>いま真上に撃つと当たる敵。途中の壁に止められるなら null</summary>
        private Enemy Overhead()
        {
            var above = _spawner.Enemies.Where(enemy => enemy.IsTargetable && !enemy.Target.IsDefeated && enemy.transform.position.y > Position.y);
            foreach (var enemy in above.OrderBy(enemy => enemy.transform.position.y))
            {
                var distance = Mathf.Abs(enemy.transform.position.x - Position.x);
                if (distance <= (enemy.Wall == null ? _tuning.AimReach : Wall.HalfWindow) * 0.95f)
                {
                    return enemy;
                }

                if (enemy.Wall != null && enemy.Wall.Covers(Position.x))
                {
                    return null;
                }
            }

            return null;
        }

        /// <summary>壁があれば一番低い窓、なければボスの次の文字の真下</summary>
        private float AimX()
        {
            var wall = _spawner.Enemies.Where(enemy => enemy.Wall != null && !enemy.Target.IsDefeated && enemy.transform.position.y > Position.y)
                .OrderBy(enemy => enemy.transform.position.y).FirstOrDefault();
            var boss = Object.FindAnyObjectByType<Boss>();
            var target = wall != null ? wall : boss == null ? null : boss.OpenPart;
            return target == null ? 0 : target.transform.position.x;
        }

        /// <summary>敵ごとの、1秒に下りる距離。前に見た高さとの差から読む</summary>
        private Dictionary<Enemy, float> Falls(float elapsed)
        {
            var falls = new Dictionary<Enemy, float>();
            foreach (var enemy in _spawner.Enemies.Where(enemy => enemy.IsSummoned))
            {
                falls[enemy] = _lastHeights.TryGetValue(enemy, out var last) ? (last - enemy.transform.position.y) / elapsed : _tuning.EnemySpeed;
                _lastHeights[enemy] = enemy.transform.position.y;
            }

            return falls;
        }

        /// <summary>行き先の候補ごとに、向かう途中と着いた後の弾を読み、当たらない中で狙いに近い場所を選ぶ。</summary>
        private Vector2 SafePlace(float aim, Dictionary<Enemy, float> falls)
        {
            var bolts = Object.FindObjectsByType<LineRenderer>().Where(line => line.name == "Bolt Warning").Select(line => line.transform.position.x).ToArray();
            var steps = Mathf.CeilToInt(Foresight / ForesightStep);
            var shots = _shots.Shots.Select(shot => Enumerable.Range(0, steps).Select(i => shot.PositionAfter(i * ForesightStep)).ToArray()).ToArray();
            var best = Position;
            var lowest = float.PositiveInfinity;
            var reach = _tuning.Field.xMax - _tuning.PlayerRadius;
            var xs = Enumerable.Range(0, 25).Select(i => Mathf.Lerp(-reach, reach, i / 24f)).Append(Position.x).Append(Mathf.Clamp(aim, -reach, reach)).ToArray();
            foreach (var y in new[] { Position.y, _home, _home - 0.8f, _home + 0.9f, _home + 1.8f })
            {
                foreach (var x in xs)
                {
                    var place = new Vector2(x, y);
                    var far = Mathf.Abs(x - aim) + (Mathf.Abs(y - _home) * 0.4f) + (Vector2.Distance(place, Position) * 0.05f);
                    if (far >= lowest)
                    {
                        // ずっと安全だとしても、いまの候補に勝てない。弾を読まずに飛ばす
                        continue;
                    }

                    var cost = ((Foresight - SafeTime(place, shots, falls, bolts, steps)) * 100) + far;
                    if (cost < lowest)
                    {
                        (lowest, best) = (cost, place);
                    }
                }
            }

            return best;
        }

        /// <summary>この場所へ向かったとき、何秒後まで当たらずにいられるか</summary>
        private float SafeTime(Vector2 place, Vector2[][] shots, Dictionary<Enemy, float> falls, float[] bolts, int steps)
        {
            var radius = _tuning.HitRadius + _tuning.ShotRadius + Margin;
            for (var i = 0; i < steps; i++)
            {
                var time = i * ForesightStep;
                var at = Vector2.MoveTowards(Position, place, _tuning.PlayerSpeed * time);
                foreach (var shot in shots)
                {
                    if ((shot[i] - at).sqrMagnitude < radius * radius)
                    {
                        return time;
                    }
                }

                foreach (var (enemy, fall) in falls)
                {
                    if (enemy != null && enemy.Touches(at + (Vector2.up * (fall * time)), _tuning.HitRadius + Margin))
                    {
                        return time;
                    }
                }

                if (time > _tuning.BossWarningTime / 2 && bolts.Any(x => Mathf.Abs(x - at.x) < radius))
                {
                    return time;
                }
            }

            return Foresight;
        }
    }
}
