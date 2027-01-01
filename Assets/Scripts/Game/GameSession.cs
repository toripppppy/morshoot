using System;
using Morshoot.Core;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Morshoot.Game
{
    /// <summary>1回の挑戦の終わりと、次に進む先への移動。</summary>
    [AutoStaticsCleanup]
    public sealed partial class GameSession : MonoBehaviour
    {
        // 次のステージへ続けて進むときの、自機の位置と、結果画面を出していたか
        private static (Vector3 Position, bool WasOver)? _arrival;

        [SerializeField] private GameTuning _tuning;
        [SerializeField] private PlayerBody _player;
        [SerializeField] private EnemySpawner _spawner;
        [SerializeField] private EnemyShots _shots;
        [SerializeField] private ScoreKeeper _score;
        [SerializeField] private Finale _finale;
        [SerializeField] private WordBonusDisplay _bonus;

        [SerializeField] private StageList _stages;

        // いつでもステージ選択へ戻る
        [SerializeField] private InputActionReference _leave;

        private bool _isLeaving;
        private bool _isRecorded;
        private float _rest;

        /// <summary>この場面で遊ぶステージ。次へ進む途中でも変わらない。STAGE 1 を0とする</summary>
        public int Stage { get; private set; }

        /// <summary>前のステージの結果画面から、続けて始まったなら true</summary>
        public bool IsContinued { get; private set; }

        /// <summary>結果を出しているなら true。体力が尽きたときと、クリア画面のあるステージをクリアしたとき</summary>
        public bool IsOver { get; private set; }

        public bool IsCleared { get; private set; }

        /// <summary>この挑戦で、初めて OVERLOAD が選べるようになったなら true</summary>
        public bool HasOpenedOverload { get; private set; }

        /// <summary>クリアして、次のステージへ進めるなら true</summary>
        public bool CanPlayNext => IsCleared && !StageChoice.IsTutorial && Stage + 1 < _stages.Count;

        private void Awake()
        {
            Stage = StageChoice.Index;
            RunLog.Forget(Stage);
            if (_arrival is { } arrival)
            {
                IsContinued = arrival.WasOver;
                _player.transform.position = arrival.Position;
                _arrival = null;
            }
        }

        private void OnEnable()
        {
            _leave.action.performed += OnLeave;
            _leave.action.Enable();
        }

        private void OnDisable()
        {
            _leave.action.Disable();
            _leave.action.performed -= OnLeave;
        }

        private void LateUpdate()
        {
            // 練習の終わりは Tutorial が決める
            if (IsOver || StageChoice.IsTutorial)
            {
                return;
            }

            // 最後の弾が着く前に体力が尽きていれば、その後に着いても負け
            if (_spawner.IsWon && !_player.Life.IsGone)
            {
                Record(true);

                // 最後の弾が着いた時点で勝ちが決まる。演出の間に弾が残らないようにする
                _shots.Clear();
                if (!_spawner.IsFinished)
                {
                    return;
                }

                if (_spawner.HasBoss && !_finale.IsDone)
                {
                    // ボスが散りきるまで、先へ進まない
                    if (!_finale.IsPlaying)
                    {
                        _finale.Begin();
                    }

                    return;
                }

                IsCleared = true;
                Finish();
            }
            else if (_player.Life.IsGone)
            {
                IsOver = true;
                Record(false);
                _player.gameObject.SetActive(false);
                _spawner.enabled = false;
                _shots.enabled = false;
            }
        }

        /// <summary>LEARN と最後のステージでは結果を出し、ほかはそのまま次のステージへ進む。</summary>
        private void Finish()
        {
            if (StageChoice.Mode == GameMode.Learn || !CanPlayNext)
            {
                IsOver = true;
            }
            else if (!_bonus.IsShowing)
            {
                // ボスのボーナスの文字が消えてから、ひと呼吸おく
                _rest += Time.deltaTime;
                if (_rest >= _tuning.NextStageDelay)
                {
                    // ボタンを押さずに進むため、始まりの音をここで鳴らす
                    SoundPlayer.Play(Sound.MenuStart);
                    PlayNext();
                }
            }
        }

        /// <summary>練習を最後まで終えたとき、Tutorial から呼ぶ。</summary>
        public void CompleteTutorial()
        {
            IsOver = IsCleared = true;
        }

        /// <summary>次のステージを始める。場面が続いて見えるよう、自機の位置を引き継ぐ。</summary>
        public void PlayNext()
        {
            Leave(() =>
            {
                StageChoice.Index = Stage + 1;
                _arrival = (_player.transform.position, IsOver);
                SceneManager.LoadScene(gameObject.scene.buildIndex);
            });
        }

        public void Retry()
        {
            Leave(() => SceneManager.LoadScene(gameObject.scene.buildIndex));
        }

        public void LeaveToSelection()
        {
            Leave(Menu.OpenSelection);
        }

        public void LeaveToModes()
        {
            Leave(Menu.OpenModes);
        }

        public void LeaveToTitle()
        {
            Leave(Menu.OpenTitle);
        }

        // 演出や結果画面の途中で閉じても残るよう、勝ち負けが決まった時点で記録する
        private void Record(bool isCleared)
        {
            if (!_isRecorded)
            {
                _isRecorded = true;
                var entry = _score.Entry(isCleared);
                var wasOpen = RecordStore.Records.IsOpen(GameMode.Overload);
                RecordStore.Add(StageChoice.Mode, Stage, entry);
                HasOpenedOverload = !wasOpen && RecordStore.Records.IsOpen(GameMode.Overload);
                if (isCleared)
                {
                    RunLog.Record(Stage, entry);
                }
            }
        }

        // 決定とクリックなどが同じフレームに重なっても、行き先は最初の1つだけにする
        private void Leave(Action go)
        {
            if (!_isLeaving)
            {
                _isLeaving = true;
                _score.CarryOverStudy();
                go();
            }
        }

        // 入ってきた画面へ戻る
        private void OnLeave(InputAction.CallbackContext context)
        {
            if (_isLeaving)
            {
                return;
            }

            SoundPlayer.Play(Sound.MenuBack);
            if (StageChoice.IsTutorial)
            {
                LeaveToTitle();
            }
            else
            {
                LeaveToSelection();
            }
        }
    }
}
