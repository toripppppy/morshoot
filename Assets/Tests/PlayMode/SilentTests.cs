using NUnit.Framework;
using UnityEditor;

namespace Morshoot.Tests
{
    /// <summary>テストの間だけ、エディタの音を消す。信号音が鳴り続けて、作業の邪魔になるため。</summary>
    [SetUpFixture]
    public class SilentTests
    {
        private bool _wasMuted;

        [OneTimeSetUp]
        public void Mute()
        {
            _wasMuted = EditorUtility.audioMasterMute;
            EditorUtility.audioMasterMute = true;
        }

        [OneTimeTearDown]
        public void Restore()
        {
            EditorUtility.audioMasterMute = _wasMuted;
        }
    }
}
