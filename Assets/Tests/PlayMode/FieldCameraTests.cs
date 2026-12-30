using System.Collections;
using System.Linq;
using Morshoot.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Morshoot.Tests
{
    public class FieldCameraTests
    {
        [TestCase(16f / 9)]
        [TestCase(1)]
        [TestCase(3f / 4)]
        [TestCase(9f / 16)]
        public void どの画面比でも領域がぴったり収まる(float aspect)
        {
            var field = new Vector2(9, 12);

            var height = FieldCamera.SizeToFit(field, aspect) * 2;
            var width = height * aspect;

            Assert.That(height, Is.GreaterThanOrEqualTo(field.y - 0.001f));
            Assert.That(width, Is.GreaterThanOrEqualTo(field.x - 0.001f));
            Assert.That(Mathf.Min(height - field.y, width - field.x), Is.Zero.Within(0.001f));
        }

        [UnityTest]
        public IEnumerator シーンでは画面比が変わっても枠線の全体が映る()
        {
            yield return SceneManager.LoadSceneAsync("Game");
            yield return null;
            var camera = Camera.main;
            var line = Object.FindAnyObjectByType<FieldFrame>().GetComponent<LineRenderer>();
            var corners = new Vector3[line.positionCount];
            line.GetPositions(corners);

            var field = Resources.FindObjectsOfTypeAll<GameTuning>().Single().Field;
            Assert.That(corners.Select(c => (Vector2)c), Is.EquivalentTo(new[]
            {
                field.min, field.max, new Vector2(field.xMin, field.yMax), new Vector2(field.xMax, field.yMin),
            }));

            foreach (var aspect in new[] { 16f / 9, 3f / 4, 9f / 16 })
            {
                camera.aspect = aspect;
                yield return null;

                foreach (var corner in corners)
                {
                    var view = camera.WorldToViewportPoint(corner);
                    Assert.That(view.x, Is.InRange(0, 1), $"画面比 {aspect}");
                    Assert.That(view.y, Is.InRange(0, 1), $"画面比 {aspect}");
                }
            }
        }
    }
}
