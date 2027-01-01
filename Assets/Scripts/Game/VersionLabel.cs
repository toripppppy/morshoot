using TMPro;
using UnityEngine;

namespace Morshoot.Game
{
    /// <summary>ゲームのバージョンを出す。番号は Project Settings の Version で決める。仕様: docs/core/05-presentation.md「タイトル」</summary>
    [RequireComponent(typeof(TMP_Text))]
    public sealed class VersionLabel : MonoBehaviour
    {
        private void Awake()
        {
            GetComponent<TMP_Text>().text = "ver." + Application.version;
        }
    }
}
