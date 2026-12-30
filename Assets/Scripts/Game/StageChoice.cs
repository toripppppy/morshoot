using Morshoot.Core;
using Unity.Scripting.LifecycleManagement;

namespace Morshoot.Game
{
    /// <summary>選んだモードとステージを、シーンをまたいで伝える。何も選ばなければ NORMAL の STAGE 1 になる。</summary>
    [AutoStaticsCleanup]
    public static partial class StageChoice
    {
        /// <summary>チュートリアルを表す Index</summary>
        public const int Tutorial = -1;

        public static bool IsTutorial => Index == Tutorial;

        /// <summary>STAGE 1 を0とする番号。チュートリアルなら Tutorial</summary>
        public static int Index { get; set; }

        /// <summary>難易度選択で選んだモード。まだ選んでいなければ null</summary>
        public static GameMode? ChosenMode { get; set; }

        /// <summary>これから遊ぶモード。チュートリアルは、選んだモードに関わらず LEARN と同じにする</summary>
        public static GameMode Mode => IsTutorial ? GameMode.Learn : ChosenMode ?? GameMode.Normal;
    }
}
