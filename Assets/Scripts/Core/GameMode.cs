namespace Morshoot.Core
{
    /// <summary>お手本の出し方が違う遊び方。仕様: docs/core/04-stage-and-progression.md</summary>
    public enum GameMode
    {
        /// <summary>いつもお手本を出す</summary>
        Learn,

        /// <summary>慣れた文字からお手本を消す</summary>
        Normal,

        /// <summary>お手本を一切出さない</summary>
        Operator,
    }
}
