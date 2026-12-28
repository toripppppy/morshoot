using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using Morshoot.Game;
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Morshoot.EditorTools
{
    /// <summary>
    /// GameTuning の数値を名前で読み書きする。Set はメモリ上の値だけを変え、Save で選んだ値だけをファイルに書く。
    /// </summary>
    public sealed class TuningStore
    {
        private readonly GameTuning _tuning;
        private readonly FieldInfo[] _fields;

        public TuningStore(GameTuning tuning)
        {
            _tuning = tuning;
            _fields = typeof(GameTuning).GetFields(BindingFlags.NonPublic | BindingFlags.Instance)
                .Where(field => field.IsDefined(typeof(SerializeField))).ToArray();
        }

        /// <summary>設定にある順に並べた名前</summary>
        public IEnumerable<string> Names => _fields.Select(NameOf);

        public string Get(string name)
        {
            return Format(Find(name).GetValue(_tuning));
        }

        /// <summary>ファイルに保存されている値</summary>
        public string GetSaved(string name)
        {
            return WithSaved(saved => Format(Find(name).GetValue(saved)));
        }

        /// <summary>値の意味と範囲。書かれていなければ空</summary>
        public string Describe(string name)
        {
            var field = Find(name);
            return string.Join("。", new[] { field.GetCustomAttribute<TooltipAttribute>()?.tooltip, Limits(field) }.Where(x => x != null));
        }

        /// <summary>メモリ上の値を変える。ファイルには書かない。使えない値なら、変えずに ArgumentException を投げる。</summary>
        public void Set(string name, string text)
        {
            var field = Find(name);
            var value = Parse(field, text);

            var trial = Object.Instantiate(_tuning);
            field.SetValue(trial, value);
            var problem = trial.FindProblem();
            Object.DestroyImmediate(trial);
            if (problem != null)
            {
                throw new ArgumentException($"{NameOf(field)} を {text} にできない。{problem}");
            }

            field.SetValue(_tuning, value);
        }

        /// <summary>選んだ値だけをファイルに書く。ほかの試している値は、メモリ上に残る。</summary>
        public void Save(IEnumerable<string> names)
        {
            var chosen = names.Select(Find).ToArray();
            var others = _fields.Except(chosen).ToDictionary(field => field, field => field.GetValue(_tuning));
            WithSaved(saved =>
            {
                Copy(saved, _tuning, others.Keys);
                return true;
            });
            try
            {
                EditorUtility.SetDirty(_tuning);
                AssetDatabase.SaveAssetIfDirty(_tuning);
            }
            finally
            {
                foreach (var (field, value) in others)
                {
                    field.SetValue(_tuning, value);
                }
            }
        }

        /// <summary>選んだ値を、保存されている値に戻す。</summary>
        public void Reset(IEnumerable<string> names)
        {
            var chosen = names.Select(Find).ToArray();
            WithSaved(saved =>
            {
                Copy(saved, _tuning, chosen);
                return true;
            });
        }

        private static void Copy(GameTuning from, GameTuning to, IEnumerable<FieldInfo> fields)
        {
            foreach (var field in fields)
            {
                field.SetValue(to, field.GetValue(from));
            }
        }

        private static string NameOf(FieldInfo field)
        {
            return field.Name.TrimStart('_');
        }

        private static string Format(object value)
        {
            return value is Vector2 v ? $"{Format(v.x)},{Format(v.y)}" : Convert.ToString(value, CultureInfo.InvariantCulture);
        }

        private static string Limits(FieldInfo field)
        {
            var range = field.GetCustomAttribute<RangeAttribute>();
            var min = field.GetCustomAttribute<MinAttribute>();
            return range != null ? $"{Format(range.min)}〜{Format(range.max)}" : min != null ? $"{Format(min.min)}以上" : null;
        }

        private static object Parse(FieldInfo field, string text)
        {
            if (field.FieldType == typeof(string))
            {
                return text;
            }

            if (field.FieldType == typeof(Vector2))
            {
                var parts = text.Split(',');
                return parts.Length == 2
                    ? new Vector2(ParseNumber(field, parts[0]), ParseNumber(field, parts[1]))
                    : throw new ArgumentException($"{NameOf(field)} は「9,12」の形で指定する。指定された値: {text}");
            }

            var number = ParseNumber(field, text);
            var range = field.GetCustomAttribute<RangeAttribute>();
            var min = field.GetCustomAttribute<MinAttribute>();
            if ((range != null && (number < range.min || number > range.max)) || (min != null && number < min.min))
            {
                throw new ArgumentException($"{NameOf(field)} の範囲({Limits(field)})を外れている。指定された値: {text}");
            }

            if (field.FieldType != typeof(int))
            {
                return number;
            }

            return number == Mathf.Round(number)
                ? (int)number
                : throw new ArgumentException($"{NameOf(field)} は整数で指定する。指定された値: {text}");
        }

        private static float ParseNumber(FieldInfo field, string text)
        {
            return float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var number) && float.IsFinite(number)
                ? number
                : throw new ArgumentException($"{NameOf(field)} は数値で指定する。指定された値: {text}");
        }

        private FieldInfo Find(string name)
        {
            return _fields.FirstOrDefault(field => string.Equals(NameOf(field), name, StringComparison.OrdinalIgnoreCase))
                ?? throw new ArgumentException($"{name} という数値はない。使える名前: {string.Join(", ", Names)}");
        }

        private T WithSaved<T>(Func<GameTuning, T> use)
        {
            var path = AssetDatabase.GetAssetPath(_tuning);
            var saved = InternalEditorUtility.LoadSerializedFileAndForget(path).OfType<GameTuning>().Single();
            try
            {
                return use(saved);
            }
            finally
            {
                Object.DestroyImmediate(saved);
            }
        }
    }
}
