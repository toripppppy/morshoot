using Morshoot.Core;
using Morshoot.Game;
using NUnit.Framework;
using UnityEngine;

namespace Morshoot.Tests
{
    public class LineShapesTests
    {
        [Test]
        public void 文字の線は同じ場所を折り返さない()
        {
            foreach (var letter in MorseCode.Letters)
            {
                foreach (var stroke in LineShapes.Letter(letter))
                {
                    Assert.That(stroke.Length, Is.GreaterThan(1), $"{letter}");
                    for (var i = 2; i < stroke.Length; i++)
                    {
                        var turn = Vector3.Angle(stroke[i - 1] - stroke[i - 2], stroke[i] - stroke[i - 1]);
                        Assert.That(turn, Is.LessThan(170), $"{letter} の {i - 1} 番目の角");
                    }
                }
            }
        }

        [Test]
        public void 文字を短い線に分けても全体の長さは変わらない()
        {
            foreach (var letter in MorseCode.Letters)
            {
                var whole = 0f;
                foreach (var stroke in LineShapes.Letter(letter))
                {
                    for (var i = 1; i < stroke.Length; i++)
                    {
                        whole += Vector3.Distance(stroke[i - 1], stroke[i]);
                    }
                }

                var total = 0f;
                foreach (var (from, to) in LineShapes.Split(LineShapes.Letter(letter), 0.4f))
                {
                    Assert.That(Vector3.Distance(from, to), Is.InRange(0.01f, 0.401f), $"{letter}");
                    total += Vector3.Distance(from, to);
                }

                Assert.That(total, Is.EqualTo(whole).Within(0.001f), $"{letter}");
            }
        }
    }
}
