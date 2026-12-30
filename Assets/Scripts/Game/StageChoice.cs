using Unity.Scripting.LifecycleManagement;

namespace Morshoot.Game
{
    /// <summary>選んだステージを、シーンをまたいで伝える。何も選ばなければ STAGE 1 になる。</summary>
    [AutoStaticsCleanup]
    public static partial class StageChoice
    {
        /// <summary>STAGE 1 を0とする番号</summary>
        public static int Index { get; set; }
    }
}
