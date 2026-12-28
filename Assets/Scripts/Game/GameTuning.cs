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
        [SerializeField, Range(0.05f, 1)] private float _dashThreshold = 0.15f;
        [Tooltip("誤入力の直後に入力を無視する長さ(秒)。0なら無視しない")]
        [SerializeField, Range(0, 1)] private float _errorLockout = 0;
        [Tooltip("弾がプレイ領域の下から上まで飛ぶ時間(秒)")]
        [SerializeField, Range(0.05f, 2)] private float _bulletFlightTime = 0.5f;
        [Tooltip("自機のそばの符号を、打ち終えるか誤った後に残す時間(秒)")]
        [SerializeField, Range(0, 2)] private float _keyedCodeLinger = 0.4f;

        [Header("信号音")]
        [Tooltip("音の高さ(Hz)。再生を始めたときに反映する")]
        [SerializeField, Range(200, 1200)] private int _toneFrequency = 600;
        [SerializeField, Range(0, 1)] private float _toneVolume = 0.25f;
        [Tooltip("ごく短い1打でも鳴らす長さ(秒)")]
        [SerializeField, Range(0, 0.1f)] private float _minToneTime = 0.04f;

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

        /// <summary>弾が1秒に進む距離</summary>
        public float BulletSpeed => _fieldSize.y / _bulletFlightTime;

        public float KeyedCodeLinger => _keyedCodeLinger;

        public int ToneFrequency => _toneFrequency;

        public float ToneVolume => _toneVolume;

        public float MinToneTime => _minToneTime;

        public float EnemySpeed => _enemySpeed;

        public float SpawnInterval => _spawnInterval;

        public string SpawnLetters => _spawnLetters;
    }
}
