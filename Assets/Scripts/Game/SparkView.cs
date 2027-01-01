using UnityEngine;

namespace Morshoot.Game
{
    /// <summary>
    /// 撃ったときに、つまみの丸の周りから散る、電鍵の火花。本編とタイトルで使う。
    /// ドット絵のように、大きな粒を2コマだけ切り替え、動きの間を補わない。弾の通り道と当たり判定の丸には重ねない。
    /// </summary>
    public sealed class SparkView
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

        private readonly LineRenderer[] _sparks = new LineRenderer[2 * _frames[0].Length];

        /// <summary>ship の子に粒を足す。size は、線の太さの倍率</summary>
        public SparkView(LineRenderer ship, float size = 1)
        {
            for (var i = 0; i < _sparks.Length; i++)
            {
                _sparks[i] = ship.AddChildLine("Muzzle Spark");
                _sparks[i].sortingOrder = SortingOrder;
                _sparks[i].widthMultiplier = Dot * size;
                _sparks[i].enabled = false;
            }
        }

        /// <summary>撃ってから age 秒後に、もう消えていれば true</summary>
        public static bool IsOver(float age, float frameTime)
        {
            return age >= _frames.Length * frameTime;
        }

        /// <summary>撃ってから age 秒後の姿を描く。消えた後なら隠す。</summary>
        public void Draw(float age, float frameTime)
        {
            var isShown = !IsOver(age, frameTime);
            var frame = _frames[isShown ? Mathf.Min((int)(age / frameTime), _frames.Length - 1) : 0];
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
