using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Единая сборка сцен игры: меню -> суд -> тюрьма.
/// Запуск из меню Anchorage/Собрать сцены или батчем:
/// -executeMethod AnchorageSetup.Build
/// </summary>
public static class AnchorageSetup
{
    const string OldCourtPath = "Assets/court/nigga.unity";
    const string CourtPath = "Assets/Scene/Court.unity";
    const string MenuPath = "Assets/Scene/MainMenu.unity";
    const string PrisonPath = "Assets/Scene/map_indor.unity";

    [MenuItem("Anchorage/Собрать сцены")]
    public static void Build()
    {
        try
        {
            AssetDatabase.Refresh();
            EnsureFolder("Assets/Scene");

            string courtPath = PrepareCourtScene();
            SetupCourt(courtPath);
            SetupMenu();
            SetupBuildSettings(courtPath);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[AnchorageSetup] Готово.");
        }
        catch (System.Exception error)
        {
            Debug.LogError("[AnchorageSetup] Ошибка: " + error);
            throw;
        }
    }

    // ------------------------------------------------------------------ сцены

    static string PrepareCourtScene()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        if (!File.Exists(CourtPath) && File.Exists(OldCourtPath))
        {
            string result = AssetDatabase.MoveAsset(OldCourtPath, CourtPath);
            if (!string.IsNullOrEmpty(result))
                throw new IOException("Не удалось перенести сцену суда: " + result);
            Debug.Log("[AnchorageSetup] Сцена суда перенесена в " + CourtPath);
        }

        if (!File.Exists(CourtPath))
            throw new FileNotFoundException("Не найдена сцена суда: " + CourtPath);

        return CourtPath;
    }

    static void SetupCourt(string courtPath)
    {
        var scene = EditorSceneManager.OpenScene(courtPath, OpenSceneMode.Single);

        var director = Object.FindFirstObjectByType<CourtDirector>(FindObjectsInactive.Include);
        if (director == null)
        {
            var go = new GameObject("CourtDirector");
            director = go.AddComponent<CourtDirector>();
            Debug.Log("[AnchorageSetup] CourtDirector добавлен в сцену суда.");
        }

        director.prisonScene = "map_indor";
        director.shotDuration = 3.2f;
        director.captionFade = 0.4f;

        // Меню вопроса в редакторе тоже должно выглядеть читаемо.
        var cs = Object.FindFirstObjectByType<CanvasScaler>(FindObjectsInactive.Include);
        if (cs != null)
        {
            cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            cs.referenceResolution = new Vector2(1920f, 1080f);
            cs.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            cs.matchWidthOrHeight = 0.5f;
        }

        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene, courtPath))
            throw new IOException("Не удалось сохранить сцену суда.");

        Debug.Log("[AnchorageSetup] Сцена суда сохранена: " + courtPath);
    }

    static void SetupMenu()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var camGo = new GameObject("MenuCamera", typeof(Camera), typeof(AudioListener));
        camGo.tag = "MainCamera";
        var cam = camGo.GetComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.012f, 0.017f, 0.026f, 1f);
        cam.orthographic = true;
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 100f;
        camGo.transform.position = new Vector3(0f, 0f, -10f);

        var director = Object.FindFirstObjectByType<MenuDirector>(FindObjectsInactive.Include);
        if (director == null)
        {
            var go = new GameObject("MenuDirector");
            director = go.AddComponent<MenuDirector>();
        }
        director.courtScene = "Court";

        if (!EditorSceneManager.SaveScene(scene, MenuPath))
            throw new IOException("Не удалось сохранить сцену меню.");

        Debug.Log("[AnchorageSetup] Сцена меню сохранена: " + MenuPath);
    }

    static void SetupBuildSettings(string courtPath)
    {
        var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene>
        {
            new EditorBuildSettingsScene(MenuPath, true),
            new EditorBuildSettingsScene(courtPath, true)
        };

        if (File.Exists(PrisonPath))
            scenes.Add(new EditorBuildSettingsScene(PrisonPath, true));
        else
            Debug.LogWarning("[AnchorageSetup] Не найдена сцена тюрьмы: " + PrisonPath);

        // Остальные сцены проекта сохраняем в конце списка, чтобы не потерять их.
        var current = EditorBuildSettings.scenes;
        for (int i = 0; i < current.Length; i++)
        {
            string path = current[i].path;
            if (path == MenuPath || path == courtPath || path == PrisonPath) continue;
            scenes.Add(new EditorBuildSettingsScene(path, false));
        }

        EditorBuildSettings.scenes = scenes.ToArray();
        Debug.Log("[AnchorageSetup] Build Settings обновлены: " + scenes.Count + " сцен.");
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;

        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        string name = Path.GetFileName(path);
        if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, name);
    }
}
