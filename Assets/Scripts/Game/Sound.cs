namespace Morshoot.Game
{
    /// <summary>効果音の種類。音のファイルは SoundPlayer のプレハブで決める。</summary>
    public enum Sound
    {
        /// <summary>文字レベルの敵を倒した</summary>
        LetterBreak,

        /// <summary>単語レベルの敵を、すべて倒した</summary>
        WordBreak,

        /// <summary>ボスを倒した</summary>
        BossBreak,

        /// <summary>壁を壊した</summary>
        WallBreak,

        /// <summary>正しい弾が敵に着いた</summary>
        AttackCorrect,

        /// <summary>誤った弾が敵に着いたか、壁のブロックに弾かれた</summary>
        AttackMiss,

        /// <summary>自機が被弾した</summary>
        PlayerDamaged,

        /// <summary>ゲームを始めるボタンを決定した</summary>
        MenuStart,

        /// <summary>ほかのボタンを決定した</summary>
        MenuClick,

        /// <summary>メニューで前の画面へ戻ったか、ゲームを Esc で離れた</summary>
        MenuBack,

        /// <summary>単語の途中の文字を倒した。倒した数が増えるほど高い音になる</summary>
        WordCombo1,
        WordCombo2,
        WordCombo3,
        WordCombo4,
        WordCombo5,
        WordCombo6,
        WordCombo7,
    }
}
