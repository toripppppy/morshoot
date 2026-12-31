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

        private readonly List<Enemy> _enemies = new();
        private StageScript _script;
        private char[] _earlierLetters;
        private double _elapsed;
        private int _next;
        private bool _bossAppeared;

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

        /// <summary>出現表の敵がボスまですべて出て、残りの撃破もすべて確定したら true。弾の着弾を待たない。</summary>
        public bool IsWon => HasAllAppeared && Enemies.All(enemy => enemy.Target.IsDefeated);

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
            Begin(_stages.Load(StageChoice.Index));
        }

        /// <summary>この出現表の理論値を獲得したなら true</summary>
        public bool IsPerfect(Score score, KeyingRecord keying)
        {
            return _script.IsPerfect(score, keying, _tuning.ScoreRules);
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
            _bossAppeared = false;
            _shots.SpeedRate = script.Pace.ShotSpeed;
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
                (spawn.IsWall ? SpawnWall(spawn, position) : Spawn(spawn.Letter, position, spawn.Motion, spawn.Spacing)).Enter();
            }

            if (!_bossAppeared && _script.Boss is { } boss && _elapsed >= boss.Time && _next == _script.Spawns.Count && Enemies.Count == 0)
            {
                _bossAppeared = true;
                SpawnBoss(boss.Letters);
            }
        }

        /// <summary>文字を横に並べたボスを出す。</summary>
        public Boss SpawnBoss(string letters)
        {
            var word = SpawnWord("Boss", letters, 0, true);
            word.BreakSound = Sound.BossBreak;
            var boss = word.gameObject.AddComponent<Boss>();
            boss.Begin(_tuning, _shots, word, _script.Pace);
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
                parts[i] = Instantiate(_enemyPrefab, word.transform);
                parts[i].transform.localPosition = new Vector3(StageScript.FormationOffset(i, letters.Length), 0);
                parts[i].SpawnAsPart(letters[i], word, _score);
                _enemies.Add(parts[i]);
            }

            word.Begin(_tuning, parts, isInOrder);
            word.Scattered += () => _bonus.Show(word.transform.position, word.Bonus ?? 0);
            return word;
        }

        /// <summary>敵を1体出す。隣に別の文字が並ぶなら、その間隔を spacing に渡す。</summary>
        public Enemy Spawn(char letter, Vector2 position, EnemyMotion motion = EnemyMotion.Straight, float spacing = 0)
        {
            var enemy = Instantiate(_enemyPrefab, position, Quaternion.identity, transform);
            enemy.Spawn(letter, motion, _shots, _score, spacing, _script.Pace);
            _enemies.Add(enemy);
            return enemy;
        }

        /// <summary>窓の文字を position に合わせて、壁を1枚出す。</summary>
        private Enemy SpawnWall(EnemySpawn spawn, Vector2 position)
        {
            var enemy = Instantiate(_enemyPrefab, position, Quaternion.identity, transform);
            var wall = enemy.gameObject.AddComponent<Wall>();
            enemy.SpawnAsWall(spawn.Letter, wall, spawn.Wall, _score, _script.Pace);
            wall.Broken += () => _bonus.Show(wall.transform.position, wall.Points, "bonus.wall");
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
