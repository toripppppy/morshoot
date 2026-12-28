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
    }
}
