using Morshoot.Game;
using NUnit.Framework;
using Unity.Localization;
using UnityEngine;

namespace Morshoot.Tests
{
    /// <summary>テストの間だけ、英語に固定し、選んだ言語の保存先を分ける。遊ぶ人が選んだ言語を書き換えないため。</summary>
    [SetUpFixture]
    public class SeparateLanguage
    {
        public const string Key = "Language PlayMode Tests";

        private Locale _selected;

        /// <summary>何も選んでいない英語の状態に戻す。</summary>
        public static void Clear()
        {
            Assert.That(ChosenLanguage.Key, Is.EqualTo(Key), "テストの始めに、保存先が分かれていない");
            Reset();
        }

        public static void Select(string code)
        {
            LocalizationSettings.SelectedLocale = LocalizationSettings.Instance.GetLocale(new LocaleIdentifier(code));
        }

        private static void Reset()
        {
            PlayerPrefs.DeleteKey(Key);
            ChosenLanguage.Key = Key;
            Select("en");
        }

        [OneTimeSetUp]
        public void Separate()
        {
            _selected = LocalizationSettings.SelectedLocale;
            Reset();
        }

        [OneTimeTearDown]
        public void Restore()
        {
            LocalizationSettings.SelectedLocale = _selected;
            PlayerPrefs.DeleteKey(Key);
            ChosenLanguage.Key = null;
        }
    }
}
