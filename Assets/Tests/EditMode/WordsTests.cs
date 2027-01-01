using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Morshoot.Core;
using Morshoot.Game;
using NUnit.Framework;
using TMPro;
using Unity.Localization;
using Unity.Localization.Editor;
using Unity.Localization.Providers;
using UnityEngine;

namespace Morshoot.Tests
{
    /// <summary>画面の言葉が、翻訳の表に抜けなく入っていることを確かめる。</summary>
    public class WordsTests
    {
        private static ResourceTableCollection Tables => LocalizationEditorSettings.GetCollections().Single(tables => tables.TableCollectionName == Words.Table);

        [Test]
        public void コードと場面で使う言葉はすべて表にある()
        {
            var code = Directory.GetFiles("Assets/Scripts/Game", "*.cs").SelectMany(path => Regex.Matches(File.ReadAllText(path), "\"([a-z]+(?:\\.[a-z_]+)+)\"")).ToArray();
            var scenes = Directory.GetFiles("Assets/Scenes", "*.unity").SelectMany(path => Regex.Matches(File.ReadAllText(path), @"m_Key: (\S+)")).ToArray();
            Assert.That(code, Is.Not.Empty);
            Assert.That(scenes, Is.Not.Empty);
            var known = Tables.SharedData.Entries.Select(entry => entry.Key).ToArray();
            Assert.That(code.Concat(scenes).Select(match => match.Groups[1].Value).Distinct(), Is.SubsetOf(known));
        }

        [Test]
        public void どの言語にもすべての訳があり差し込む場所の数が同じ()
        {
            Assert.That(LocalizationSettings.Instance.AvailableLocales, Is.Not.Empty);
            foreach (var locale in LocalizationSettings.Instance.AvailableLocales)
            {
                foreach (var entry in Tables.SharedData.Entries)
                {
                    var shown = Value(locale, entry.Key);
                    Assert.That(shown, Is.Not.Null.And.Not.Empty, $"{locale.Code} に {entry.Key} の訳がない");
                    Assert.That(Places(shown), Is.EqualTo(Places(Value(LocalizationSettings.Instance.GetLocale(new LocaleIdentifier("en")), entry.Key))), $"{locale.Code} の {entry.Key}");
                    Assert.That(Tables.SharedData.IsSmart(entry.Id), Is.EqualTo(Places(shown).Length > 0), $"{entry.Key} の差し込みが効かない");
                }
            }
        }

        /// <summary>設定への表の登録は、全テストを通すと空になることがある。名前だけで読める場所に置き、登録に頼らない。</summary>
        [Test]
        public void どの言語の表も名前だけで読み込める()
        {
            Assert.That(LocalizationSettings.ResourceDatabase.AssetProvider.Providers, Has.Some.InstanceOf<ResourceFolderProvider>());
            foreach (var locale in LocalizationSettings.Instance.AvailableLocales)
            {
                Assert.That(Resources.Load<ResourceTable>($"{Words.Table}_{locale.Code}"), Is.SameAs(Tables.GetTable(locale.Identifier)), $"{locale.Code} の表が Resources の直下にない");
            }
        }

        [Test]
        public void 訳に使う文字はすべてフォントに入っている()
        {
            foreach (var locale in LocalizationSettings.Instance.AvailableLocales)
            {
                foreach (var entry in Tables.SharedData.Entries)
                {
                    Assert.That(TMP_Settings.defaultFontAsset.HasCharacters(Value(locale, entry.Key).Replace("\n", ""), out _), Is.True, $"{locale.Code} の {entry.Key} に、フォントにない文字がある。unity command font build で作り直す");
                }
            }
        }

        [Test]
        public void 言葉を引くと値が入りモードの名前も出る()
        {
            Assert.That(Words.Get("stage.name", 7), Does.Contain("7").And.Not.Contain("{"));
            foreach (var mode in new[] { GameMode.Learn, GameMode.Normal, GameMode.Operator, GameMode.Overload })
            {
                Assert.That(Words.Of(mode), Is.Not.Empty.And.Not.Contain("mode."));
            }

            Assert.That(Words.Get("no.such_word"), Is.EqualTo("no.such_word"), "表にない言葉が空になる");
        }

        private static string Value(Locale locale, string key)
        {
            return Tables.GetTable(locale.Identifier).GetEntry<StringEntry>(key)?.Value;
        }

        private static string[] Places(string text)
        {
            return Regex.Matches(text, @"\{\d+\}").Select(match => match.Value).OrderBy(place => place).ToArray();
        }
    }
}
