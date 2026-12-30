using UnityEngine;

namespace Morshoot.Game
{
    /// <summary>被弾した瞬間に、画面を短く揺らす。戦場だけが揺れ、得点などの文字は動かない。</summary>
    public sealed class HitShake : MonoBehaviour
    {
        // 上下と左右で速さを変え、同じ線の上を往復しないようにする(1秒あたりの角度)
        private const float SideSpeed = 75;
        private const float RiseSpeed = 95;

        [SerializeField] private GameTuning _tuning;
        [SerializeField] private PlayerBody _player;

        private Vector3 _home;
        private int _life;
        private float _age = float.PositiveInfinity;

        private void Start()
        {
            _home = transform.localPosition;
            _life = _player.Life.Remaining;
        }

        private void LateUpdate()
        {
            _age += Time.deltaTime;
            if (_player.Life.Remaining < _life)
            {
                _age = 0;
            }

            _life = _player.Life.Remaining;
            transform.localPosition = _home + Offset();
        }

        private Vector3 Offset()
        {
            if (_age >= _tuning.ShakeTime)
            {
                return Vector3.zero;
            }

            // 最初が一番強く、すぐに弱まる
            var rest = 1 - (_age / _tuning.ShakeTime);
            return new Vector3(Mathf.Cos(_age * SideSpeed), Mathf.Cos(_age * RiseSpeed)) * (_tuning.ShakeDistance * rest * rest);
        }
    }
}
