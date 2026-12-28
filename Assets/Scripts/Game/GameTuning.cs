using UnityEngine;

namespace Morshoot.Game
{
    /// <summary>遊びながら調整する数値。初期値の根拠は docs/core/ の [仮] の項目</summary>
    [CreateAssetMenu(menuName = "Morshoot/Game Tuning")]
    public sealed class GameTuning : ScriptableObject
    {
        [Header("プレイ領域")]
        [SerializeField] private Vector2 _fieldSize = new(9, 12);

        [Header("自機")]
        [SerializeField, Min(0.1f)] private float _playerSpeed = 6;
        [SerializeField, Min(0.05f)] private float _playerRadius = 0.35f;

        [Header("符号")]
        [Tooltip("短点と長点の境界(秒)")]
        [SerializeField, Range(0.05f, 1)] private float _dashThreshold = 0.2f;
        [Tooltip("誤入力の直後に入力を無視する長さ(秒)")]
        [SerializeField, Range(0, 1)] private float _errorLockout = 0.25f;
        [Tooltip("射程(プレイ領域の高さに対する割合)")]
        [SerializeField, Range(0.1f, 2)] private float _rangeRatio = 0.6f;
        [Tooltip("弾が射程の端まで飛ぶ時間(秒)")]
        [SerializeField, Range(0.05f, 2)] private float _bulletFlightTime = 0.3f;

        [Header("敵")]
        [SerializeField, Min(0.1f)] private float _enemySpeed = 1.2f;
        [SerializeField, Min(0.1f)] private float _spawnInterval = 2;
        [Tooltip("出現する文字の順。最後まで出たら最初に戻る")]
        [SerializeField] private string _spawnLetters = "ETETIANIANMSOMSO";

        /// <summary>原点を中心とするプレイ領域</summary>
        public Rect Field => new(-_fieldSize / 2, _fieldSize);

        /// <summary>1秒に進む距離</summary>
        public float PlayerSpeed => _playerSpeed;

        public float PlayerRadius => _playerRadius;

        public float DashThreshold => _dashThreshold;

        public float ErrorLockout => _errorLockout;

        public float Range => _fieldSize.y * _rangeRatio;

        /// <summary>弾が1秒に進む距離</summary>
        public float BulletSpeed => Range / _bulletFlightTime;

        public float EnemySpeed => _enemySpeed;

        public float SpawnInterval => _spawnInterval;

        public string SpawnLetters => _spawnLetters;
    }
}
