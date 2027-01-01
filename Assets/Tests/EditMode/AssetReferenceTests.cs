using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Morshoot.Tests
{
    /// <summary>
    /// シーン、プレハブ、自作の設定アセットの参照を、ゲームを動かさずに調べる。
    /// Unity やパッケージが持つ設定アセットは、こちらで直せないため対象にしない。
    /// </summary>
    public class AssetReferenceTests
    {
        private const string Project = "Assets";

        /// <summary>空のままでよい欄</summary>
        private static readonly string[] _mayBeEmpty =
        {
            // シーンに置いたときに設定する。シーンの側で、空でないことを調べる
            "Assets/Prefabs/Player.prefab/Player: PlayerGun._spawner",
            "Assets/Prefabs/Player.prefab/Player: PlayerBody._spawner",
            "Assets/Prefabs/Player.prefab/Player: PlayerBody._shots",

            // メニューの曲は未定
            "Assets/Sounds/Resources/Sound Player.prefab/Sound Player: SoundPlayer._menuMusic",
        };

        private readonly List<string> _broken = new();
        private readonly List<string> _empty = new();
        private int _scenes;
        private int _prefabs;
        private int _settings;

        [OneTimeSetUp]
        public void ReadAll()
        {
            foreach (var path in PathsOf("t:Scene"))
            {
                // 開いているシーンに触れずに読む。壊れ方によっては、ここで Unity がエラーを出し、テストが失敗する
                var scene = EditorSceneManager.OpenPreviewScene(path);
                try
                {
                    foreach (var root in scene.GetRootGameObjects())
                    {
                        Read(root, path);
                    }
                }
                finally
                {
                    EditorSceneManager.ClosePreviewScene(scene);
                }

                _scenes++;
            }

            foreach (var path in PathsOf("t:Prefab"))
            {
                Read(AssetDatabase.LoadAssetAtPath<GameObject>(path), path);
                _prefabs++;
            }

            foreach (var path in PathsOf("t:ScriptableObject"))
            {
                var asset = AssetDatabase.LoadMainAssetAtPath(path);
                if (asset != null && IsOurs(asset))
                {
                    Read(asset, path);
                    _settings++;
                }
            }
        }

        [Test]
        public void シーンとプレハブと設定を読めている()
        {
            Assert.That(_scenes, Is.GreaterThanOrEqualTo(EditorBuildSettings.scenes.Length).And.GreaterThan(0));
            Assert.That(_prefabs, Is.GreaterThan(0));
            Assert.That(_settings, Is.GreaterThan(0));
        }

        [Test]
        public void 消えたスクリプトやアセットを指す参照がない()
        {
            Assert.That(_broken, Is.Empty, string.Join("\n", _broken));
        }

        [Test]
        public void 自作のスクリプトの欄とボタンの呼ぶ相手に設定し忘れがない()
        {
            var forgotten = _empty.Except(_mayBeEmpty).ToArray();
            Assert.That(forgotten, Is.Empty, $"空のままでよい欄なら、理由を添えて _mayBeEmpty に足す\n{string.Join("\n", forgotten)}");
        }

        private void Read(GameObject root, string path)
        {
            foreach (var child in root.GetComponentsInChildren<Transform>(true))
            {
                var place = $"{path}/{child.name}";
                if (PrefabUtility.IsPrefabAssetMissing(child.gameObject))
                {
                    _broken.Add($"{place}: もとのプレハブがない");
                }

                foreach (var component in child.GetComponents<Component>())
                {
                    if (component == null)
                    {
                        _broken.Add($"{place}: スクリプトがない");
                    }
                    else
                    {
                        Read(component, place);
                    }
                }
            }
        }

        private void Read(Object owner, string place)
        {
            using var serialized = new SerializedObject(owner);
            using var property = serialized.GetIterator();
            while (property.Next(true))
            {
                // 値がないのに番号が残っていれば、指す先が消えている
                if (IsNull(property) && property.objectReferenceEntityIdValue != default)
                {
                    _broken.Add(Name(owner, place, property));
                }
            }

            // Inspector に出る欄だけを見る。Unity が内部で使う欄は、空が普通
            var isOurs = IsOurs(owner);
            property.Reset();
            while (property.NextVisible(true))
            {
                if (IsNull(property) && property.objectReferenceEntityIdValue == default && (isOurs || IsEventTarget(property)))
                {
                    _empty.Add(Name(owner, place, property));
                }
            }
        }

        private static IEnumerable<string> PathsOf(string filter)
        {
            return AssetDatabase.FindAssets(filter, new[] { Project }).Select(AssetDatabase.GUIDToAssetPath).Distinct();
        }

        private static bool IsNull(SerializedProperty property)
        {
            return property.propertyType == SerializedPropertyType.ObjectReference && property.objectReferenceValue == null;
        }

        /// <summary>ボタンなどの、押したときに呼ぶ相手。Unity の部品でも、空なら何も起きない。</summary>
        private static bool IsEventTarget(SerializedProperty property)
        {
            return property.propertyPath.Contains("m_PersistentCalls") && property.name == "m_Target";
        }

        private static bool IsOurs(Object owner)
        {
            return owner.GetType().Assembly.GetName().Name.StartsWith("Morshoot.");
        }

        private static string Name(Object owner, string place, SerializedProperty property)
        {
            return $"{place}: {owner.GetType().Name}.{property.propertyPath}";
        }
    }
}
