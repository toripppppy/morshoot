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

        // 連打の勢いで再挑戦しないよう、符号のボタンとは分ける
        [SerializeField] private InputActionReference _retry;

        public bool IsOver { get; private set; }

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
            if (!IsOver && _player.Life.IsGone)
            {
                IsOver = true;
                _player.gameObject.SetActive(false);
                _spawner.enabled = false;
            }
        }

        private void OnRetry(InputAction.CallbackContext context)
        {
            if (IsOver)
            {
                SceneManager.LoadScene(gameObject.scene.buildIndex);
            }
        }
    }
}
