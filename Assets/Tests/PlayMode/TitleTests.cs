using System.Collections;
using Morshoot.Game;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Morshoot.Tests
{
    /// <summary>タイトルの見せ方を、実際のシーンで確かめる。ボタンの操作は MenuTests で確かめる。</summary>
    public class TitleTests : SteadyInputTestFixture
    {
        [UnityTest]
        public IEnumerator バージョンは右下に出てボタンと重ならない()
        {
            yield return SceneManager.LoadSceneAsync("Menu");
            yield return null;
            var text = Object.FindAnyObjectByType<VersionLabel>().GetComponent<TMP_Text>();
            Assert.That(text.text, Is.EqualTo("ver." + Application.version));
            Assert.That(text.text, Does.StartWith("ver.demo."), "Demo 版と分かる");

            text.ForceMeshUpdate();
            Vector2 min = text.transform.TransformPoint(text.textBounds.min);
            Vector2 max = text.transform.TransformPoint(text.textBounds.max);
            Assert.That(min.x > Screen.width * 0.7f && min.y > 0 && max.x < Screen.width && max.y < Screen.height * 0.1f, Is.True, $"{min} {max}");
            var corners = new Vector3[4];
            foreach (var button in Object.FindObjectsByType<MenuButton>())
            {
                ((RectTransform)button.transform).GetWorldCorners(corners);
                Assert.That(corners[2].x < min.x || corners[0].y > max.y, Is.True, button.Label);
            }
        }
    }
}
