using System.Collections.Generic;
using Morshoot.Core;
using UnityEngine;

namespace Morshoot.Game
{
    /// <summary>
    /// タイトルの自動の演出。題名がボスのように回って現れ、自機に左から倒され、散って、また現れる。
    /// 見せるだけで、操作、得点、音には関わらない。時間割は TitleTimeline が決める。仕様: docs/core/05-presentation.md「タイトル」
    /// </summary>
    public sealed class TitleShow : MonoBehaviour
    {
        // 本編の弾の線の太さ
        private const float BulletWidth = 0.12f;

        /// <summary>文字の符号の置き場所。文字の大きさを1とした、中心からの高さ</summary>
        private const float CodeHeight = -0.85f;

        // 回る間も、文字がボタンに隠れず、画面の上にもはみ出さない輪にする。中心は、題名の位置から測る
        private static readonly Vector2 _ringRadius = new(3.2f, 1.85f);
        private static readonly Vector3 _ringCenter = new(0, 0.8f);

        [SerializeField] private GameTuning _tuning;
        [SerializeField] private LineWord _word;
        [SerializeField] private LineRenderer _strokePrefab;
        [SerializeField] private LineRenderer _symbolPrefab;
        [Tooltip("敵のプレハブの符号")]
        [SerializeField] private CodeLabel _codePrefab;
        [Tooltip("自機のつまみの中心の高さ")]
        [SerializeField] private float _shipHeight = -4.1f;

        private readonly List<Letter> _letters = new();

        // 飛んでいる弾。撃った順に並ぶ
        private readonly Queue<LineRenderer> _bullets = new();
        private TitleTimeline _timeline;
        private Transform _ship;
        private ShipView _shipView;
        private SparkView _spark;

        // 1周ごとに作り、まとめて捨てるもの
        private Transform _passing;
        private float _time;
        private int _fired;
        private int _hit;

        private void OnEnable()
        {
            if (_ship == null)
            {
                BuildShip();
            }

            Restart(0);
        }

        private void Update()
        {
            _time += Time.deltaTime;
            if (_time >= _timeline.EndsAt)
            {
                Restart(_time - _timeline.EndsAt);
            }

            Form();
            while (_fired < _timeline.Shots.Count && _time >= _timeline.Shots[_fired].FiredAt)
            {
                Fire(_timeline.Shots[_fired++]);
            }

            while (_hit < _fired && _time >= _timeline.Shots[_hit].HitAt)
            {
                Hit(_timeline.Shots[_hit++]);
            }

            MoveShip();
            MoveBullets();
            Shrink();
        }

        private void BuildShip()
        {
            var line = Instantiate(_strokePrefab, transform);
            line.name = "Ship";
            line.numCapVertices = 0;
            line.widthMultiplier = 1;
            _ship = line.transform;
            _ship.localScale = Vector3.one * _word.Scale;
            _shipView = new ShipView(line, _word.Scale);
            _spark = new SparkView(line, _word.Scale);
        }

        /// <summary>前の周の残りを片づけ、題名が現れる前に戻す。</summary>
        private void Restart(float time)
        {
            if (_passing != null)
            {
                Destroy(_passing.gameObject);
            }

            _passing = new GameObject("Passing").transform;
            _passing.SetParent(transform, false);
            _bullets.Clear();
            foreach (var letter in _letters)
            {
                letter.Discard();
            }

            _letters.Clear();
            for (var i = 0; i < _word.Word.Length; i++)
            {
                _letters.Add(new Letter(_word.Letters[i], _word.Word[i], _word.Scale, _codePrefab, _tuning));
            }

            // 数値を変えたら、次の周から反映する
            _timeline = new TitleTimeline(_word.Word, _tuning, (_word.transform.localPosition.y - _shipHeight) / _tuning.BulletSpeed);
            (_time, _fired, _hit) = (time, 0, 0);
            Form();
            MoveShip();
        }

        /// <summary>現れる途中の文字を、輪から題名の並びへ動かす。</summary>
        private void Form()
        {
            if (_hit > 0)
            {
                return;
            }

            var progress = _timeline.Formation(_time);
            for (var i = 0; i < _letters.Count; i++)
            {
                _letters[i].Root.localPosition = WordRing.Position(progress, (float)i / _letters.Count, _ringRadius, null, _word.Slot(i), _ringCenter);
                _letters[i].Resize(WordRing.Size(progress, true, _tuning.FallenScale));
                _letters[i].Code.gameObject.SetActive(progress >= 1);
            }
        }

