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

        public int Count => _stages.Length;

        public StageScript Load(int index)
        {
            return StageScript.Parse(_stages[index].text);
        }

        /// <summary>そのステージより前に出た文字</summary>
        public IEnumerable<char> LettersBefore(int index)
        {
            return Enumerable.Range(0, index).SelectMany(i => Load(i).Letters).Distinct();
        }
    }
}
