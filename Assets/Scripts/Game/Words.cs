using System.Linq;
using Morshoot.Core;
using Unity.Localization;

namespace Morshoot.Game
{
    /// <summary>画面の言葉を、選んだ言語の翻訳の表から引く。表: Assets/Localization/Resources/</summary>
    public static class Words
    {
        public const string Table = "UI";

        /// <summary>{0} などの場所には、values を順に入れる。</summary>
        public static string Get(string key, params object[] values)
        {
            // 訳し忘れに気づけるよう、表にない言葉は名前のまま出す
            return LocalizationSettings.ResourceDatabase.GetLocalizedString(Table, key, null, values) ?? key;
        }

        public static string Of(GameMode mode)
        {
            return Get($"mode.{mode.ToString().ToLowerInvariant()}");
        }

        /// <summary>次の言語に切り替え、次の起動でも使う。</summary>
        public static void SwitchLanguage()
        {
            var locales = LocalizationSettings.Instance.AvailableLocales.ToList();
            ChosenLanguage.Choose(locales[(locales.IndexOf(LocalizationSettings.SelectedLocale) + 1) % locales.Count]);
        }
    }
}
