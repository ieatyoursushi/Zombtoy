using UnityEngine;
using UnityEngine.SceneManagement;

// Unity 6 no longer initializes the skybox ambient and reflection probes
// automatically for these two legacy scenes with no baked lighting data.
static class LegacySkyLighting
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register()
    {
        SceneManager.sceneLoaded -= Refresh;
        SceneManager.sceneLoaded += Refresh;
    }

    static void Refresh(UnityEngine.SceneManagement.Scene scene, LoadSceneMode mode)
    {
        if (scene.name == "Level1" || scene.name == "Level3")
            DynamicGI.UpdateEnvironment();
    }
}
