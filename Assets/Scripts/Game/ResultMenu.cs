using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Morshoot.Game
{
    /// <summary>結果画面のボタン。次のステージ、再挑戦、ステージ選択のどれかへ進む。</summary>
    public sealed class ResultMenu : MonoBehaviour
    {
        [SerializeField] private GameTuning _tuning;
        [SerializeField] private Camera _camera;
        [SerializeField] private GameSession _session;
        [SerializeField] private RectTransform _row;
        [SerializeField] private MenuButton _next;
        [SerializeField] private MenuButton _retry;
        [SerializeField] private MenuButton _select;
        [SerializeField] private InputActionReference _navigate;

        private RectTransform _canvas;
        private bool _canMove;

        private void Awake()
        {
            _canvas = (RectTransform)GetComponentInParent<Canvas>().transform;
            _next.Chosen += _session.PlayNext;
            _retry.Chosen += _session.Retry;
            _select.Chosen += _session.LeaveToSelection;
            _row.gameObject.SetActive(false);
            SetMovable(false);
        }

        private void LateUpdate()
        {
            if (!_session.IsOver)
            {
                return;
            }

            // 左右の符号表に重ならず、縦長の画面でも収まるよう、戦場の幅に合わせる
            _row.localScale = Vector3.one * Mathf.Min(1, FieldCamera.SizeOnCanvas(_tuning.Field.size, _camera, _canvas).x / _row.rect.width);
            if (!_row.gameObject.activeSelf)
            {
                _next.gameObject.SetActive(_session.CanPlayNext);
                _row.gameObject.SetActive(true);
                (_session.CanPlayNext ? _next : _retry).Select();
            }

            // 自機を動かすキーを押したまま終わっても選択がずれないよう、一度離すまで動かさない
            if (!_canMove && _navigate.action.ReadValue<Vector2>() == Vector2.zero)
            {
                SetMovable(true);
            }
        }

        private void SetMovable(bool canMove)
        {
            _canMove = canMove;
            foreach (var button in new[] { _next, _retry, _select })
            {
                button.GetComponent<Button>().navigation = new Navigation { mode = canMove ? Navigation.Mode.Horizontal : Navigation.Mode.None };
            }
        }
    }
}
