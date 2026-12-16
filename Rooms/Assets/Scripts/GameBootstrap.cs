using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

// Starts the game automatically when you press Play in ANY scene.
// It removes the sample scene's camera, light and volume, then creates the GameManager,
// which builds the lobby, courtyard and rooms out of code.
public static class GameBootstrap
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Start()
    {
        if (Object.FindAnyObjectByType<GameManager>() != null) return;

        foreach (var go in SceneManager.GetActiveScene().GetRootGameObjects())
        {
            if (go.GetComponentInChildren<Camera>() || go.GetComponentInChildren<Light>() || go.GetComponentInChildren<Volume>())
                Object.Destroy(go);
        }

        new GameObject("Game Manager").AddComponent<GameManager>();
    }
}