        private void Fire(TitleShot shot)
        {
            // 符号は、本編と同じく撃った時点で光らせる
            _letters[shot.Letter].Target.Strike(shot.Symbol);
            var bullet = Instantiate(_symbolPrefab, _passing);
            bullet.name = "Bullet";
            bullet.widthMultiplier = BulletWidth * _word.Scale;
            bullet.SetSymbol(shot.Symbol);
            bullet.SetColor(Color.white);
            bullet.transform.localScale = Vector3.one * _word.Scale;
            bullet.transform.localRotation = Quaternion.Euler(0, 0, 90);
            _bullets.Enqueue(bullet);
        }

        private void Hit(TitleShot shot)
        {
            Destroy(_bullets.Dequeue().gameObject);
            if (shot.IsLast)
            {
                _letters[shot.Letter].FellAt = shot.HitAt;
            }

            if (_hit == _timeline.Shots.Count)
            {
                Scatter();
            }
        }

        private void Scatter()
        {
            for (var i = 0; i < _letters.Count; i++)
            {
                _letters[i].Resize(0);
                if (_tuning.ShatterTime > 0)
                {
                    var effect = new GameObject("Defeat Effect").AddComponent<DefeatEffect>();
                    effect.transform.SetParent(_passing, false);
                    effect.transform.position = _letters[i].Root.position;
                    effect.transform.localScale = Vector3.one * _word.Scale;
                    effect.Play(_word.Word[i], _strokePrefab, null, _tuning, _word.Scale);
                }
            }
        }

        private void MoveShip()
        {
            _ship.localPosition = new Vector3(_word.Slot(_timeline.Aim(_time)).x, _shipHeight);
            _shipView.FitCircle(_tuning.HitRadius);
            _spark.Draw(_fired == 0 ? float.PositiveInfinity : _time - _timeline.Shots[_fired - 1].FiredAt, _tuning.SparkFrameTime);
        }

        private void MoveBullets()
        {
            var i = _hit;
            foreach (var bullet in _bullets)
            {
                var shot = _timeline.Shots[i++];
                var y = Mathf.Lerp(_shipHeight, _word.transform.localPosition.y, Mathf.InverseLerp(shot.FiredAt, shot.HitAt, _time));
                bullet.transform.localPosition = new Vector3(_word.Slot(shot.Letter).x, y);
            }
        }

        /// <summary>倒した文字を、本編の単語と同じく、全部倒すまで縮めて残す。</summary>
        private void Shrink()
        {
            if (_hit == _timeline.Shots.Count)
            {
                return;
            }

            foreach (var letter in _letters)
            {
                if (letter.FellAt is { } fellAt)
                {
                    letter.Resize(Mathf.SmoothStep(1, _tuning.FallenScale, Mathf.InverseLerp(0, _tuning.ShrinkTime, _time - fellAt)));
                }
            }
        }

        /// <summary>題名の1文字と、その符号</summary>
        private sealed class Letter
        {
            private readonly float _scale;
            private readonly SizedLines _lines;

            public Letter(Transform root, char letter, float scale, CodeLabel codePrefab, GameTuning tuning)
            {
                Root = root;
                _scale = scale;
                MorseCode.TryGet(letter, out var code);
                Target = new CodedTarget(code);
                Code = Instantiate(codePrefab, root);
                Code.transform.localPosition = new Vector3(0, CodeHeight);
                Code.Show(Target, () => false, tuning, StageScript.FormationSpacing - Enemy.CodeSeparation);
                foreach (var line in Code.GetComponentsInChildren<LineRenderer>())
                {
                    line.widthMultiplier *= scale;
                }

                _lines = new SizedLines(root);
            }

            public Transform Root { get; }

            public CodedTarget Target { get; }

            public CodeLabel Code { get; }

            /// <summary>倒れた時刻。まだなら null</summary>
            public float? FellAt { get; set; }

            /// <summary>もとの大きさを1とする。0なら隠す。</summary>
            public void Resize(float size)
            {
                Root.gameObject.SetActive(size > 0);
                Root.localScale = Vector3.one * (_scale * size);
                _lines.Resize(size);
            }

            /// <summary>符号を捨て、文字をもとの太さに戻す。文字は次の周でも使う。</summary>
            public void Discard()
            {
                Resize(1);
                Destroy(Code.gameObject);
            }
        }
    }
}
