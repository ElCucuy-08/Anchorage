using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Keeps the camera near clip plane smaller than the player's collision radius.
/// The prison scene scales the FPSController down, so the stock 0.3 near plane
/// ends up in front of the wall when the player is pressed against it, which
/// lets the player see through walls. A small near plane fixes that everywhere.
/// </summary>
public static class CameraNearClipFix
{
    const float NearClip = 0.05f;

    const string PrisonScene = "Assets/Scene/map_indor.unity";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Init()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        Apply(SceneManager.GetActiveScene());
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        Apply(scene);
    }

    static void Apply(Scene scene)
    {
        // Only the prison scales the player down far enough for this to matter;
        // leave the other scenes' cameras untouched.
        if (scene.path != PrisonScene) return;

        var cameras = Object.FindObjectsByType<Camera>(FindObjectsSortMode.None);
        for (int i = 0; i < cameras.Length; i++)
        {
            if (cameras[i] != null && cameras[i].nearClipPlane > NearClip)
                cameras[i].nearClipPlane = NearClip;
        }
    }
}
