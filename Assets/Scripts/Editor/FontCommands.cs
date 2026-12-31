using System.IO;
using System.Linq;
using Morshoot.Game;
using TMPro;
using Unity.Localization;
using Unity.Localization.Editor;
using Unity.Pipeline.Commands;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace Morshoot.EditorTools
{
    /// <summary>画面の文字のフォントを作る Unity CLI のコマンド。使い方: docs/core/06-development.md</summary>
    internal static class FontCommands
    {
        private const string SourcePath = "Assets/Fonts/DotGothic16-Regular.ttf";
        private const string AssetPath = "Assets/Fonts/DotGothic16-Regular SDF.asset";

        // 中の名前がファイル名と同じになるため、フォルダだけを変える
        private const string TemporaryPath = "Assets/DotGothic16-Regular SDF.asset";

        // 16x16 の点で描かれた字形なので、点の境目がぼやけないよう16の倍数にする
        private const int PointSize = 48;
        private const int Padding = 5;
        private const int AtlasWidth = 2048;
        private const int AtlasHeight = 1024;

        private const string Symbols = "　、。・「」『』（）！？：ー−―…〜×→←↑↓";

        [CliGroupCommand("font", "画面で使う文字だけを入れたフォントを作り直す。", Effect = CommandEffect.Destructive)]
        internal static ExitCode Build(CommandContext cmd)
        {
            var characters = Characters();
            var font = TMP_FontAsset.CreateFontAsset(
                AssetDatabase.LoadAssetAtPath<Font>(SourcePath), PointSize, Padding, GlyphRenderMode.SDFAA, AtlasWidth, AtlasHeight, AtlasPopulationMode.Dynamic, false);
            if (!font.TryAddCharacters(characters, out var missing))
            {
                cmd.Log.Error($"フォントにないか、アトラスに収まらない文字: {missing}");
                return ExitCode.InvalidUsage;
            }

            font.atlasPopulationMode = AtlasPopulationMode.Static;
            SetLines(font);
            Save(font);
            cmd.Result.WriteRecord(new { path = AssetPath, characters = characters.Length });
            return ExitCode.Success;
        }

        /// <summary>英数字、記号、かなのすべてと、翻訳の表に出る文字</summary>
        internal static string Characters()
        {
            var words = LocalizationEditorSettings.GetCollection(Words.Table).Tables
                .SelectMany(table => table.Entries.OfType<StringEntry>()).SelectMany(entry => entry.Value).Where(letter => letter != '\n');
            return string.Concat((Range(' ', '~') + Range('ぁ', 'ゖ') + Range('ァ', 'ヺ') + Symbols).Concat(words).Distinct());
        }

        private static string Range(char first, char last)
        {
            return string.Concat(Enumerable.Range(first, last - first + 1).Select(code => (char)code));
        }

        // もとの行の高さは文字の1.45倍で、2行以上が間延びする。英語だけのときと同じ詰まり方にする
        private static void SetLines(TMP_FontAsset font)
        {
            var face = font.faceInfo;
            face.ascentLine = PointSize * 0.92f;
            face.descentLine = PointSize * -0.2f;
            face.lineHeight = PointSize * 1.15f;
            font.faceInfo = face;
        }

        // 場面からの参照が切れないよう、.meta と、材質とアトラスの番号を残して、中身だけを入れ替える
        private static void Save(TMP_FontAsset font)
        {
            AssetDatabase.CreateAsset(font, TemporaryPath);
            font.material.name = font.name + " Material";
            font.atlasTexture.name = font.name + " Atlas";
            AssetDatabase.AddObjectToAsset(font.material, font);
            AssetDatabase.AddObjectToAsset(font.atlasTexture, font);
            AssetDatabase.SaveAssets();
            var text = File.ReadAllText(TemporaryPath);
            var old = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetPath);
            if (old != null)
            {
                text = text.Replace(Id(font.material), Id(old.material)).Replace(Id(font.atlasTexture), Id(old.atlasTexture));
            }

            File.WriteAllText(AssetPath, text);
            AssetDatabase.DeleteAsset(TemporaryPath);
            AssetDatabase.ImportAsset(AssetPath, ImportAssetOptions.ForceUpdate);
        }

        /// <summary>ファイルの中での番号。場面は、これで材質を指す。</summary>
        private static string Id(Object part)
        {
            AssetDatabase.TryGetGUIDAndLocalFileIdentifier(part, out _, out long id);
            return id.ToString();
        }
    }
}
