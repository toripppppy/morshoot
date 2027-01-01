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

        /// <summary>自機が今いる位置</summary>
        public Vector2 Player => _player.position;

        /// <summary>自機が今いる位置への向き</summary>
        public Vector2 ToPlayer(Vector2 from)
        {
            return Player - from;
        }

        /// <summary>自機が今いる位置へ向けて撃つ。撃った後は曲がらない。</summary>
        public void Fire(Vector2 from)
        {
            Fire(from, ToPlayer(from));
        }

        /// <summary>この向きへ撃つ。speed は速さの倍率、weave は左右にうねる幅、period は1往復する時間(秒)</summary>
        public void Fire(Vector2 from, Vector2 direction, float speed = 1, float weave = 0, float period = 1)
        {
            if (!enabled)
            {
                return;
            }

            var shot = Instantiate(_shotPrefab, from, Quaternion.identity, transform);
            shot.Launch(direction, SpeedRate * speed, weave, period);
            _shots.Add(shot);
        }

        /// <summary>自機へ、count 発を angle 度ずつ開いた扇の形に撃つ。1発なら狙い撃ち</summary>
        public void FireFan(Vector2 from, float count, float angle)
        {
            for (var i = 0; i < count; i++)
            {
                Fire(from, Quaternion.Euler(0, 0, (i - ((count - 1) / 2)) * angle) * ToPlayer(from));
            }
        }

        /// <summary>count 発を円の形に撃つ。number 回目ごとに、間を埋めるように半分ずらす</summary>
        public void FireRing(Vector2 from, float count, int number)
        {
            for (var i = 0; i < count; i++)
            {
                Fire(from, Quaternion.Euler(0, 0, (i + (number % 2 * 0.5f)) * 360 / count) * Vector2.down);
            }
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
