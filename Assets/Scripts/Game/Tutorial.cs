using System;
using System.Collections.Generic;
using System.Linq;
using Morshoot.Core;
using TMPro;
using UnityEngine;

namespace Morshoot.Game
{
    /// <summary>
    /// 練習の進行。案内と敵を1つずつ出し、できたら次へ進む。ほかのステージでは働かない。
    /// 仕様: docs/core/04-stage-and-progression.md
    /// </summary>
    public sealed class Tutorial : MonoBehaviour
    {
        /// <summary>練習で倒す文字</summary>
        public const string Letters = "ETANS";

        public const int StepCount = 5;

        // 図の1打の大きさと間隔
        private const float SymbolScale = 0.8f;
        private const float SymbolGap = 0.3f;

        // 案内とバディを横に並べた幅、そのうちバディの分、上の枠からの間(Canvas の長さ)
        private const float GuideRowWidth = 770;
        private const float BuddyWidth = 160;
        private const float GuideTop = 10;

        // 敵は案内の下に出す
        private const float EnemyHeight = 2;

        [SerializeField] private GameTuning _tuning;
        [SerializeField] private Camera _camera;
        [SerializeField] private GameSession _session;
        [SerializeField] private EnemySpawner _spawner;
        [SerializeField] private Transform _player;
        [SerializeField] private TMP_Text _guide;
        [SerializeField] private Buddy _buddy;
        [SerializeField] private LineRenderer _symbolPrefab;

        // 案内に添える、符号の図を置く場所
        [SerializeField] private Transform _diagram;

        private readonly Queue<Lesson> _lessons = new();
        private RectTransform _canvas;
        private Enemy _enemy;

        // 敵が消えた後でも、倒したかが分かるように持つ
        private CodedTarget _target;

        /// <summary>いまの段階。1から始まる。</summary>
        public int Step => _lessons.Count == 0 ? StepCount : _lessons.Peek().Step;

        /// <summary>出現のない出現表。敵の速さだけを決める。</summary>
        public static StageScript Script(GameTuning tuning)
        {
            return StageScript.Parse(FormattableString.Invariant($"speed {tuning.TutorialSpeed}"));
        }

        /// <summary>案内の文。選んだ打ち方に合わせ、符号のキーの名前を入れる。</summary>
        public static string GuideOf(string name)
        {
            var isSingle = KeyBindings.Mode == KeyingMode.OneKey;
            return name switch
            {
                "tutorial.dot" when !isSingle => Words.Get("tutorial.dot_key", KeyBindings.NameOf(KeyRole.Dot)),
                "tutorial.dash" when !isSingle => Words.Get("tutorial.dash_key", KeyBindings.NameOf(KeyRole.Dash)),
                "tutorial.both" when !isSingle => Words.Get("tutorial.both_keys"),
                "tutorial.dot" or "tutorial.dash" => Words.Get(name, KeyBindings.NameOf(KeyRole.Single)),
                _ => Words.Get(name),
            };
        }

        private void Awake()
        {
            _canvas = (RectTransform)_guide.GetComponentInParent<Canvas>().transform;
            _guide.gameObject.SetActive(StageChoice.IsTutorial);
            enabled = StageChoice.IsTutorial;
        }

        private void Start()
        {
            Add(1, 'E', -2.5f, "tutorial.move");
            Add(2, 'E', -2.5f, "tutorial.dot");
            Add(3, 'T', 2, "tutorial.dash");
            Add(4, 'A', -1, "tutorial.both");
            Add(5, 'N', 2.5f, "tutorial.last");
            Add(5, 'S', -2, "tutorial.last");
            ShowGuide();
        }

        private void Update()
        {
            if (_lessons.Count == 0)
            {
                // 最後の敵が散りきってから終える
                if (_enemy == null)
                {
                    End();
                }

                return;
            }

            // 段階1の間に E を倒したら、段階2もできたことになる
            var lesson = _lessons.Peek();
            var isDefeated = _target is { IsDefeated: true } && MorseCode.LetterOf(_target.Code) == lesson.Letter;
            if (isDefeated || (lesson.Step == 1 && _enemy != null && IsUnderEnemy()))
            {
                _lessons.Dequeue();
                ShowGuide();
            }
            else if (_enemy == null)
            {
                // 前の敵が散ったら次の敵を、倒さないまま下へ抜けたら同じ敵を出す
                _enemy = _spawner.Spawn(lesson.Letter, new Vector2(lesson.X, EnemyHeight));
                _target = _enemy.Target;
            }
        }

        private void LateUpdate()
        {
            // 縦長の画面でも、戦場の上の端に収める
            var field = FieldCamera.SizeOnCanvas(_tuning.Field.size, _camera, _canvas);
            var scale = Mathf.Min(1, field.x / GuideRowWidth);
            var top = (field.y / 2) - GuideTop;
            _guide.rectTransform.anchoredPosition = new Vector2(-BuddyWidth / 2 * scale, top);
            _guide.rectTransform.localScale = Vector3.one * scale;
            _buddy.Place(new Vector2((GuideRowWidth - BuddyWidth) / 2 * scale, top), BuddyWidth * scale);
        }

        private void Add(int step, char letter, float x, string guide)
        {
            _lessons.Enqueue(new Lesson(step, letter, x, guide));
        }

        private bool IsUnderEnemy()
        {
            var offset = _enemy.transform.position - _player.position;
            return offset.y > 0 && Mathf.Abs(offset.x) <= _tuning.AimReach / 2;
        }

        private void ShowGuide()
        {
            foreach (Transform symbol in _diagram)
            {
                Destroy(symbol.gameObject);
            }

            _guide.text = _lessons.Count == 0 ? "" : GuideOf(_lessons.Peek().Guide);
            if (_lessons.Count > 0 && Step is > 1 and < 5)
            {
                DrawCode(_lessons.Peek().Letter);
            }

            if (_lessons.Count > 0)
            {
                _buddy.Call();
            }
        }

        private void DrawCode(char letter)
        {
            MorseCode.TryGet(letter, out var code);
            var x = -(code.Sum(Width) + ((code.Count - 1) * SymbolGap)) / 2;
            foreach (var symbol in code)
            {
                var line = Instantiate(_symbolPrefab, _diagram);
                line.transform.localScale = Vector3.one * SymbolScale;
                line.widthMultiplier *= 2;
                line.SetSymbol(symbol);
                line.SetColor(Color.white);
                line.transform.localPosition = new Vector3(x + (Width(symbol) / 2), 0);
                x += Width(symbol) + SymbolGap;
            }
        }

        private float Width(MorseSymbol symbol)
        {
            return _symbolPrefab.SymbolWidth(symbol, SymbolScale) * (symbol == MorseSymbol.Dot ? 2 : 1);
        }

        private void End()
        {
            enabled = false;
            _session.CompleteTutorial();
        }

        private readonly struct Lesson
        {
            public Lesson(int step, char letter, float x, string guide)
            {
                Step = step;
                Letter = letter;
                X = x;
                Guide = guide;
            }

            public int Step { get; }

            public char Letter { get; }

            public float X { get; }

            /// <summary>案内の言葉の名前</summary>
            public string Guide { get; }
        }
    }
}
