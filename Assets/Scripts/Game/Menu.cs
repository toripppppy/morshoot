using System.Linq;
using Morshoot.Core;
using TMPro;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Morshoot.Game
{
    /// <summary>タイトル、設定、難易度選択、ステージ選択。画面を切り替え、選んだモードとステージのゲームを始める。</summary>
    [AutoStaticsCleanup]
    public sealed partial class Menu : MonoBehaviour
    {
        // ステージのボタンの、1列の数
        private const int Rows = 5;

        // 次に開くときに見せる画面
        private static Screen _opens;

        [SerializeField] private StageList _stages;
        [SerializeField] private Camera _camera;

        [Header("タイトル")]
        [SerializeField] private GameObject _title;
        [SerializeField] private GameObject _logo;
        [SerializeField] private MenuButton _start;
        [SerializeField] private MenuButton _toTutorial;
        [SerializeField] private MenuButton _toSettings;

        [Header("設定")]
        [SerializeField] private GameObject _settings;
        [SerializeField] private MenuButton _language;
        [SerializeField] private KeyingSettings _keying;
        [SerializeField] private MenuButton _closeSettings;

        [Header("難易度選択")]
        [SerializeField] private GameObject _modes;
        [Tooltip("LEARN、NORMAL、OPERATOR、OVERLOAD の順に並べる")]
        [SerializeField] private MenuButton[] _modeButtons;
        [Tooltip("OVERLOAD の説明。選べるようになるまでは、条件を出す")]
        [SerializeField] private TMP_Text _overloadAbout;
        [SerializeField] private MenuButton _toTitle;

        [Header("ステージ選択")]
        [SerializeField] private GameObject _selection;
        [SerializeField] private TMP_Text _modeName;
        [Tooltip("STAGE 1 から順に並べる")]
        [SerializeField] private MenuButton[] _stageButtons;
        [SerializeField] private StageInfo _info;
        [SerializeField] private MenuButton _toModes;

        [SerializeField] private InputActionReference _cancel;

        private enum Screen
        {
            Title,
            Settings,
            Modes,
            Selection,
        }

        /// <summary>ほかのシーンから、いまのモードのステージ選択を開く。</summary>
        public static void OpenSelection()
        {
            Open(Screen.Selection);
        }

        public static void OpenModes()
        {
            Open(Screen.Modes);
        }

        public static void OpenTitle()
        {
            Open(Screen.Title);
        }

        private static void Open(Screen screen)
        {
            _opens = screen;
            SceneManager.LoadScene("Menu");
        }

        private static void Play(int index)
        {
            StageChoice.Index = index;
            RunLog.Begin();
            SceneManager.LoadScene("Game");
        }

        private void Start()
        {
            // 練習から戻ったときは、選んだステージがない
            StageChoice.Index = Mathf.Max(0, StageChoice.Index);
            _start.Chosen += () => Show(Screen.Modes);
            _toTutorial.Chosen += () => Play(StageChoice.Tutorial);
            _toTutorial.Sound = Sound.MenuStart;
            _toSettings.Chosen += () => Show(Screen.Settings);
            _language.Chosen += SwitchLanguage;
            _closeSettings.Chosen += CloseSettings;
            _toTitle.Chosen += () => Show(Screen.Title);
            _toModes.Chosen += () => Show(Screen.Modes);
            _closeSettings.Sound = _toTitle.Sound = _toModes.Sound = Sound.MenuBack;
            for (var i = 0; i < _modeButtons.Length; i++)
            {
                var mode = (GameMode)i;
                _modeButtons[i].Chosen += () => Choose(mode);
            }

            for (var i = 0; i < _stageButtons.Length; i++)
            {
                var index = i;
                _stageButtons[i].gameObject.SetActive(i < _stages.Count);
                _stageButtons[i].Chosen += () => Play(index);
                _stageButtons[i].Sound = Sound.MenuStart;
                _stageButtons[i].Selected += () => _info.Show(StageChoice.Mode, index);
            }

            LinkModeButtons();
            LinkStageButtons();
            Show(_opens);
            _opens = Screen.Title;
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

        // 自動で決めると、位置や大きさの違うボタンとの行き来で飛ばされるものが出るため、並びのとおりにつなぐ
        private void LinkModeButtons()
        {
            var buttons = _modeButtons.Append(_toTitle).Select(button => button.GetComponent<Button>()).ToArray();
            for (var i = 0; i < buttons.Length; i++)
            {
                buttons[i].navigation = new Navigation
                {
                    mode = Navigation.Mode.Explicit,
                    selectOnUp = i > 0 ? buttons[i - 1] : null,
                    selectOnDown = i + 1 < buttons.Length ? buttons[i + 1] : null,
                };
            }
        }

        private void LinkStageButtons()
        {
            var buttons = _stageButtons.Take(_stages.Count).Select(button => button.GetComponent<Button>()).ToArray();
            var last = _toModes.GetComponent<Button>();
            for (var i = 0; i < buttons.Length; i++)
            {
                buttons[i].navigation = new Navigation
                {
                    mode = Navigation.Mode.Explicit,
                    selectOnUp = i % Rows > 0 ? buttons[i - 1] : null,
                    selectOnDown = i % Rows < Rows - 1 && i + 1 < buttons.Length ? buttons[i + 1] : last,
                    selectOnLeft = i >= Rows ? buttons[i - Rows] : null,
                    selectOnRight = i + Rows < buttons.Length ? buttons[i + Rows] : null,
                };
            }

            last.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = buttons[Mathf.Min(Rows, buttons.Length) - 1] };
        }

        private void Choose(GameMode mode)
        {
            StageChoice.ChosenMode = mode;
            Show(Screen.Selection);
        }

        private void Show(Screen screen)
        {
            _title.SetActive(screen == Screen.Title);

            // 設定は、題名の手前に重ねて開く
            _logo.SetActive(screen is Screen.Title or Screen.Settings);
            _settings.SetActive(screen == Screen.Settings);
            _modes.SetActive(screen == Screen.Modes);
            _selection.SetActive(screen == Screen.Selection);
            switch (screen)
            {
                case Screen.Title:
                    _start.Select();
                    break;
                case Screen.Settings:
                    _language.Select();
                    break;
                case Screen.Modes:
                    ShowOverload();
                    _modeButtons[(int)(StageChoice.ChosenMode ?? GameMode.Learn)].Select();
                    break;
                case Screen.Selection:
                    ShowStages();
                    break;
            }
        }

        private void ShowOverload()
        {
            var button = _modeButtons[(int)GameMode.Overload];
            button.IsLocked = !RecordStore.Records.IsOpen(GameMode.Overload);
            button.Label = WithLock(Words.Of(GameMode.Overload), button.IsLocked);
            _overloadAbout.text = Words.Get(button.IsLocked ? "mode.overload.locked" : "mode.overload.about");
        }

        private static string WithLock(string label, bool isLocked)
        {
            return label + (isLocked ? $"\n<size=28>{Words.Get("stage.locked")}</size>" : "");
        }

        private void SwitchLanguage()
        {
            Words.SwitchLanguage();
            _keying.Show();
        }

        private void CloseSettings()
        {
            Show(Screen.Title);
            _toSettings.Select();
        }

        /// <summary>最後に選んだステージを選んだ状態にする。このモードで未解禁なら、解禁した中で一番先のステージにする。</summary>
        private void ShowStages()
        {
            var mode = StageChoice.Mode;
            _modeName.text = Words.Of(mode);
            for (var i = 0; i < _stageButtons.Length; i++)
            {
                var isLocked = !RecordStore.Records.IsOpen(mode, i);
                _stageButtons[i].IsLocked = isLocked;
                _stageButtons[i].Label = WithLock(Words.Get("stage.name", i + 1), isLocked);
            }

            var index = StageChoice.Index;
            while (index > 0 && _stageButtons[index].IsLocked)
            {
                index--;
            }

            _stageButtons[index].Select();
        }

        private void OnCancel(InputAction.CallbackContext context)
        {
            if (_selection.activeSelf)
            {
                Show(Screen.Modes);
            }
            else if (_modes.activeSelf)
            {
                Show(Screen.Title);
            }
            else if (_settings.activeSelf && !_keying.Cancel())
            {
                CloseSettings();
            }
            else
            {
                return;
            }

            SoundPlayer.Play(Sound.MenuBack);
        }
    }
}
