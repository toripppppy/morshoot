using System;
using System.Collections.Generic;
using Morshoot.Core;
using UnityEngine;

namespace Morshoot.Game
{
    /// <summary>文字や符号を線で表す。大きさは縦横およそ1で、中心が原点。</summary>
    public static class LineShapes
    {
        /// <summary>文字を作る線の一覧。1本の中で折り返すと線の先が歪むため、分けて描く。</summary>
        public static Vector3[][] Letter(char letter)
        {
            return letter switch
            {
                'E' => new[] { Points(0.4f, 0.5f, -0.35f, 0.5f, -0.35f, -0.5f, 0.4f, -0.5f), Points(-0.35f, 0, 0.25f, 0) },
                'T' => new[] { Points(-0.4f, 0.5f, 0.4f, 0.5f), Points(0, 0.5f, 0, -0.5f) },
                'I' => new[] { Points(-0.2f, 0.5f, 0.2f, 0.5f), Points(0, 0.5f, 0, -0.5f), Points(-0.2f, -0.5f, 0.2f, -0.5f) },
                'A' => new[] { Points(-0.4f, -0.5f, 0, 0.5f, 0.4f, -0.5f), Points(-0.24f, -0.1f, 0.24f, -0.1f) },
                'N' => new[] { Points(-0.35f, -0.5f, -0.35f, 0.5f, 0.35f, -0.5f, 0.35f, 0.5f) },
                'M' => new[] { Points(-0.4f, -0.5f, -0.4f, 0.5f, 0, -0.1f, 0.4f, 0.5f, 0.4f, -0.5f) },
                'S' => new[]
                {
                    Points(0.35f, 0.35f, 0.2f, 0.5f, -0.2f, 0.5f, -0.35f, 0.35f, -0.35f, 0.15f, -0.2f, 0, 0.2f, 0,
                        0.35f, -0.15f, 0.35f, -0.35f, 0.2f, -0.5f, -0.2f, -0.5f, -0.35f, -0.35f),
                },
                'O' => new[]
                {
                    Points(-0.2f, 0.5f, 0.2f, 0.5f, 0.4f, 0.3f, 0.4f, -0.3f, 0.2f, -0.5f, -0.2f, -0.5f, -0.4f, -0.3f,
                        -0.4f, 0.3f, -0.2f, 0.5f),
                },
                'D' => new[] { Points(-0.35f, 0.5f, 0.1f, 0.5f, 0.38f, 0.22f, 0.38f, -0.22f, 0.1f, -0.5f, -0.35f, -0.5f, -0.35f, 0.5f) },
                'K' => new[] { Points(-0.35f, 0.5f, -0.35f, -0.5f), Points(0.35f, 0.5f, -0.35f, -0.1f), Points(-0.1f, 0.11f, 0.38f, -0.5f) },
                'R' => new[]
                {
                    Points(-0.35f, -0.5f, -0.35f, 0.5f, 0.2f, 0.5f, 0.38f, 0.32f, 0.38f, 0.12f, 0.2f, -0.05f, -0.35f, -0.05f),
                    Points(0, -0.05f, 0.38f, -0.5f),
                },
                'U' => new[] { Points(-0.38f, 0.5f, -0.38f, -0.3f, -0.18f, -0.5f, 0.18f, -0.5f, 0.38f, -0.3f, 0.38f, 0.5f) },
                'F' => new[] { Points(0.4f, 0.5f, -0.35f, 0.5f, -0.35f, -0.5f), Points(-0.35f, 0, 0.25f, 0) },
                'G' => new[]
                {
                    Points(0.38f, 0.3f, 0.2f, 0.5f, -0.2f, 0.5f, -0.4f, 0.3f, -0.4f, -0.3f, -0.2f, -0.5f, 0.2f, -0.5f,
                        0.4f, -0.3f, 0.4f, -0.05f, 0.08f, -0.05f),
                },
                'H' => new[] { Points(-0.35f, 0.5f, -0.35f, -0.5f), Points(0.35f, 0.5f, 0.35f, -0.5f), Points(-0.35f, 0, 0.35f, 0) },
                'L' => new[] { Points(-0.35f, 0.5f, -0.35f, -0.5f, 0.38f, -0.5f) },
                'W' => new[] { Points(-0.4f, 0.5f, -0.22f, -0.5f, 0, 0.2f, 0.22f, -0.5f, 0.4f, 0.5f) },
                'B' => new[]
                {
                    Points(0.2f, 0, 0.4f, -0.15f, 0.4f, -0.35f, 0.2f, -0.5f, -0.35f, -0.5f, -0.35f, 0.5f, 0.18f, 0.5f,
                        0.35f, 0.35f, 0.35f, 0.15f, 0.18f, 0),
                    Points(-0.35f, 0, 0.2f, 0),
                },
                'C' => new[] { Points(0.38f, 0.3f, 0.2f, 0.5f, -0.2f, 0.5f, -0.4f, 0.3f, -0.4f, -0.3f, -0.2f, -0.5f, 0.2f, -0.5f, 0.38f, -0.3f) },
                'P' => new[] { Points(-0.35f, -0.5f, -0.35f, 0.5f, 0.2f, 0.5f, 0.38f, 0.32f, 0.38f, 0.1f, 0.2f, -0.08f, -0.35f, -0.08f) },
                'V' => new[] { Points(-0.4f, 0.5f, 0, -0.5f, 0.4f, 0.5f) },
                'Y' => new[] { Points(-0.4f, 0.5f, 0, 0, 0.4f, 0.5f), Points(0, 0, 0, -0.5f) },
                'J' => new[] { Points(0.3f, 0.5f, 0.3f, -0.3f, 0.1f, -0.5f, -0.15f, -0.5f, -0.35f, -0.3f) },
                'Q' => new[]
                {
                    Points(-0.2f, 0.5f, 0.2f, 0.5f, 0.4f, 0.3f, 0.4f, -0.3f, 0.2f, -0.5f, -0.2f, -0.5f, -0.4f, -0.3f,
                        -0.4f, 0.3f, -0.2f, 0.5f),
                    Points(0.05f, -0.12f, 0.42f, -0.5f),
                },
                'X' => new[] { Points(-0.38f, 0.5f, 0.38f, -0.5f), Points(0.38f, 0.5f, -0.38f, -0.5f) },
                'Z' => new[] { Points(-0.38f, 0.5f, 0.38f, 0.5f, -0.38f, -0.5f, 0.38f, -0.5f) },
                _ => throw new ArgumentOutOfRangeException(nameof(letter), letter, "形が決まっていない文字"),
            };
        }

