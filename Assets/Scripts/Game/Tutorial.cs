using System;
using System.Collections.Generic;
using System.Linq;
using Morshoot.Core;
using UnityEngine;
using UnityEngine.UI;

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

        private const string Keys = "SPACE KEY OR BOTTOM BUTTON";

        // 図の1打の大きさと間隔
        private const float SymbolScale = 0.8f;
        private const float SymbolGap = 0.3f;

        // 敵は案内の下に出す
        private const float EnemyHeight = 2;

        [SerializeField] private GameTuning _tuning;
        [SerializeField] private Camera _camera;
        [SerializeField] private GameSession _session;
        [SerializeField] private EnemySpawner _spawner;
        [SerializeField] private Transform _player;
        [SerializeField] private Text _guide;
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

        private void Awake()
        {
            _canvas = (RectTransform)_guide.GetComponentInParent<Canvas>().transform;
            _guide.gameObject.SetActive(StageChoice.IsTutorial);
            enabled = StageChoice.IsTutorial;
        }

        private void Start()
        {
            Add(1, 'E', -2.5f, "MOVE UNDER THE ENEMY\nARROW KEYS OR LEFT STICK");
            Add(2, 'E', -2.5f, "TAP FOR A DOT\n" + Keys);
            Add(3, 'T', 2, "HOLD FOR A DASH\n" + Keys);
            Add(4, 'A', -1, "TAP, THEN HOLD\nA MISTAKE STARTS THE LETTER OVER");
            Add(5, 'N', 2.5f, "NOW TRY THESE\nTHE CODE IS UNDER EACH ENEMY");
            Add(5, 'S', -2, "NOW TRY THESE\nTHE CODE IS UNDER EACH ENEMY");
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
            _guide.rectTransform.anchoredPosition = new Vector2(0, (field.y / 2) - 10);
            _guide.rectTransform.localScale = Vector3.one * Mathf.Min(1, field.x / _guide.rectTransform.rect.width);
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

            _guide.text = _lessons.Count == 0 ? "" : _lessons.Peek().Guide;
            if (_lessons.Count > 0 && Step is > 1 and < 5)
            {
                DrawCode(_lessons.Peek().Letter);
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

            public string Guide { get; }
        }
    }
}
