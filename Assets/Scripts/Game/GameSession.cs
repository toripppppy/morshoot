using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Morshoot.Game
{
    /// <summary>1回の挑戦の終わりと、再挑戦。</summary>
    public sealed class GameSession : MonoBehaviour
    {
        [SerializeField] private PlayerBody _player;
        [SerializeField] private EnemySpawner _spawner;
        [SerializeField] private EnemyShots _shots;
        [SerializeField] private ScoreKeeper _score;
        [SerializeField] private Finale _finale;

        // 連打の勢いで再挑戦しないよう、符号のボタンとは分ける
        [SerializeField] private InputActionReference _retry;

        /// <summary>体力が尽きたか、クリアしたら true</summary>
        public bool IsOver { get; private set; }

        public bool IsCleared { get; private set; }

        private void OnEnable()
        {
            _retry.action.performed += OnRetry;
            _retry.action.Enable();
        }

        private void OnDisable()
        {
            _retry.action.Disable();
            _retry.action.performed -= OnRetry;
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

        private void OnRetry(InputAction.CallbackContext context)
        {
            if (IsOver)
            {
                _score.CarryOverStudy();
                SceneManager.LoadScene(gameObject.scene.buildIndex);
            }
        }
    }
}
