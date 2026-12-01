using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Единый чёрный занавес для всех переходов между сценами.
/// Живёт между сценами (DontDestroyOnLoad), поэтому меню, суд и тюрьма
/// используют один и тот же плавный переход.
/// </summary>
public class SceneFader : MonoBehaviour
{
    public static SceneFader Instance { get; private set; }

    CanvasGroup _blackGroup;
    CanvasGroup _titleGroup;
    TMP_Text _title;
    TMP_Text _subtitle;
    bool _busy;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Bootstrap()
    {
        if (Instance != null) return;
        var go = new GameObject("SceneFader");
        DontDestroyOnLoad(go);
        go.AddComponent<SceneFader>();
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        BuildOverlay();
    }

    void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    void BuildOverlay()
    {
        var canvas = UiFactory.CreateCanvas("SceneFaderCanvas", 30000, false);
        canvas.transform.SetParent(transform, false);

        var black = UiFactory.FullScreenPanel(canvas.transform, "Black", Color.black);
        _blackGroup = black.gameObject.AddComponent<CanvasGroup>();
        _blackGroup.alpha = 1f;
        _blackGroup.blocksRaycasts = false;
        _blackGroup.interactable = false;

        var titleRoot = UiFactory.Rect(canvas.transform, "TitleRoot",
            Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        titleRoot.offsetMin = Vector2.zero;
        titleRoot.offsetMax = Vector2.zero;
        _titleGroup = titleRoot.gameObject.AddComponent<CanvasGroup>();
        _titleGroup.alpha = 0f;
        _titleGroup.blocksRaycasts = false;
        _titleGroup.interactable = false;

        var line = UiFactory.Panel(titleRoot, "Line", new Color(0.72f, 0.16f, 0.12f, 1f),
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, 82f), new Vector2(280f, 3f));

        _title = UiFactory.Label(titleRoot, "Title", "ТЮРЬМА АНКОРИДЖА", 68f,
            new Color(0.93f, 0.91f, 0.86f, 1f), TextAlignmentOptions.Center, true, 10f);
        _title.rectTransform.anchoredPosition = new Vector2(0f, 10f);
        _title.rectTransform.sizeDelta = new Vector2(1600f, 140f);

        _subtitle = UiFactory.Label(titleRoot, "Subtitle", "ИСПРАВИТЕЛЬНЫЙ КОМПЛЕКС · АЛЯСКА", 26f,
            new Color(0.62f, 0.62f, 0.65f, 1f), TextAlignmentOptions.Center, false, 5f);
        _subtitle.rectTransform.anchoredPosition = new Vector2(0f, -58f);
        _subtitle.rectTransform.sizeDelta = new Vector2(1600f, 60f);
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        StopAllCoroutines();
        _busy = false;
        _blackGroup.alpha = 1f;
        _titleGroup.alpha = 0f;
        StartCoroutine(FadeInRoutine(scene.name));
    }

    IEnumerator FadeInRoutine(string sceneName)
    {
        if (sceneName == "map_indor")
        {
            ShowLocationTitle();
            yield return FadeCanvasGroup(_titleGroup, 0f, 1f, 0.35f);
            yield return new WaitForSecondsRealtime(1.6f);
            yield return FadeCanvasGroup(_titleGroup, 1f, 0f, 0.45f);
            yield return FadeCanvasGroup(_blackGroup, 1f, 0f, 1.0f);
        }
        else
        {
            yield return FadeCanvasGroup(_blackGroup, 1f, 0f, 0.8f);
        }
    }

    void ShowLocationTitle()
    {
        _title.text = "ТЮРЬМА АНКОРИДЖА";
        _subtitle.text = "ИСПРАВИТЕЛЬНЫЙ КОМПЛЕКС · АЛЯСКА";
        TmpFontFix.ApplyTo(_title);
        TmpFontFix.ApplyTo(_subtitle);
    }

    public void FadeToScene(string sceneName, float fadeOutDuration = 0.7f)
    {
        if (_busy) return;
        _busy = true;
        StopAllCoroutines();
        StartCoroutine(FadeOutRoutine(sceneName, fadeOutDuration));
    }

    IEnumerator FadeOutRoutine(string sceneName, float duration)
    {
        yield return FadeCanvasGroup(_titleGroup, _titleGroup.alpha, 0f, 0.2f);
        yield return FadeCanvasGroup(_blackGroup, _blackGroup.alpha, 1f, duration);

        var op = SceneManager.LoadSceneAsync(sceneName);
        if (op == null)
        {
            Debug.LogError("[SceneFader] Не удалось загрузить сцену: " + sceneName +
                           ". Добавьте её в Build Settings.");
            _busy = false;
            yield break;
        }

        while (!op.isDone) yield return null;
        _busy = false;
    }

    static IEnumerator FadeCanvasGroup(CanvasGroup group, float from, float to, float duration)
    {
        if (group == null) yield break;
        if (duration <= 0f)
        {
            group.alpha = to;
            yield break;
        }

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            group.alpha = Mathf.Lerp(from, to, Mathf.Clamp01(elapsed / duration));
            yield return null;
        }
        group.alpha = to;
    }
}
