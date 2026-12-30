using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Morshoot.Game
{
    /// <summary>タイトルとステージ選択。2つの画面を切り替え、選んだステージのゲームを始める。</summary>
    [AutoStaticsCleanup]
    public sealed partial class Menu : MonoBehaviour
    {
        // 次に開くとき、タイトルではなくステージ選択を見せる
        private static bool _opensSelection;

        [SerializeField] private StageList _stages;
        [SerializeField] private Camera _camera;

        [Header("タイトル")]
        [SerializeField] private GameObject _title;
        [SerializeField] private GameObject _logo;
        [SerializeField] private MenuButton _toSelection;
        [SerializeField] private MenuButton _toTutorial;

        [Header("ステージ選択")]
        [SerializeField] private GameObject _selection;
        [Tooltip("STAGE 1 から順に並べる")]
        [SerializeField] private MenuButton[] _stageButtons;
        [SerializeField] private MenuButton _toTitle;

        [SerializeField] private InputActionReference _cancel;

        /// <summary>ほかのシーンから、ステージ選択を開く。</summary>
        public static void OpenSelection()
        {
            _opensSelection = true;
            SceneManager.LoadScene("Menu");
        }

        public static void OpenTitle()
        {
            SceneManager.LoadScene("Menu");
        }

        private void Start()
        {
            // 練習から戻ったときは、選んだステージがない
            StageChoice.Index = Mathf.Max(0, StageChoice.Index);
            _toTutorial.Chosen += () => Play(StageChoice.Tutorial);
            _toSelection.Chosen += ShowSelection;
            _toTitle.Chosen += ShowTitle;
            for (var i = 0; i < _stageButtons.Length; i++)
            {
                var index = i;
                _stageButtons[i].Label = $"STAGE {i + 1}";
                _stageButtons[i].gameObject.SetActive(i < _stages.Count);
                _stageButtons[i].Chosen += () => Play(index);
            }

            if (_opensSelection)
            {
                ShowSelection();
            }
            else
            {
                ShowTitle();
            }

            _opensSelection = false;
        }

        private void OnEnable()
        {
            _cancel.action.performed += OnCancel;
            _cancel.action.Enable();
        }

        private void OnDisable()
        {
            _cancel.action.performed -= OnCancel;
        }

        private void LateUpdate()
        {
            // ボタンの Canvas と同じく、1920x1080 の範囲が必ず収まるようにする。100ピクセルが長さ1に当たる
            _camera.orthographicSize = FieldCamera.SizeToFit(new Vector2(19.2f, 10.8f), _camera.aspect);
        }

        private void ShowTitle()
        {
            Show(false);
            _toSelection.Select();
        }

        /// <summary>最後に選んだステージを選んだ状態で開く。</summary>
        private void ShowSelection()
        {
            Show(true);
            _stageButtons[StageChoice.Index].Select();
        }

        private void Show(bool selection)
        {
            _title.SetActive(!selection);
            _logo.SetActive(!selection);
            _selection.SetActive(selection);
        }

        private void OnCancel(InputAction.CallbackContext context)
        {
            if (_selection.activeSelf)
            {
                ShowTitle();
            }
        }

        private static void Play(int index)
        {
            StageChoice.Index = index;
            SceneManager.LoadScene("Game");
        }
    }
}
