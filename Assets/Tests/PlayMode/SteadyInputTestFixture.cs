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
        public override void Setup()
        {
            base.Setup();
            Time.captureDeltaTime = 1 / 60f;
        }

        public override void TearDown()
        {
            Time.captureDeltaTime = 0;
            base.TearDown();
        }
    }
}
