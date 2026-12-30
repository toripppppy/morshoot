using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Morshoot.Tests
{
    public class StartupTests
    {
        [UnityTest]
        public IEnumerator 最初のシーンがカメラ付きで起動する()
        {
            yield return SceneManager.LoadSceneAsync("Game");
            yield return null;

            Assert.That(Camera.main, Is.Not.Null);
        }
    }
}
