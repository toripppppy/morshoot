using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Morshoot.Game
{
    /// <summary>1回の挑戦の終わりと、次に進む先への移動。</summary>
    public sealed class GameSession : MonoBehaviour
    {
        [SerializeField] private PlayerBody _player;
        [SerializeField] private EnemySpawner _spawner;
        [SerializeField] private EnemyShots _shots;
        [SerializeField] private ScoreKeeper _score;
        [SerializeField] private Finale _finale;

        [SerializeField] private StageList _stages;

        // いつでもステージ選択へ戻る
        [SerializeField] private InputActionReference _leave;

        private bool _isLeaving;

        /// <summary>体力が尽きたか、クリアしたら true</summary>
        public bool IsOver { get; private set; }

        public bool IsCleared { get; private set; }

        /// <summary>クリアして、次のステージへ進めるなら true</summary>
        public bool CanPlayNext => IsCleared && StageChoice.Index + 1 < _stages.Count;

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
            if (IsOver)
            {
                return;
            }

            if (_spawner.IsWon)
            {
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
                _player.gameObject.SetActive(false);
                _spawner.enabled = false;
                _shots.enabled = false;
            }
        }

        public void PlayNext()
        {
            Leave(() =>
            {
                StageChoice.Index++;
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

        private void OnLeave(InputAction.CallbackContext context)
        {
            LeaveToSelection();
        }
    }
}
