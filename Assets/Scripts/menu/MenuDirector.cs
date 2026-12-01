using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Собирает главное меню целиком в рантайме: фон, снег, заголовок и кнопки.
/// В сцене достаточно пустого объекта с этим компонентом.
/// </summary>
public class MenuDirector : MonoBehaviour
{
    [Header("Сцена суда")]
    public string courtScene = "Court";

    static readonly Color Ink = new Color(0.91f, 0.90f, 0.87f, 1f);
    static readonly Color Gold = new Color(0.80f, 0.67f, 0.36f, 1f);
    static readonly Color Grey = new Color(0.52f, 0.53f, 0.56f, 1f);
    static readonly Color DarkRed = new Color(0.62f, 0.14f, 0.12f, 1f);

    class Flake
    {
        public RectTransform rect;
        public Image image;
        public float speed;
        public float drift;
        public float phase;
    }

    Flake[] _flakes;
    TextMeshProUGUI _title;
    bool _starting;

    void Start()
    {
        UiFactory.EnsureEventSystem();
        BuildCamera();
        var canvas = UiFactory.CreateCanvas("MenuCanvas", 10);
        BuildBackground(canvas.transform);
        BuildSnow(canvas.transform);
        BuildLabels(canvas.transform);
        BuildButtons(canvas.transform);
    }

