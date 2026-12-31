using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Morshoot.Tests
{
    /// <summary>画面の文字が、選んだフォントで欠けずに出ることを確かめる。</summary>
    public class FontTests : SteadyInputTestFixture
    {
        [UnityTest]
        public IEnumerator どの場面の文字も選んだフォントで出す([Values("Menu", "Game")] string scene)
        {
            yield return SceneManager.LoadSceneAsync(scene);
            yield return null;
            Assert.That(Object.FindObjectsByType<UnityEngine.UI.Text>(FindObjectsInactive.Include), Is.Empty, "旧式の文字が残っている");

            var texts = Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include);
            Assert.That(texts, Is.Not.Empty);
            foreach (var text in texts)
            {
                Assert.That(text.font.name, Is.EqualTo("DotGothic16-Regular SDF"), text.name);
                Assert.That(text.font.HasCharacters(text.text.Replace("\n", ""), out var missing), Is.True, $"{text.name} に出せない文字がある: {string.Concat((missing ?? new()).Select(code => (char)code))}");
            }
        }

        // 再生中は TMP が切れた参照を補うため、保存されている内容で確かめる
        [Test]
        public void 保存された文字はフォントの材質を正しく指す([Values("Assets/Scenes/Menu.unity", "Assets/Scenes/Game.unity", "Assets/Prefabs/MenuButton.prefab")] string path)
        {
            var material = TMP_Settings.defaultFontAsset.material;
            Assert.That(AssetDatabase.TryGetGUIDAndLocalFileIdentifier(material, out var guid, out long id), Is.True);
            var saved = File.ReadAllLines(path).Where(line => line.TrimStart().StartsWith("m_sharedMaterial:")).Select(line => line.Trim()).ToArray();
            Assert.That(saved, Is.Not.Empty.And.All.EqualTo($"m_sharedMaterial: {{fileID: {id}, guid: {guid}, type: 2}}"));
        }

        [Test]
        public void 英数字と記号とかなはすべてフォントに入っている()
        {
            var font = TMP_Settings.defaultFontAsset;
            Assert.That(font.name, Is.EqualTo("DotGothic16-Regular SDF"));
            foreach (var (first, last) in new[] { (' ', '~'), ('ぁ', 'ゖ'), ('ァ', 'ヺ') })
            {
                var all = string.Concat(Enumerable.Range(first, last - first + 1).Select(code => (char)code));
                Assert.That(font.HasCharacters(all, out _), Is.True, $"{first} から {last} までに、欠けた文字がある");
            }

            Assert.That(font.HasCharacters("　、。・「」『』（）！？：ー−―…〜×→←↑↓", out _), Is.True);
        }
    }
}
