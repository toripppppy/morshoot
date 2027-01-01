namespace Morshoot.Core
{
    /// <summary>お手本の出し方と、弾幕の激しさが違う遊び方。仕様: docs/core/04-stage-and-progression.md</summary>
    public enum GameMode
    {
        /// <summary>いつもお手本を出す</summary>
        Learn,

        /// <summary>慣れた文字からお手本を消す</summary>
        Normal,

        /// <summary>お手本を一切出さない</summary>
        Operator,

        /// <summary>お手本を一切出さず、弾幕も激しい。OPERATOR の最後のステージをクリアすると選べる</summary>
        Overload,
    }

    public static class GameModes
    {
        /// <summary>お手本を一切出さないモードなら true</summary>
        public static bool NeverShowsCode(this GameMode mode)
        {
            return mode is GameMode.Operator or GameMode.Overload;
        }
    }
}
