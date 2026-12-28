using System;
using System.Collections.Generic;
using Morshoot.Core;
using Morshoot.Game;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Morshoot.EditorTools
{
    /// <summary>
    /// 再生中のゲームの符号ボタンを、譜面どおりに打つ。演奏中は、実際のボタンは効かない。
    /// 入力には本来の発生時刻を付けるため、フレームの間隔が乱れても長さは狂わない。
    /// </summary>
    public sealed class MorsePerformer : IDisposable
    {
        // 最後の1打が発射されるまで待つ時間
        private const double Tail = 0.1;

        private readonly IReadOnlyList<KeyStroke> _strokes;
        private readonly PlayerGun _gun;
        private readonly bool _ranInBackground;

        private readonly KeyInput _key;
        private readonly List<Shot> _shots = new();
        private double? _start;
        private int _sent;

        public MorsePerformer(MorseScore score, PlayerGun gun)
        {
            _strokes = score.Strokes;
            _gun = gun;
            _ranInBackground = Application.runInBackground;
            Application.runInBackground = true;
            _key = gun.GetComponent<KeyInput>();
            _key.IsAutomated = true;
            _gun.Fired += OnFired;
            InputSystem.onBeforeUpdate += SendDueInputs;
        }

        /// <summary>これまでに発射された弾。人が同時に打つと、その弾も含む。</summary>
        public IReadOnlyList<Shot> Shots => _shots;

        public bool IsFinished { get; private set; }

        public void Dispose()
        {
            InputSystem.onBeforeUpdate -= SendDueInputs;
            _gun.Fired -= OnFired;
            if (_key != null)
            {
                _key.IsAutomated = false;
            }

            Application.runInBackground = _ranInBackground;
        }

        private void SendDueInputs()
        {
            if (InputState.currentUpdateType != InputUpdateType.Dynamic)
            {
                return;
            }

            var now = InputState.currentTime;
            var start = _start ??= now;

            // 1打につき、押す、離すの2つを送る
            for (; _sent < _strokes.Count * 2; _sent++)
            {
                var stroke = _strokes[_sent / 2];
                var pressed = _sent % 2 == 0;
                var time = start + (pressed ? stroke.Press : stroke.Release);
                if (time > now)
                {
                    return;
                }

                if (pressed)
                {
                    _key.Press(time);
                }
                else
                {
                    _key.Release(time);
                }
            }

            IsFinished = now > start + _strokes[^1].Release + Tail;
        }

        private void OnFired(Shot shot)
        {
            _shots.Add(shot);
        }
    }
}
