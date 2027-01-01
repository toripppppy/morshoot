using Morshoot.Game;
using NUnit.Framework;
using UnityEditor;

namespace Morshoot.Tests
{
    /// <summary>対戦だけを走らせても、ほかのテストと同じ準備が効くことを確かめる。</summary>
    public class DuelSetUpTests
    {
        [Test]
        public void 対戦の間もシーンを読むたびの片づけを省く()
        {
            Assert.That(EditorSettings.forceAssetUnloadAndGCOnSceneLoad, Is.False);
        }

        [Test]
        public void 対戦の間も音を消し遊ぶ人の記録と選択から保存先を分ける()
        {
            Assert.That(EditorUtility.audioMasterMute, Is.True, "音が消えていない");
            Assert.That(RecordStore.Key, Is.EqualTo(SeparateRecords.Key));
            Assert.That(ChosenLanguage.Key, Is.EqualTo(SeparateLanguage.Key));
            Assert.That(VolumeStore.Key, Is.EqualTo(SeparateVolume.Key));
            Assert.That(KeyBindings.Key, Is.EqualTo(SeparateKeys.Key));
        }
    }
}
