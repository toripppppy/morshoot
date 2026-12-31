using System;
using Unity.Localization;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Morshoot.Game
{
    /// <summary>
    /// 遊ぶ人がボタンで選んだ言語を残し、次の起動で使う。
    /// 標準の PlayerPrefLocaleSelector は、エディタで再生を止めたときに戻る言語まで保存し、選んだ言語を消してしまう。
    /// </summary>
    [Serializable]
    [AutoStaticsCleanup]
    public sealed partial class ChosenLanguage : IStartupLocaleSelector
    {
        private const string DefaultKey = "Language";

        private static string _key;

        /// <summary>保存先の名前。テストは、遊ぶ人の選択に触れないよう別の名前にする。null で元に戻す。</summary>
        public static string Key
        {
            get => _key ?? DefaultKey;
            set => _key = value;
        }

        public static void Choose(Locale locale)
        {
            PlayerPrefs.SetString(Key, locale.Code);
            PlayerPrefs.Save();
            LocalizationSettings.SelectedLocale = locale;
        }

        /// <summary>選んだ言語。まだ選んでいなければ null で、OS の言語に任せる。</summary>
        public Locale GetStartupLocale(LocalizationSettings settings)
        {
            var code = PlayerPrefs.GetString(Key);
            return code == "" ? null : settings.GetLocale(new LocaleIdentifier(code));
        }
    }
}
