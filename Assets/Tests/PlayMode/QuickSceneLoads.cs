using NUnit.Framework;
using UnityEditor;

namespace Morshoot.Tests
{
    /// <summary>
    /// テストの間だけ、シーンを読むたびに Unity が行う片づけ(使わないアセットの解放と GC)を省く。
    /// テストはシーンを何百回も読み、片づけが時間の半分以上を占めるため。
    /// </summary>
    [SetUpFixture]
    public class QuickSceneLoads
    {
        private bool _wasForced;

        [OneTimeSetUp]
        public void Skip()
        {
            _wasForced = EditorSettings.forceAssetUnloadAndGCOnSceneLoad;
            EditorSettings.forceAssetUnloadAndGCOnSceneLoad = false;

            // テストを途中で止めると Restore が呼ばれない。切れたまま、プロジェクトの設定に保存されるのを防ぐ
            EditorApplication.playModeStateChanged += RestoreAfterPlay;
        }

        [OneTimeTearDown]
        public void Restore()
        {
            EditorApplication.playModeStateChanged -= RestoreAfterPlay;
            EditorSettings.forceAssetUnloadAndGCOnSceneLoad = _wasForced;
        }

        private void RestoreAfterPlay(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.EnteredEditMode)
            {
                Restore();
            }
        }
    }
}
