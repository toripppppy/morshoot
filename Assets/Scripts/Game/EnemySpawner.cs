using System;
using System.Collections.Generic;
using System.Linq;
using Morshoot.Core;
using UnityEngine;

namespace Morshoot.Game
{
    /// <summary>出現表のとおりに敵を出す。毎回同じ順、同じ位置に出る。</summary>
    public sealed class EnemySpawner : MonoBehaviour
    {
        [SerializeField] private GameTuning _tuning;
        [SerializeField] private Enemy _enemyPrefab;
        [SerializeField] private EnemyShots _shots;
        [SerializeField] private ScoreKeeper _score;
        [SerializeField] private StageList _stages;
        [SerializeField] private WordBonusDisplay _bonus;
        [SerializeField] private ScoreDropDisplay _drops;
        [SerializeField] private LineRenderer _linePrefab;
        [SerializeField] private FieldWidening _widening;

        private readonly List<Enemy> _enemies = new();
        private StageScript _script;
        private char[] _earlierLetters;
        private double _elapsed;
        private int _next;
        private int _shooters;
        private int _others;
        private bool _bossAppeared;
        private WordEnemy _boss;

        /// <summary>ボスが次の段階へ組み変わり始めたときに知らせる。</summary>
        public event Action BossChanged;

        /// <summary>画面にいる敵。出現した順に並ぶ。</summary>
        public IReadOnlyList<Enemy> Enemies
        {
            get
            {
                _enemies.RemoveAll(enemy => enemy == null);
                return _enemies;
            }
        }

        /// <summary>出現表の敵がボスまですべて出て、画面からいなくなったら true</summary>
        public bool IsFinished => HasAllAppeared && Enemies.Count == 0;

        /// <summary>出現表の敵がボスの最後の段階まですべて出て、残りの撃破もすべて確定したら true。弾の着弾を待たない。</summary>
        public bool IsWon => HasAllAppeared && !(_boss != null && _boss.HasNext) && Enemies.All(enemy => enemy.IsSummoned || enemy.Target.IsDefeated);

        /// <summary>出現表の最後にボスがいれば true</summary>
        public bool HasBoss => _script.Boss != null;

        /// <summary>このステージまでに出る文字</summary>
        public IEnumerable<char> Letters => _earlierLetters.Union(_script.Letters);

        private bool HasAllAppeared => _next == _script.Spawns.Count && (_script.Boss == null || _bossAppeared);

        private void Awake()
        {
            if (StageChoice.IsTutorial)
            {
                // 敵は Tutorial が1体ずつ出す
                _earlierLetters = Tutorial.Letters.ToCharArray();
                Begin(Tutorial.Script(_tuning));
                return;
            }

            _earlierLetters = _stages.LettersBefore(StageChoice.Index).ToArray();
            Begin(_stages.Load(StageChoice.Index, StageChoice.Mode));
        }

        /// <summary>この出現表の理論値を獲得したなら true</summary>
        public bool IsPerfect(Score score, KeyingRecord keying)
        {
            return _script.IsPerfect(score, keying);
        }

        /// <summary>この標的の敵。いなければ null</summary>
        public Enemy EnemyOf(CodedTarget target)
        {
            return Enemies.FirstOrDefault(enemy => enemy.Target == target);
        }

        /// <summary>出現表の最初から始める。すでに出ている敵は残る。</summary>
        public void Begin(StageScript script)
        {
            _script = script;
            _elapsed = 0;
            _next = 0;
            _shooters = 0;
            _others = 0;
            _bossAppeared = false;
            _shots.SpeedRate = script.Pace.ShotSpeed;
        }

        /// <summary>試遊のために、道中を飛ばし、少し後にボスを出す。</summary>
        public void SkipToBoss()
        {
            _next = _script.Spawns.Count;
            _elapsed = (_script.Boss?.Time ?? 0) - 2;
        }

        private void Update()
        {
            _elapsed += Time.deltaTime;
            while (_next < _script.Spawns.Count && _script.Spawns[_next].Time <= _elapsed)
            {
                var spawn = _script.Spawns[_next];
                if (spawn.Word != null)
                {
                    // 単語の文字は、出現表に続けて並んでいる
                    var center = HorizontalPosition(spawn) - spawn.Offset;
                    SpawnWord("Word", spawn.Word, center, false).Fall(spawn.Motion, _script.Pace);
                    _next += spawn.Word.Length;
                    continue;
                }

                _next++;
                var position = new Vector2(HorizontalPosition(spawn), _tuning.Field.yMax + Enemy.HalfHeight);
                var enemy = spawn.IsWall ? SpawnWall(spawn, position) : Spawn(spawn.Letter, position, spawn.Motion, spawn.Spacing);
                if (spawn.Motion == EnemyMotion.Shooter)
                {
                    enemy.Attack = Next(_script.ShooterAttacks, ref _shooters);
                }
                else if (!spawn.IsWall)
                {
                    enemy.Attack = Next(_script.EnemyAttacks, ref _others);
                }

                enemy.Enter();
            }

            if (!_bossAppeared && _script.Boss is { } boss && _elapsed >= boss.Time && _next == _script.Spawns.Count && Enemies.Count == 0)
            {
                _bossAppeared = true;
                SpawnBoss(boss.Phases);
            }
        }

