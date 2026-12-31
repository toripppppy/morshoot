using UnityEngine;
using UnityEngine.InputSystem;

namespace Morshoot.Tests
{
    /// <summary>
    /// 画面の動きを確かめるテストの土台。1フレームに進む時間を一定にし、実行環境が引っかかっても結果を変えない。
    /// 実際の時間で確かめるテストには使わない。
    /// </summary>
    public abstract class SteadyInputTestFixture : InputTestFixture
    {
        private int _vSyncCount;

        public override void Setup()
        {
            base.Setup();
            Time.captureDeltaTime = 1 / 60f;

            // 1フレームに進む時間は決めてあるため、画面の更新を待たずに速く終える
            _vSyncCount = QualitySettings.vSyncCount;
            QualitySettings.vSyncCount = 0;
        }

        public override void TearDown()
        {
            QualitySettings.vSyncCount = _vSyncCount;
            Time.captureDeltaTime = 0;
            base.TearDown();
        }
    }
}
