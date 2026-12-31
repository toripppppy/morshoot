using Morshoot.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Morshoot.Game
{
    /// <summary>
    /// 頭が電鍵になっている相棒。符号のボタンと一緒に頭のつまみが沈み、倒すと喜び、誤ると驚く。
    /// コマを選ぶだけで、置き場所は Tutorial が決める。仕様: docs/core/05-presentation.md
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

        [SerializeField] private GameTuning _tuning;
        [SerializeField] private GameSession _session;
        [SerializeField] private KeyInput _key;
        [SerializeField] private PlayerGun _gun;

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

        private Image _image;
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
            _bornAt = Time.time;
        }

        private void OnEnable()
        {
            _key.Pressed += OnPressed;
            _key.Released += OnReleased;
            _key.Cancelled += LetGo;
            _gun.Fired += OnFired;
        }

        private void OnDisable()
        {
            _key.Pressed -= OnPressed;
            _key.Released -= OnReleased;
            _key.Cancelled -= LetGo;
            _gun.Fired -= OnFired;
        }

        private void LateUpdate()
        {
            _image.enabled = !_session.IsOver;
            _image.sprite = Frame(Time.time);
        }

        /// <summary>新しい案内を知らせる。喜んでいる途中なら、その後に知らせる。</summary>
        public void Call()
        {
            _calledAt = Mathf.Max(Time.time, _reactedAt + ReactionTime);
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

        private void LetGo()
        {
            _isPressed = false;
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
