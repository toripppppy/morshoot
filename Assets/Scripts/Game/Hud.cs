using UnityEngine;
using UnityEngine.UI;

namespace Morshoot.Game
{
    /// <summary>画面の文字表示。見た目は仮。</summary>
    public sealed class Hud : MonoBehaviour
    {
        [SerializeField] private GameSession _session;
        [SerializeField] private PlayerBody _player;
        [SerializeField] private Text _status;
        [SerializeField] private Text _message;

        private void LateUpdate()
        {
            _status.text = $"LIFE  {_player.Life.Remaining}";
            _message.text = _session.IsOver ? "GAME OVER\n\nPRESS ENTER" : "";
        }
    }
}
