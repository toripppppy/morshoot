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

        /// <summary>原点を中心とするプレイ領域</summary>
        public Rect Field => new(-_fieldSize / 2, _fieldSize);

        /// <summary>1秒に進む距離</summary>
        public float PlayerSpeed => _playerSpeed;

        public float PlayerRadius => _playerRadius;
    }
}
