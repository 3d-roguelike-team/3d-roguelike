using UnityEngine;
using UnityEngine.SceneManagement;

namespace Roguelike.Bootstrap
{
    /// <summary>
    /// Entry point of the game. Lives in Bootstrap.unity, the first scene in the build.
    /// Registers Core services, then loads the Run scene.
    /// </summary>
    public class GameBootstrap : MonoBehaviour
    {
        private void Awake()
        {
            RegisterServices();
            SceneManager.LoadScene(SceneNames.Run);
        }

        private void RegisterServices()
        {
            // Services must be registered before Run.unity loads, because its objects
            // may call Services.Get<T>() in their own Awake.
            // Add registrations here as modules implement Core interfaces, for example:
            // Services.Register<IDifficultyProvider>(difficultyClock);
        }
    }
}
