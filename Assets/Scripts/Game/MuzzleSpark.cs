using Morshoot.Core;
using UnityEngine;

namespace Morshoot.Game
{
    /// <summary>
    /// 撃つたびに、つまみの丸の周りから電鍵の火花を散らす。長点を伸ばしている間は、散り続ける。
    /// 弾の通り道と当たり判定の丸には重ねない。見せるだけで、判定には関わらない。
    /// </summary>
    [RequireComponent(typeof(PlayerGun), typeof(LineRenderer))]
    public sealed class MuzzleSpark : MonoBehaviour
    {
        /// <summary>弾や敵を隠さないよう、奥に描く。</summary>
        private const int SortingOrder = -1;

        // 当たり判定の丸との隙間
        private const float Gap = 0.06f;
        private const float Length = 0.13f;

        // 出た瞬間の太さ。敵の文字や弾の線とそろえる
        private const float Width = 0.07f;

        /// <summary>真上から測った、火花の向き(度)</summary>
        private static readonly float[] _angles = { -85, -50, 50, 85 };

        [SerializeField] private GameTuning _tuning;

        private readonly LineRenderer[] _sparks = new LineRenderer[_angles.Length];
        private PlayerGun _gun;
        private float _age = float.PositiveInfinity;

        private void Awake()
        {
            _gun = GetComponent<PlayerGun>();
            for (var i = 0; i < _sparks.Length; i++)
            {
                _sparks[i] = GetComponent<LineRenderer>().AddChildLine("Muzzle Spark");
                _sparks[i].sortingOrder = SortingOrder;
                _sparks[i].enabled = false;
            }
        }

        private void OnEnable()
        {
            _gun.Fired += OnFired;
        }

        private void OnDisable()
        {
            _gun.Fired -= OnFired;
            _age = float.PositiveInfinity;
            Draw();
        }

        private void OnFired(Shot shot)
        {
            // 続けて撃ったら、残りの火花を待たずに散らし直す
            _age = 0;
        }

        private void LateUpdate()
        {
            Draw();
            _age += Time.deltaTime;
            if (_age >= _tuning.SparkTime && _gun.IsStretching)
            {
                _age = 0;
            }
        }

        /// <summary>勢いよく飛び出して、ゆっくり止まりながら細くなる。</summary>
        private void Draw()
        {
            var isShown = _age < _tuning.SparkTime;
            var progress = isShown ? _age / _tuning.SparkTime : 1;
            var inner = _tuning.HitRadius + Gap + (_tuning.SparkReach * (1 - Mathf.Pow(1 - progress, 3)));
            for (var i = 0; i < _sparks.Length; i++)
            {
                _sparks[i].enabled = isShown;
                var direction = Quaternion.Euler(0, 0, -_angles[i]) * Vector3.up;
                _sparks[i].SetShape(new[] { direction * inner, direction * (inner + Length) });
                _sparks[i].widthMultiplier = Width * (1 - progress);
            }
        }
    }
}
