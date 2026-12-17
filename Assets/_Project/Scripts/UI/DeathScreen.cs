using Roguelike.Core;
using Roguelike.Core.Events;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Roguelike.UI
{
    /// <summary>
    /// Shows the death panel when <see cref="PlayerDied"/> is raised. Restart reloads the run scene, which wipes
    /// the run (ARCHITECTURE.md: reload the run scene rather than undo state). Hook <see cref="Restart"/> and
    /// <see cref="ReturnToMainMenu"/> to the panel's buttons.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DeathScreen : MonoBehaviour
    {
        [Tooltip("The death panel. Keep it inactive in the prefab; it's shown when the player dies.")]
        [SerializeField] private GameObject _panel;

        [Tooltip("Scene that Restart loads. Must match Bootstrap's SceneNames.Run.")]
        [SerializeField] private string _runScene = "Run";

        [Tooltip("Scene that Main Menu loads. Must match Bootstrap's SceneNames.MainMenu.")]
        [SerializeField] private string _mainMenuScene = "MainMenu";

        private void Awake()
        {
            if (_panel != null)
            {
                _panel.SetActive(false);
            }
        }

        private void OnEnable()
        {
            EventBus<PlayerDied>.Subscribe(HandlePlayerDied);
        }

        private void OnDisable()
        {
            EventBus<PlayerDied>.Unsubscribe(HandlePlayerDied);
        }

        public void Restart()
        {
            SceneManager.LoadScene(_runScene);
        }

        public void ReturnToMainMenu()
        {
            SceneManager.LoadScene(_mainMenuScene);
        }

        private void HandlePlayerDied(PlayerDied _)
        {
            if (_panel != null)
            {
                _panel.SetActive(true);
            }

            // The run locks the cursor; free it so the buttons can be clicked.
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        [ContextMenu("Debug/Raise PlayerDied")]
        private void DebugRaisePlayerDied()
        {
            if (Application.isPlaying)
            {
                EventBus<PlayerDied>.Raise(new PlayerDied());
            }
        }
    }
}
