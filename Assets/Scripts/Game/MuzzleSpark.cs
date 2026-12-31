using Morshoot.Core;
using UnityEngine;

namespace Morshoot.Game
{
    /// <summary>
    /// 撃つたびに、つまみの丸の周りから電鍵の火花を散らす。長点を伸ばしている間は、散り続ける。
    /// ドット絵のように、大きな粒を2コマだけ切り替え、動きの間を補わない。弾の通り道と当たり判定の丸には重ねない。見せるだけで、判定には関わらない。
    /// </summary>
    [RequireComponent(typeof(PlayerGun), typeof(LineRenderer))]
    public sealed class MuzzleSpark : MonoBehaviour
    {
        /// <summary>弾や敵を隠さないよう、奥に描く。</summary>
        private const int SortingOrder = -1;

        /// <summary>粒の1辺。バディの絵の1ドットとそろえる</summary>
        private const float Dot = 0.07f;

        /// <summary>コマごとの、右側の粒の並び。丸の中心から数えた粒の数で、横と高さ。左側は反転する</summary>
        private static readonly (int X, int Y)[][] _frames =
        {
            new[] { (2, 2), (3, 0) },
            new[] { (3, 3), (5, 0) },
        };

        [SerializeField] private GameTuning _tuning;

        private readonly LineRenderer[] _sparks = new LineRenderer[2 * _frames[0].Length];
        private PlayerGun _gun;
        private float _age = float.PositiveInfinity;

        private void Awake()
        {
            _gun = GetComponent<PlayerGun>();
            for (var i = 0; i < _sparks.Length; i++)
            {
                _sparks[i] = GetComponent<LineRenderer>().AddChildLine("Muzzle Spark");
                _sparks[i].sortingOrder = SortingOrder;
                _sparks[i].widthMultiplier = Dot;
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
            if (_age >= _frames.Length * _tuning.SparkFrameTime && _gun.IsStretching)
            {
                _age = 0;
            }
        }

        private void Draw()
        {
            var isShown = _age < _frames.Length * _tuning.SparkFrameTime;
            var frame = _frames[isShown ? Mathf.Min((int)(_age / _tuning.SparkFrameTime), _frames.Length - 1) : 0];
            for (var i = 0; i < _sparks.Length; i++)
            {
                _sparks[i].enabled = isShown;
                var (x, y) = frame[i / 2];
                var side = i % 2 == 0 ? Dot : -Dot;
                _sparks[i].SetShape(new[] { new Vector3((x - 0.5f) * side, y * Dot), new Vector3((x + 0.5f) * side, y * Dot) });
            }
        }
    }
}
