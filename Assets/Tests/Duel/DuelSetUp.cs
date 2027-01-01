using NUnit.Framework;

// 始まりと終わりの準備は、アセンブリごとに働く。対戦だけを走らせても、音を消し、遊ぶ人の記録と選択を書き換えないようにする
namespace Morshoot.Tests
{
    [SetUpFixture]
    public sealed class SilentDuel : SilentTests
    {
    }

    [SetUpFixture]
    public sealed class QuickDuelLoads : QuickSceneLoads
    {
    }

    [SetUpFixture]
    public sealed class SeparateDuelRecords : SeparateRecords
    {
    }

    [SetUpFixture]
    public sealed class SeparateDuelLanguage : SeparateLanguage
    {
    }

    [SetUpFixture]
    public sealed class SeparateDuelVolume : SeparateVolume
    {
    }

    [SetUpFixture]
    public sealed class SeparateDuelKeys : SeparateKeys
    {
    }
}