        /// <summary>撃ち方を、書いた順に使い回す。なければ null</summary>
        private static BossAttack Next(IReadOnlyList<BossAttack> attacks, ref int count)
        {
            return attacks.Count > 0 ? attacks[count++ % attacks.Count] : null;
        }

        /// <summary>段階が1つだけのボスを出す。</summary>
        public Boss SpawnBoss(string letters)
        {
            return SpawnBoss(new[] { new BossPhase(letters) });
        }

        /// <summary>文字を横に並べたボスを出す。</summary>
        public Boss SpawnBoss(IReadOnlyList<BossPhase> phases)
        {
            _boss = SpawnWord("Boss", phases[0].Letters, 0, true);
            _boss.BreakSound = Sound.BossBreak;
            var boss = _boss.gameObject.AddComponent<Boss>();
            boss.Changed += () => BossChanged?.Invoke();
            boss.Begin(_tuning, _shots, _boss, _script.Pace, phases, this);
            return boss;
        }

        /// <summary>文字を横に並べた単語を、枠のすぐ上に出す。</summary>
        private WordEnemy SpawnWord(string objectName, string letters, float x, bool isInOrder)
        {
            var word = new GameObject(objectName).AddComponent<WordEnemy>();
            word.transform.SetParent(transform);
            word.transform.position = new Vector3(x, _tuning.Field.yMax + Enemy.HalfHeight);
            var parts = new Enemy[letters.Length];
            for (var i = 0; i < letters.Length; i++)
            {
                parts[i] = SpawnPart(letters[i], word, new Vector3(StageScript.FormationOffset(i, letters.Length), 0));
            }

            word.Begin(_tuning, parts, isInOrder);
            word.Scattered += () => _bonus.Show(word.transform.position, word.Bonus ?? 0, multiplier: word.BonusMultiplier);
            return word;
        }

        /// <summary>ボスの攻撃として、壁を窓から開くように出す。shape は「**W**___」のような形</summary>
        public Enemy SummonWall(string shape, float y)
        {
            var window = Array.FindIndex(shape.ToCharArray(), char.IsLetter);
            var spawn = new EnemySpawn(0, shape[window], EnemyMotion.Straight, 0.5f, 0, wall: shape);
            var enemy = SpawnWall(spawn, new Vector2((window - ((StageScript.WallSlots - 1) / 2f)) * StageScript.WallSpacing, y));
            enemy.Wall.Open(_tuning.WallOpenTime);
            enemy.MarkSummoned();
            return enemy;
        }

        /// <summary>ボスの攻撃として、文字を落とす。fallRate は、下りる速さの倍率</summary>
        public Enemy SummonLetter(char letter, Vector2 position, float fallRate)
        {
            var enemy = Spawn(letter, position);
            enemy.MarkSummoned(fallRate);
            return enemy;
        }

        /// <summary>ボスが出した壁と文字を、すべて崩す。</summary>
        public void DismissSummoned()
        {
            foreach (var enemy in Enemies.Where(enemy => enemy.IsSummoned))
            {
                enemy.Dismiss();
            }
        }

        /// <summary>ボスの長い単語が収まるよう、プレイ領域をもとの幅より extra だけ広げる。</summary>
        public void WidenField(float extra)
        {
            _widening.Widen(extra);
        }

        /// <summary>ボスの予告や印の線を描く。parent が null なら、このオブジェクトに付ける。</summary>
        public LineRenderer DrawLine(Transform parent, Vector3[] shape)
        {
            var line = Instantiate(_linePrefab, parent == null ? transform : parent);
            line.SetShape(shape);
            return line;
        }

        /// <summary>単語の部品を1つ出す。position は、単語の中心からの位置</summary>
        public Enemy SpawnPart(char letter, WordEnemy word, Vector3 position)
        {
            var part = Instantiate(_enemyPrefab, word.transform);
            part.transform.localPosition = position;
            part.SpawnAsPart(letter, word, _score);
            part.Shattered += () => _drops.Show(part);
            _enemies.Add(part);
            return part;
        }

        /// <summary>敵を1体出す。隣に別の文字が並ぶなら、その間隔を spacing に渡す。</summary>
        public Enemy Spawn(char letter, Vector2 position, EnemyMotion motion = EnemyMotion.Straight, float spacing = 0)
        {
            var enemy = Instantiate(_enemyPrefab, position, Quaternion.identity, transform);
            enemy.Spawn(letter, motion, _shots, _score, spacing, _script.Pace);
            enemy.Shattered += () => _drops.Show(enemy);
            _enemies.Add(enemy);
            return enemy;
        }

        /// <summary>窓の文字を position に合わせて、壁を1枚出す。</summary>
        private Enemy SpawnWall(EnemySpawn spawn, Vector2 position)
        {
            var enemy = Instantiate(_enemyPrefab, position, Quaternion.identity, transform);
            var wall = enemy.gameObject.AddComponent<Wall>();
            enemy.SpawnAsWall(spawn.Letter, wall, spawn.Wall, _score, _script.Pace);
            wall.Broken += () => _bonus.Show(wall.transform.position, enemy.Points, "bonus.wall", enemy.Multiplier);
            _enemies.Add(enemy);
            return enemy;
        }

        private float HorizontalPosition(EnemySpawn spawn)
        {
            var field = _tuning.Field;
            return Mathf.Lerp(field.xMin + 1, field.xMax - 1, spawn.Position) + spawn.Offset;
        }
    }
}
