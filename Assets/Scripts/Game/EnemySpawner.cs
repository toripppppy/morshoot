using System.Collections.Generic;
using UnityEngine;

namespace Morshoot.Game
{
    /// <summary>設定した順に、一定の間隔で敵を出す。毎回同じ順、同じ位置に出る。</summary>
    public sealed class EnemySpawner : MonoBehaviour
    {
        [SerializeField] private GameTuning _tuning;
        [SerializeField] private Enemy _enemyPrefab;

        private readonly List<Enemy> _enemies = new();
        private float _untilNext;
        private int _count;

        /// <summary>画面にいる敵。出現した順に並ぶ。</summary>
        public IReadOnlyList<Enemy> Enemies
        {
            get
            {
                _enemies.RemoveAll(enemy => enemy == null);
                return _enemies;
            }
        }

        private void Update()
        {
            _untilNext -= Time.deltaTime;
            if (_untilNext > 0 || _tuning.SpawnLetters.Length == 0)
            {
                return;
            }

            _untilNext += _tuning.SpawnInterval;
            var field = _tuning.Field;
            var x = Mathf.Lerp(field.xMin + 1, field.xMax - 1, HorizontalPosition(_count));
            Spawn(_tuning.SpawnLetters[_count % _tuning.SpawnLetters.Length], new Vector2(x, field.yMax + Enemy.HalfHeight));
            _count++;
        }

        /// <summary>敵を1体出す。</summary>
        public Enemy Spawn(char letter, Vector2 position)
        {
            var enemy = Instantiate(_enemyPrefab, position, Quaternion.identity, transform);
            enemy.Spawn(letter);
            _enemies.Add(enemy);
            return enemy;
        }

        /// <summary>左右に散らばりつつ、毎回同じになる位置(0〜1)</summary>
        private static float HorizontalPosition(int index)
        {
            return Mathf.Repeat(0.5f + (index * 0.618f), 1);
        }
    }
}