    void Update()
    {
        AnimateSnow();

        if (_title != null)
        {
            float a = 0.93f + Mathf.Sin(Time.unscaledTime * 1.4f) * 0.04f;
            var c = _title.color;
            c.a = a;
            _title.color = c;
        }

        if (_starting) return;

        if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) ||
            Input.GetKeyDown(KeyCode.Space))
        {
            StartGame();
        }
        else if (Input.GetKeyDown(KeyCode.Escape))
        {
            QuitGame();
        }
    }

    void BuildCamera()
    {
        if (Camera.main != null) return;
        var go = new GameObject("MenuCamera", typeof(Camera), typeof(AudioListener));
        go.tag = "MainCamera";
        var cam = go.GetComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.012f, 0.017f, 0.026f, 1f);
        cam.orthographic = true;
        go.transform.position = new Vector3(0f, 0f, -10f);
    }

    void BuildBackground(Transform parent)
    {
        var gradient = UiFactory.FullScreenPanel(parent, "Gradient",
            new Color(0.05f, 0.07f, 0.10f, 1f));
        gradient.sprite = UiFactory.VerticalGradient(
            new Color(0.055f, 0.075f, 0.105f, 1f),
            new Color(0.005f, 0.008f, 0.012f, 1f));
        gradient.type = Image.Type.Simple;
        gradient.raycastTarget = false;

        // Мягкое холодное свечение сверху.
        var glow = UiFactory.Panel(parent, "Glow", new Color(0.20f, 0.32f, 0.45f, 0.10f),
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, 120f), new Vector2(1500f, 700f));
        glow.sprite = UiFactory.SoftCircle();
        glow.type = Image.Type.Simple;
        glow.raycastTarget = false;

        // Тёмные полосы сверху и снизу — кинематографичность.
        var top = UiFactory.Panel(parent, "TopBar", new Color(0f, 0f, 0f, 0.55f),
            new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
            Vector2.zero, new Vector2(0f, 70f));
        top.rectTransform.offsetMin = new Vector2(0f, -70f);
        top.rectTransform.offsetMax = Vector2.zero;

        var bottom = UiFactory.Panel(parent, "BottomBar", new Color(0f, 0f, 0f, 0.55f),
            new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f),
            Vector2.zero, new Vector2(0f, 70f));
        bottom.rectTransform.offsetMin = Vector2.zero;
        bottom.rectTransform.offsetMax = new Vector2(0f, 70f);
    }

    void BuildSnow(Transform parent)
    {
        var root = UiFactory.Rect(parent, "Snow", Vector2.zero, Vector2.one,
            new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        root.offsetMin = Vector2.zero;
        root.offsetMax = Vector2.zero;
        root.gameObject.AddComponent<RectMask2D>().padding = Vector4.zero;

        var sprite = UiFactory.SoftCircle();
        _flakes = new Flake[84];
        for (int i = 0; i < _flakes.Length; i++)
        {
            float size = Random.Range(2.5f, 7.5f);
            var image = UiFactory.Panel(root, "Flake" + i,
                new Color(0.92f, 0.95f, 1f, Random.Range(0.12f, 0.55f)),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(Random.Range(-980f, 980f), Random.Range(-560f, 560f)),
                new Vector2(size, size));
            image.sprite = sprite;
            image.type = Image.Type.Simple;

            _flakes[i] = new Flake
            {
                rect = image.rectTransform,
                image = image,
                speed = Random.Range(22f, 95f),
                drift = Random.Range(5f, 24f),
                phase = Random.Range(0f, Mathf.PI * 2f)
            };
        }
    }

    void AnimateSnow()
    {
        if (_flakes == null) return;
        float dt = Time.unscaledDeltaTime;
        float t = Time.unscaledTime;

        for (int i = 0; i < _flakes.Length; i++)
        {
            var f = _flakes[i];
            var p = f.rect.anchoredPosition;
            p.y -= f.speed * dt;
            p.x += Mathf.Sin(t * 0.7f + f.phase) * f.drift * dt;

            if (p.y < -570f)
            {
                p.y = 570f;
                p.x = Random.Range(-980f, 980f);
            }
            if (p.x < -990f) p.x = 990f;
            else if (p.x > 990f) p.x = -990f;

            f.rect.anchoredPosition = p;
        }
    }

    void BuildLabels(Transform parent)
    {
        var dept = UiFactory.Label(parent, "Dept", "DEPARTMENT OF CORRECTIONS", 20f,
            Grey, TextAlignmentOptions.Left, false, 4f);
        var drt = dept.rectTransform;
        drt.anchorMin = new Vector2(0f, 1f);
        drt.anchorMax = new Vector2(0f, 1f);
        drt.pivot = new Vector2(0f, 1f);
        drt.anchoredPosition = new Vector2(60f, -28f);
        drt.sizeDelta = new Vector2(700f, 34f);

        var caseLabel = UiFactory.Label(parent, "Case", "CASE № 2026-AL-0417", 20f,
            Grey, TextAlignmentOptions.Right, false, 4f);
        var crt = caseLabel.rectTransform;
        crt.anchorMin = new Vector2(1f, 1f);
        crt.anchorMax = new Vector2(1f, 1f);
        crt.pivot = new Vector2(1f, 1f);
        crt.anchoredPosition = new Vector2(-60f, -28f);
        crt.sizeDelta = new Vector2(700f, 34f);

        _title = UiFactory.Label(parent, "Title", "ANCHORAGE", 158f,
            Ink, TextAlignmentOptions.Center, true, 20f);
        _title.rectTransform.anchoredPosition = new Vector2(0f, 175f);
        _title.rectTransform.sizeDelta = new Vector2(1700f, 240f);
        UiFactory.AddOutline(_title, new Color(0f, 0f, 0f, 0.8f), new Vector2(3f, -3f));

        var subtitle = UiFactory.Label(parent, "Subtitle", "АЛЯСКА  ·  2026", 34f,
            Gold, TextAlignmentOptions.Center, false, 9f);
        subtitle.rectTransform.anchoredPosition = new Vector2(0f, 42f);
        subtitle.rectTransform.sizeDelta = new Vector2(1200f, 60f);

        var line = UiFactory.Panel(parent, "Line", DarkRed,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, -2f), new Vector2(440f, 3f));

        var desc = UiFactory.Label(parent, "Description",
            "Вы приехали за лучшей жизнью.<br>Аляска приготовила вам другую.", 27f,
            new Color(0.62f, 0.63f, 0.66f, 1f), TextAlignmentOptions.Center);
        desc.rectTransform.anchoredPosition = new Vector2(0f, -96f);
        desc.rectTransform.sizeDelta = new Vector2(1000f, 100f);

        var footer = UiFactory.Label(parent, "Footer", "ENTER — НАЧАТЬ ДЕЛО   ·   ESC — ВЫХОД", 18f,
            new Color(0.38f, 0.39f, 0.42f, 1f), TextAlignmentOptions.Center, false, 3f);
        footer.rectTransform.anchorMin = new Vector2(0.5f, 0f);
        footer.rectTransform.anchorMax = new Vector2(0.5f, 0f);
        footer.rectTransform.pivot = new Vector2(0.5f, 0f);
        footer.rectTransform.anchoredPosition = new Vector2(0f, 24f);
        footer.rectTransform.sizeDelta = new Vector2(1200f, 40f);

        var version = UiFactory.Label(parent, "Version", "v0.1", 16f,
            new Color(0.30f, 0.31f, 0.34f, 1f), TextAlignmentOptions.Right);
        version.rectTransform.anchorMin = new Vector2(1f, 0f);
        version.rectTransform.anchorMax = new Vector2(1f, 0f);
        version.rectTransform.pivot = new Vector2(1f, 0f);
        version.rectTransform.anchoredPosition = new Vector2(-34f, 28f);
        version.rectTransform.sizeDelta = new Vector2(200f, 30f);
    }

    void BuildButtons(Transform parent)
    {
        var start = UiFactory.TextButton(parent, "StartButton", "НАЧАТЬ ДЕЛО",
            new Vector2(0f, -278f), new Vector2(470f, 96f), StartGame,
            new Color(0.10f, 0.12f, 0.15f, 0.96f), new Color(1f, 0.88f, 0.60f, 1f),
            Gold, 30f);
        var startAccent = UiFactory.Panel(start.transform, "Accent", DarkRed,
            new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f),
            Vector2.zero, new Vector2(6f, 0f));
        startAccent.rectTransform.offsetMin = Vector2.zero;
        startAccent.rectTransform.offsetMax = new Vector2(6f, 0f);

        var quit = UiFactory.TextButton(parent, "QuitButton", "ВЫХОД",
            new Vector2(0f, -392f), new Vector2(470f, 70f), QuitGame,
            new Color(0.055f, 0.06f, 0.075f, 0.85f), new Color(0.35f, 0.30f, 0.22f, 1f),
            new Color(0.55f, 0.56f, 0.60f, 1f), 23f);
        var quitAccent = UiFactory.Panel(quit.transform, "Accent", new Color(0.25f, 0.26f, 0.29f, 1f),
            new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f),
            Vector2.zero, new Vector2(4f, 0f));
        quitAccent.rectTransform.offsetMin = Vector2.zero;
        quitAccent.rectTransform.offsetMax = new Vector2(4f, 0f);
    }

    public void StartGame()
    {
        if (_starting) return;
        _starting = true;

        if (SceneFader.Instance != null)
            SceneFader.Instance.FadeToScene(courtScene);
        else
            SceneManager.LoadScene(courtScene);
    }

    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
