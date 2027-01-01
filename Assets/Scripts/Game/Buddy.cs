using System.Collections.Generic;
using Morshoot.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Morshoot.Game
{
    /// <summary>
    /// 頭が電鍵になっている相棒。符号のボタンと一緒に頭のつまみが沈み、倒すと喜び、誤ると驚く。
    /// 本編では画面の右上、得点の表示の上にいる。チュートリアルでの置き場所は Tutorial が決める。仕様: docs/core/05-presentation.md
    /// </summary>
    [RequireComponent(typeof(Image))]
    public sealed class Buddy : MonoBehaviour
    {
        // ごく短い1打でも、沈んだことが見えるだけの時間(秒)
        private const float MinPressTime = 0.08f;

        // 2つのコマを入れ替える間隔(秒)
        private const float BreathTime = 0.7f;
        private const float TrembleTime = 0.06f;
        private const float HopTime = 0.15f;
        private const float CallBeat = 0.2f;

        private const float BlinkInterval = 3.3f;
        private const float BlinkTime = 0.12f;

        // 本編での置き場所(Canvas の長さ)。左端は、下の得点の表示とそろえる
        private const float CornerSize = 200;
        private const float CornerLeft = 460;
        private const float CornerTop = 60;
        private const float StatusGap = 50;
        private const float Margin = 20;

        // 得点の表示の、一番長い行(3桁のコンボ)が入る幅
        private const float StatusRoom = 230;

        // これより狭いところには出さない
        private const float SmallestSize = 64;

        [SerializeField] private GameTuning _tuning;
        [SerializeField] private Camera _camera;
        [SerializeField] private GameSession _session;
        [SerializeField] private KeyInput _key;
        [SerializeField] private PlayerGun _gun;

        // 本編で、バディの下にずらす得点の表示
        [SerializeField] private RectTransform _status;

        [Header("ふだん")]
        [SerializeField] private Sprite _open;
        [SerializeField] private Sprite _breathe;
        [SerializeField] private Sprite _closed;

        [Header("打鍵")]
        [SerializeField] private Sprite _press;
        [SerializeField] private Sprite _hold;

        [Header("新しい案内")]
        [SerializeField] private Sprite _look;
        [SerializeField] private Sprite _call;

        [Header("撃破と誤り")]
        [SerializeField] private Sprite _happy;
        [SerializeField] private Sprite _jump;
        [SerializeField] private Sprite _oops;

        // 2キーで押しているキー。速く打つと、前を離す前に次を押すことがある
        private readonly HashSet<MorseSymbol> _down = new();

        private Image _image;
        private RectTransform _canvas;
        private bool _hasRoom = true;
        private Vector2 _statusHome;
        private bool _isPressed;
        private float _pressedAt = float.NegativeInfinity;
        private bool _isJoy;
        private float _reactedAt = float.NegativeInfinity;
        private float _calledAt = float.NegativeInfinity;
        private float _bornAt;

        private float ReactionTime => _isJoy ? _tuning.BuddyJoyTime : _tuning.BuddyOopsTime;

        private void Awake()
        {
            _image = GetComponent<Image>();
            _canvas = (RectTransform)GetComponentInParent<Canvas>().transform;
            _statusHome = _status.anchoredPosition;
            _bornAt = Time.time;
        }

        private void Start()
        {
            // ステージの始まりも、新しい案内と同じように知らせる
            if (!StageChoice.IsTutorial)
            {
                Call();
            }
        }

        private void OnEnable()
        {
            _key.Pressed += OnPressed;
            _key.Released += OnReleased;
            _key.Struck += OnStruck;
            _key.Lifted += OnLifted;
            _key.Cancelled += LetGo;
            _gun.Fired += OnFired;
        }

        private void OnDisable()
        {
            _key.Pressed -= OnPressed;
            _key.Released -= OnReleased;
            _key.Struck -= OnStruck;
            _key.Lifted -= OnLifted;
            _key.Cancelled -= LetGo;
            _gun.Fired -= OnFired;
        }

        private void LateUpdate()
        {
            if (!StageChoice.IsTutorial)
            {
                PlaceInCorner();
            }

            _image.enabled = _hasRoom && !_session.IsOver;
            _image.sprite = Frame(Time.time);
        }

        /// <summary>新しい案内を知らせる。喜んでいる途中なら、その後に知らせる。</summary>
        public void Call()
        {
            _calledAt = Mathf.Max(Time.time, _reactedAt + ReactionTime);
        }

        /// <summary>
        /// 上の辺の中央を置く位置と、使ってよい幅を決める(Canvas の長さ)。
        /// 絵の1ドットを画面の整数ピクセルにし、位置もピクセルに合わせて、ドットの太さをそろえる。
        /// </summary>
        public void Place(Vector2 top, float width)
        {
            var area = (RectTransform)transform;
            area.localScale = Vector3.one * (WholeDots(width) / area.rect.width);
            area.anchoredPosition = top;
            var at = area.position;
            area.position = new Vector3(Mathf.Round(at.x), Mathf.Round(at.y), at.z);
        }

        // 1ドットが画面の整数ピクセルになるように切り下げた幅
        private float WholeDots(float width)
        {
            var pixel = _canvas.lossyScale.x;
            var dots = ((RectTransform)transform).rect.width;
            return Mathf.Max(1, Mathf.Floor(width * pixel / dots)) / pixel * dots;
        }

        // 戦場の右の空きに収める。狭い画面では、枠に重ならないよう右へ寄せて小さくする
        private void PlaceInCorner()
        {
            var screen = _canvas.rect.size;
            var field = FieldCamera.SizeOnCanvas(_tuning.Field.size, _camera, _canvas).x;
            var size = Mathf.Min(CornerSize, ((screen.x - field) / 2) - (2 * Margin));
            _hasRoom = size >= SmallestSize;
            _status.anchoredPosition = _statusHome;
            if (_hasRoom)
            {
                // 切り下げた後の大きさで、左端と下の表示を合わせる
                var shown = WholeDots(size);
                var home = (screen.x / 2) - CornerLeft;

                // 枠が広がったら、同じだけ右へ動かす
                var outward = FieldCamera.OutwardOnCanvas(_tuning, _camera, _canvas);
                var left = Mathf.Min(Mathf.Max(home + outward, (field / 2) + Margin), (screen.x / 2) - Margin - shown);
                Place(new Vector2(left + (shown / 2), (screen.y / 2) - CornerTop), size);

                // 得点の表示も左端をそろえる。ただし、文字が画面の右にはみ出すところまでは動かさない
                var shift = Mathf.Clamp(left - home, 0, CornerLeft - Margin - StatusRoom);
                _status.anchoredPosition = new Vector2(_statusHome.x + shift, -(CornerTop + shown + StatusGap));
            }
        }

        private static bool IsFirst(float elapsed, float beat)
        {
            return elapsed % (beat * 2) < beat;
        }

        private static bool IsWithin(float elapsed, float time)
        {
            return elapsed >= 0 && elapsed < time;
        }

        // 打鍵にいつでもすぐ応えるため、押している間をほかの動きより優先する
        private Sprite Frame(float now)
        {
            var pressed = now - _pressedAt;
            if (_isPressed && pressed > _gun.DashThreshold)
            {
                return IsFirst(pressed - (float)_gun.DashThreshold, TrembleTime) ? _hold : _press;
            }

            if (_isPressed || pressed < MinPressTime)
            {
                return _press;
            }

            var reacted = now - _reactedAt;
            if (IsWithin(reacted, ReactionTime))
            {
                return !_isJoy ? _oops : IsFirst(reacted, HopTime) ? _jump : _happy;
            }

            var called = now - _calledAt;
            if (IsWithin(called, _tuning.BuddyCallTime))
            {
                return IsFirst(called, CallBeat) ? _call : _look;
            }

            var lived = now - _bornAt;
            if (lived % BlinkInterval > BlinkInterval - BlinkTime)
            {
                return _closed;
            }

            return IsFirst(lived, BreathTime) ? _open : _breathe;
        }

        private void OnPressed(double time)
        {
            _isPressed = true;
            _pressedAt = Time.time;
        }

        private void OnReleased(double time)
        {
            LetGo();

            // 長点は押している間に当たるため、結果も次の案内も、離してから見せる
            if (_reactedAt >= _pressedAt)
            {
                _reactedAt = Time.time;
            }

            if (_calledAt >= _pressedAt)
            {
                Call();
            }
        }

        private void OnStruck(MorseSymbol symbol, double time)
        {
            _down.Add(symbol);
            OnPressed(time);
        }

        private void OnLifted(MorseSymbol symbol, double time)
        {
            _down.Remove(symbol);
            if (_down.Count == 0)
            {
                OnReleased(time);
            }
        }

        private void LetGo()
        {
            _isPressed = false;
            _down.Clear();
        }

        private void OnFired(Shot shot)
        {
            if (shot.Result is StrikeResult.Defeated or StrikeResult.Rejected)
            {
                _isJoy = shot.Result == StrikeResult.Defeated;
                _reactedAt = Time.time;
            }
        }
    }
}