        /// <summary>折れ線を、max 以下の長さのまっすぐな線に分ける。</summary>
        public static List<(Vector3 From, Vector3 To)> Split(Vector3[][] strokes, float max)
        {
            var pieces = new List<(Vector3, Vector3)>();
            foreach (var stroke in strokes)
            {
                for (var i = 1; i < stroke.Length; i++)
                {
                    var count = Mathf.CeilToInt(Vector3.Distance(stroke[i - 1], stroke[i]) / max);
                    for (var j = 0; j < count; j++)
                    {
                        pieces.Add((Vector3.Lerp(stroke[i - 1], stroke[i], (float)j / count), Vector3.Lerp(stroke[i - 1], stroke[i], (float)(j + 1) / count)));
                    }
                }
            }

            return pieces;
        }

        /// <summary>短点は点、長点は横線。LineView.SetSymbol で描くと、短点は丸になる。</summary>
        public static Vector3[] Symbol(MorseSymbol symbol)
        {
            var half = symbol == MorseSymbol.Dot ? 0.01f : 0.5f;
            return Points(-half, 0, half, 0);
        }

        /// <summary>誤りを示す斜線</summary>
        public static Vector3[] Slash()
        {
            return Points(-0.5f, -0.6f, 0.5f, 0.6f);
        }

        /// <summary>敵の弾</summary>
        public static Vector3[] Diamond()
        {
            return Points(0, 0.5f, 0.5f, 0, 0, -0.5f, -0.5f, 0, 0, 0.5f);
        }

        /// <summary>自機。電鍵を載せた戦闘機で、つまみの丸の中心が原点。丸は Circle で別に描く。順に、機体、両翼、翼の下の装備</summary>
        public static Vector3[][] Ship()
        {
            return new[]
            {
                Points(-0.101f, 0, -0.119f, -0.019f, -0.126f, -0.091f, -0.133f, -0.175f, -0.147f, -0.201f, -0.147f, -0.305f, -0.119f, -0.331f, -0.077f, -0.331f, -0.042f, -0.299f, 0.042f, -0.299f, 0.077f, -0.331f, 0.119f, -0.331f, 0.147f, -0.305f, 0.147f, -0.201f, 0.133f, -0.175f, 0.126f, -0.091f, 0.119f, -0.019f, 0.101f, 0),
                Points(-0.126f, -0.091f, -0.175f, -0.104f, -0.273f, -0.149f, -0.315f, -0.195f, -0.315f, -0.227f, -0.287f, -0.267f, -0.231f, -0.214f, -0.147f, -0.201f),
                Points(0.126f, -0.091f, 0.175f, -0.104f, 0.273f, -0.149f, 0.315f, -0.195f, 0.315f, -0.227f, 0.287f, -0.267f, 0.231f, -0.214f, 0.147f, -0.201f),
                Points(-0.287f, -0.267f, -0.175f, -0.267f, -0.175f, -0.208f),
                Points(0.287f, -0.267f, 0.175f, -0.267f, 0.175f, -0.208f),
            };
        }

        /// <summary>自機のつまみの柄。太い線の十字で描く</summary>
        public static Vector3[][] ShipLever()
        {
            return new[] { Points(0, -0.1f, 0, -0.265f), Points(-0.08f, -0.16f, 0.08f, -0.16f) };
        }

        /// <summary>直径1の丸。始点と終点は重ねないため、loop で閉じて描く</summary>
        public static Vector3[] Circle()
        {
            var points = new Vector3[24];
            for (var i = 0; i < points.Length; i++)
            {
                var angle = 2 * Mathf.PI * i / points.Length;
                points[i] = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle)) / 2;
            }

            return points;
        }

        /// <summary>縦に長い稲妻。中心が原点</summary>
        public static Vector3[] Lightning(float height)
        {
            const float Step = 0.6f;
            const float Width = 0.12f;
            var points = new Vector3[Mathf.CeilToInt(height / Step) + 1];
            for (var i = 0; i < points.Length; i++)
            {
                points[i] = new Vector3(i % 2 == 0 ? Width : -Width, (height / 2) - (height * i / (points.Length - 1)));
            }

            return points;
        }

        /// <summary>次に打つ文字を指す、下向きの山形</summary>
        public static Vector3[] Pointer()
        {
            return Points(-0.18f, 0.12f, 0, -0.06f, 0.18f, 0.12f);
        }

        private static Vector3[] Points(params float[] xy)
        {
            var points = new Vector3[xy.Length / 2];
            for (var i = 0; i < points.Length; i++)
            {
                points[i] = new Vector3(xy[2 * i], xy[(2 * i) + 1]);
            }

            return points;
        }
    }
}
