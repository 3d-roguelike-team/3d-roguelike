using UnityEngine;
using UnityEngine.SceneManagement;

namespace Roguelike.UI
{
    /// <summary>
    /// The start screen in MainMenu.unity. Hook <see cref="Play"/> and <see cref="Quit"/> to the buttons' On Click.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MainMenu : MonoBehaviour
    {
        [Tooltip("Scene that Play loads. Must match a scene in the build list (Bootstrap's SceneNames.Run).")]
        [SerializeField] private string _playScene = "Run";

        private void OnEnable()
        {
            // The player locks the cursor during a run, so free it whenever the menu shows.
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        public void Play()
        {
            SceneManager.LoadScene(_playScene);
        }

        public void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
