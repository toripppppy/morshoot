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
        // 次のステージへ続けて進むときの、自機の位置
        private static Vector3? _arrival;

        [SerializeField] private PlayerBody _player;
        [SerializeField] private EnemySpawner _spawner;
        [SerializeField] private EnemyShots _shots;
        [SerializeField] private ScoreKeeper _score;
        [SerializeField] private Finale _finale;

        [SerializeField] private StageList _stages;

        // いつでもステージ選択へ戻る
        [SerializeField] private InputActionReference _leave;

        private bool _isLeaving;
        private bool _isRecorded;

        /// <summary>前のステージの結果画面から、続けて始まったなら true</summary>
        public bool IsContinued { get; private set; }

        /// <summary>体力が尽きたか、クリアしたら true</summary>
        public bool IsOver { get; private set; }

        public bool IsCleared { get; private set; }

        /// <summary>クリアして、次のステージへ進めるなら true</summary>
        public bool CanPlayNext => IsCleared && !StageChoice.IsTutorial && StageChoice.Index + 1 < _stages.Count;

        private void Awake()
        {
            if (_arrival is { } position)
            {
                IsContinued = true;
                _player.transform.position = position;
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

            if (_spawner.IsWon)
            {
                Record(true);

                // 最後の1打を撃った時点で勝ちが決まる。着弾を待つ間に弾に当たって負けないよう、残りの弾を消す
                _shots.Clear();
                if (_spawner.IsFinished && _spawner.HasBoss && !_finale.IsDone)
                {
                    // ボスが散りきるまで、結果を出さない
                    if (!_finale.IsPlaying)
                    {
                        _finale.Begin();
                    }

                    return;
                }

                IsOver = IsCleared = _spawner.IsFinished;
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
                StageChoice.Index++;
                _arrival = _player.transform.position;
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
                RecordStore.Add(StageChoice.Mode, StageChoice.Index, new ScoreEntry(_score.Score.Points, isCleared));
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
