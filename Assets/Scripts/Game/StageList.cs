using System.Collections.Generic;
using System.Linq;
using Morshoot.Core;
using UnityEngine;

namespace Morshoot.Game
{
    /// <summary>遊べるステージの一覧。index は STAGE 1 を0とする。</summary>
    [CreateAssetMenu(menuName = "Morshoot/Stage List")]
    public sealed class StageList : ScriptableObject
    {
        [Tooltip("STAGE 1 から順に並べた出現表")]
        [SerializeField] private TextAsset[] _stages = { };

        [Tooltip("OVERLOAD で重ねる弾幕。STAGE 1 から順に並べる")]
        [SerializeField] private TextAsset[] _barrages = { };

        public int Count => _stages.Length;

        public StageScript Load(int index)
        {
            return StageScript.Parse(_stages[index].text);
        }

        /// <summary>このモードで遊ぶ出現表。OVERLOAD では、弾幕を激しいものに替える。</summary>
        public StageScript Load(int index, GameMode mode)
        {
            var script = Load(index);
            return mode == GameMode.Overload && index < _barrages.Length ? script.WithBarrage(_barrages[index].text) : script;
        }

        /// <summary>そのステージより前に出た文字</summary>
        public IEnumerable<char> LettersBefore(int index)
        {
            return Enumerable.Range(0, index).SelectMany(i => Load(i).Letters).Distinct();
        }
    }
}
