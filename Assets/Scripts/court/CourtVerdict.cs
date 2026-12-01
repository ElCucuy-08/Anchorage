using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Приговор в виде титров: чёрный экран, заголовок и медленно
/// поднимающийся текст. По завершении (или по пробелу) — переход в тюрьму.
/// </summary>
public class CourtVerdict : MonoBehaviour
{
    [Header("Скорость титров")]
    public float scrollSpeed = 92f;

    [Header("Сцена после приговора")]
    public string prisonScene = "map_indor";

    CanvasGroup _group;
    RectTransform _viewport;
    RectTransform _content;
    TMP_Text _body;
    TMP_Text _heading;
    TMP_Text _hint;

    bool _playing;
    bool _scrolling;
    bool _done;
    bool _loading;
    float _viewportHeight;
    float _endY;
    float _doneTime;

    void Awake()
    {
        Build();
        _group.alpha = 0f;
        _group.blocksRaycasts = false;
        _group.interactable = false;
    }

    void Build()
    {
        var canvas = UiFactory.CreateCanvas("VerdictCanvas", 200, false);
        canvas.transform.SetParent(transform, false);
        _group = canvas.gameObject.AddComponent<CanvasGroup>();
        _group.alpha = 0f;

        UiFactory.FullScreenPanel(canvas.transform, "Black", new Color(0.008f, 0.008f, 0.01f, 1f));

        var court = UiFactory.Label(canvas.transform, "Court", "SUPERIOR COURT OF ALASKA", 20f,
            new Color(0.40f, 0.41f, 0.44f, 1f), TextAlignmentOptions.Center, false, 7f);
        court.rectTransform.anchoredPosition = new Vector2(0f, 476f);
        court.rectTransform.sizeDelta = new Vector2(1200f, 40f);

        _heading = UiFactory.Label(canvas.transform, "Heading", "ПРИГОВОР", 74f,
            new Color(0.82f, 0.69f, 0.38f, 1f), TextAlignmentOptions.Center, true, 12f);
        _heading.rectTransform.anchoredPosition = new Vector2(0f, 400f);
        _heading.rectTransform.sizeDelta = new Vector2(1600f, 110f);

        var line = UiFactory.Panel(canvas.transform, "GoldLine", new Color(0.62f, 0.50f, 0.24f, 1f),
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, 338f), new Vector2(720f, 2f));

        _viewport = UiFactory.Rect(canvas.transform, "Viewport",
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, -36f), new Vector2(1500f, 620f));
        _viewport.gameObject.AddComponent<RectMask2D>();

        _content = UiFactory.Rect(_viewport, "Credits",
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, -620f), new Vector2(1400f, 200f));
        _body = _content.gameObject.AddComponent<TextMeshProUGUI>();
        _body.fontSize = 32f;
        _body.color = new Color(0.86f, 0.86f, 0.84f, 1f);
        _body.alignment = TextAlignmentOptions.Center;
        _body.lineSpacing = 8f;
        _body.richText = true;
        _body.raycastTarget = false;
        _body.margin = new Vector4(20f, 10f, 20f, 10f);
        TmpFontFix.ApplyTo(_body);

        _hint = UiFactory.Label(canvas.transform, "Hint", "ПРОБЕЛ — ПРОПУСТИТЬ", 20f,
            new Color(0.36f, 0.37f, 0.40f, 1f), TextAlignmentOptions.Center, false, 4f);
        _hint.rectTransform.anchorMin = new Vector2(0.5f, 0f);
        _hint.rectTransform.anchorMax = new Vector2(0.5f, 0f);
        _hint.rectTransform.pivot = new Vector2(0.5f, 0f);
        _hint.rectTransform.anchoredPosition = new Vector2(0f, 44f);
        _hint.rectTransform.sizeDelta = new Vector2(1200f, 40f);

        _viewportHeight = _viewport.sizeDelta.y;
    }

    public void Play(string heading, string body, string sceneName)
    {
        if (!string.IsNullOrEmpty(sceneName)) prisonScene = sceneName;
        if (!string.IsNullOrEmpty(heading)) _heading.text = heading;

        _body.text = body;
        _body.ForceMeshUpdate();
        float textHeight = Mathf.Max(_body.preferredHeight, 200f);
        _content.sizeDelta = new Vector2(1400f, textHeight + 60f);

        _endY = textHeight + 120f;
        _content.anchoredPosition = new Vector2(0f, -_viewportHeight);
        _scrolling = true;
        _done = false;
        _loading = false;
        _playing = true;
        _doneTime = 0f;

        _hint.text = "ПРОБЕЛ — ПРОПУСТИТЬ";
        TmpFontFix.ApplyTo(_heading);
        TmpFontFix.ApplyTo(_body);
        TmpFontFix.ApplyTo(_hint);

        _group.blocksRaycasts = true;
        _group.interactable = true;
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;

        StopAllCoroutines();
        StartCoroutine(FadeIn());
    }

    IEnumerator FadeIn()
    {
        float t = 0f;
        while (t < 0.7f)
        {
            t += Time.unscaledDeltaTime;
            _group.alpha = Mathf.Clamp01(t / 0.7f);
            yield return null;
        }
        _group.alpha = 1f;
    }

    void Update()
    {
        if (!_playing || _loading) return;

        if (_scrolling)
        {
            // Ограничиваем шаг: после подвисания (загрузка шрифта, шейдеров)
            // титры не должны перескакивать сразу в конец.
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            Vector2 p = _content.anchoredPosition;
            p.y += scrollSpeed * dt;
            _content.anchoredPosition = p;

            if (p.y >= _endY) FinishScroll();
        }
        else if (_done)
        {
            _doneTime += Time.unscaledDeltaTime;
            if (_doneTime > 12f) ContinueToPrison();
        }

        if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) ||
            Input.GetMouseButtonDown(0))
        {
            if (_scrolling)
            {
                _content.anchoredPosition = new Vector2(0f, _endY);
                FinishScroll();
            }
            else
            {
                ContinueToPrison();
            }
        }
    }

    void FinishScroll()
    {
        _scrolling = false;
        _done = true;
        _doneTime = 0f;
        _hint.text = "ПРОБЕЛ — ДАЛЬШЕ В ТЮРЬМУ";
    }

    public void ContinueToPrison()
    {
        if (_loading) return;
        _loading = true;
        _hint.text = "";

        if (SceneFader.Instance != null)
            SceneFader.Instance.FadeToScene(prisonScene);
        else
            SceneManager.LoadScene(prisonScene);
    }
}
