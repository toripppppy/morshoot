using Morshoot.Core;
using UnityEngine;

namespace Morshoot.Game
{
    /// <summary>撃つたびに、自機から火花を散らす。長点を伸ばしている間は、散り続ける。見せるだけで、判定には関わらない。</summary>
    [RequireComponent(typeof(PlayerGun), typeof(LineRenderer))]
    public sealed class MuzzleSpark : MonoBehaviour
    {
        [SerializeField] private GameTuning _tuning;

        private SparkView _view;
        private PlayerGun _gun;
        private float _age = float.PositiveInfinity;

        private void Awake()
        {
            _gun = GetComponent<PlayerGun>();
            _view = new SparkView(GetComponent<LineRenderer>());
        }

        private void OnEnable()
        {
            _gun.Fired += OnFired;
        }

        private void OnDisable()
        {
            _gun.Fired -= OnFired;
            _age = float.PositiveInfinity;
            Draw();
        }

        private void OnFired(Shot shot)
        {
            // 続けて撃ったら、残りの火花を待たずに散らし直す
            _age = 0;
        }

        private void LateUpdate()
        {
            Draw();
            _age += Time.deltaTime;
            if (SparkView.IsOver(_age, _tuning.SparkFrameTime) && _gun.IsStretching)
            {
                _age = 0;
            }
        }

        private void Draw()
        {
            _view.Draw(_age, _tuning.SparkFrameTime);
        }
    }
}
