using UnityEngine;

namespace Morshoot.Game
{
    /// <summary>プレイ領域の枠線を、設定の大きさに合わせて描く。</summary>
    [RequireComponent(typeof(LineRenderer))]
    public sealed class FieldFrame : MonoBehaviour
    {
        [SerializeField] private GameTuning _tuning;

        private LineRenderer _line;
        private Rect _drawn;

        private void Awake()
        {
            _line = GetComponent<LineRenderer>();
        }

        private void LateUpdate()
        {
            // 再生中に設定を変えたときも追従する
            var field = _tuning.Field;
            if (field == _drawn)
            {
                return;
            }

            _drawn = field;
            _line.positionCount = 4;
            _line.SetPosition(0, new Vector3(field.xMin, field.yMin));
            _line.SetPosition(1, new Vector3(field.xMin, field.yMax));
            _line.SetPosition(2, new Vector3(field.xMax, field.yMax));
            _line.SetPosition(3, new Vector3(field.xMax, field.yMin));
        }
    }
}
