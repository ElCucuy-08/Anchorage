using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

/// <summary>
/// Стандартный шрифт TMP не содержит кириллицы. Этот класс создаёт
/// динамический TMP-шрифт из Open Sans (кириллица поддерживается)
/// и раздаёт его всем текстам в сцене.
/// </summary>
public static class TmpFontFix
{
    static TMP_FontAsset _font;
    static bool _reportedMissing;

    public static TMP_FontAsset Font
    {
        get
        {
            if (_font == null) BuildFont();
            return _font;
        }
    }

    static void BuildFont()
    {
        var source = Resources.Load<Font>("Fonts/OpenSans-Regular");
        if (source == null)
        {
            if (!_reportedMissing)
            {
                Debug.LogWarning("[TmpFontFix] Не найден Resources/Fonts/OpenSans-Regular.ttf");
                _reportedMissing = true;
            }
            return;
        }

        _font = TMP_FontAsset.CreateFontAsset(source);
        if (_font == null) return;

        _font.name = "OpenSans Cyrillic (Runtime)";
        _font.atlasPopulationMode = AtlasPopulationMode.Dynamic;
    }

    public static void ApplyTo(TMP_Text text)
    {
        if (text == null) return;
        var font = Font;
        if (font == null) return;

        if (text.font != font) text.font = font;
        if (font.material != null && text.fontSharedMaterial != font.material)
            text.fontSharedMaterial = font.material;

        text.ForceMeshUpdate();
    }

    public static void ApplyAll()
    {
        if (Font == null) return;

        var texts = Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < texts.Length; i++)
        {
            if (texts[i] == null) continue;
            if (!texts[i].gameObject.scene.IsValid()) continue;
            ApplyTo(texts[i]);
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Bootstrap()
    {
        var runner = new GameObject("TmpFontFix");
        Object.DontDestroyOnLoad(runner);
        runner.AddComponent<TmpFontFixRunner>();
    }
}

public class TmpFontFixRunner : MonoBehaviour
{
    void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        StartCoroutine(ApplyAfterFrame());
    }

    System.Collections.IEnumerator ApplyAfterFrame()
    {
        yield return null;
        TmpFontFix.ApplyAll();
        yield return null;
        TmpFontFix.ApplyAll();
    }
}
