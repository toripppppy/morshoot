using System.Collections.Generic;
using UnityEngine;

namespace Morshoot.Game
{
    /// <summary>敵の弾を、自機に向けて出す。無効にすると、新しい弾は出なくなる。</summary>
    public sealed class EnemyShots : MonoBehaviour
    {
        [SerializeField] private EnemyShot _shotPrefab;
        [SerializeField] private Transform _player;

        private readonly List<EnemyShot> _shots = new();

        /// <summary>これから撃つ弾の速さの倍率</summary>
        public float SpeedRate { get; set; } = 1;

        /// <summary>飛んでいる弾</summary>
        public IReadOnlyList<EnemyShot> Shots
        {
            get
            {
                _shots.RemoveAll(shot => shot == null);
                return _shots;
            }
        }

        /// <summary>自機が今いる位置へ向けて撃つ。撃った後は曲がらない。</summary>
        public void Fire(Vector2 from)
        {
            if (!enabled)
            {
                return;
            }

            var shot = Instantiate(_shotPrefab, from, Quaternion.identity, transform);
            shot.Launch((Vector2)_player.position - from, SpeedRate);
            _shots.Add(shot);
        }

        public void Clear()
        {
            foreach (var shot in Shots)
            {
                Destroy(shot.gameObject);
            }
        }
    }
}
