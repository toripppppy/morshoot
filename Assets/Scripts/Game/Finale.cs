using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Morshoot.Game
{
    /// <summary>
    /// ボスを倒した瞬間の演出。スローにして背景と白い線の色を入れ替え、破片が散るにつれて元に戻す。
    /// </summary>
    public sealed class Finale : MonoBehaviour
    {
        /// <summary>全体のうち、色を入れ替えたまま保つ割合</summary>
        private const float HoldRatio = 0.25f;

        [SerializeField] private GameTuning _tuning;
        [SerializeField] private Camera _camera;

        // 白い絵なので、線や文字と一緒に色を入れ替えないと、白い背景に溶ける
        [SerializeField] private Image _buddy;

        // 始まったときの色。途中で現れたものは、現れたときの色
        private readonly Dictionary<LineRenderer, Color> _lines = new();
        private readonly Dictionary<TMP_Text, Color> _texts = new();
        private Color _background;
        private float _normalSpeed;
        private float _age;

        public bool IsPlaying { get; private set; }

        /// <summary>最後まで見せ終わったら true</summary>
        public bool IsDone { get; private set; }

        /// <summary>最後の文字が砕けたときに、1回だけ呼ぶ。</summary>
        public void Begin()
        {
            IsPlaying = true;
            _background = _camera.backgroundColor;
            _normalSpeed = Time.timeScale;
            Time.timeScale = _normalSpeed * _tuning.FinaleSpeed;
            Paint(1);
        }

        private void OnDisable()
        {
            // 途中でシーンが変わっても、スローのままにしない
            if (IsPlaying)
            {
                End();
            }
        }

        private void LateUpdate()
        {
            if (!IsPlaying)
            {
                return;
            }

            // 破片と同じ時間で進める。スローの間は、どちらも遅くなる
            _age += Time.deltaTime;
            if (_age >= _tuning.ShatterTime)
            {
                End();
                IsDone = true;
                return;
            }

            Paint(1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(HoldRatio, 1, _age / _tuning.ShatterTime)));
        }

        private void End()
        {
            IsPlaying = false;
            Time.timeScale = _normalSpeed;
            Paint(0);
        }

        /// <summary>flip が1なら背景と白を入れ替えた色、0なら元の色にする。</summary>
        private void Paint(float flip)
        {
            if (_camera != null)
            {
                _camera.backgroundColor = Mix(_background, flip);
            }

            if (_buddy != null)
            {
                _buddy.color = Mix(Color.white, flip);
            }

            foreach (var line in FindObjectsByType<LineRenderer>())
            {
                _lines.TryAdd(line, line.startColor);
                line.SetColor(Mix(_lines[line], flip));
            }

            foreach (var text in FindObjectsByType<TMP_Text>())
            {
                _texts.TryAdd(text, text.color);
                text.color = Mix(_texts[text], flip);
            }
        }

        private Color Mix(Color color, float flip)
        {
            return Color.Lerp(color, Flip(color), flip);
        }

        private Color Flip(Color color)
        {
            Color.RGBToHSV(color, out _, out var saturation, out _);
            if (saturation > 0.2f)
            {
                // 黄色や赤は、白い背景でも読めるよう、色合いを保って濃くする
                return new Color(color.r * 0.7f, color.g * 0.7f, color.b * 0.7f, color.a);
            }

            var sum = _background.grayscale + 1;
            return new Color(Mathf.Clamp01(sum - color.r), Mathf.Clamp01(sum - color.g), Mathf.Clamp01(sum - color.b), color.a);
        }
    }
}
