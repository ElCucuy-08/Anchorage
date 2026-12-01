using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Режиссёр судебной сцены: строит фигуры судьи, присяжных и подсудимого,
/// играет вступительную кино-сцену (мы → судья → присяжные), а затем
/// отдаёт управление вопросам CourtManager и титрам приговора.
/// </summary>
public class CourtDirector : MonoBehaviour
{
    [Header("Интро")]
    public float shotDuration = 3.2f;
    public float captionFade = 0.4f;

    [Header("После приговора")]
    public string prisonScene = "map_indor";

    CourtManager _manager;
    Camera _cam;
    CameraLook _look;

    GameObject _defendant;
    CanvasGroup _captionGroup;
    CanvasGroup _barsGroup;
    TMP_Text _caption;
    CourtVerdict _verdict;

    bool _introRunning;
    bool _skipIntro;
    float _introTime;

    Material _suitNavy, _suitCharcoal, _suitBrown, _suitGreen;
    Material _skin, _skinDark, _shirt, _robe, _hair, _hairGrey;
    Material _orange, _metal, _wood, _gold, _black;
    Material _flagBlue, _flagRed, _flagWhite, _flagYellow;

    Color _ink = new Color(0.90f, 0.89f, 0.86f, 1f);
    Color _goldColor = new Color(0.80f, 0.67f, 0.36f, 1f);

    public void Launch(CourtManager manager)
    {
        _manager = manager;
        _cam = Camera.main;
        if (_cam == null) _cam = Object.FindFirstObjectByType<Camera>();
        if (_cam == null)
        {
            Debug.LogError("[CourtDirector] В сцене нет камеры.");
            _manager.BeginQuestions();
            return;
        }

        _look = _cam.GetComponent<CameraLook>();
        CreateMaterials();
        BuildCharacters();
        BuildLights();
        BuildPlaqueAndFlags();
        BuildCinemaUI();
        BuildVerdict();
        PrepareQuestionUI();

        _manager.SetUIVisible(false);
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;

        StartCoroutine(RunIntro());
    }

    // ------------------------------------------------------------------ материалы

    void CreateMaterials()
    {
        _suitNavy = Mat(new Color(0.09f, 0.11f, 0.17f));
        _suitCharcoal = Mat(new Color(0.13f, 0.13f, 0.15f));
        _suitBrown = Mat(new Color(0.20f, 0.14f, 0.10f));
        _suitGreen = Mat(new Color(0.10f, 0.15f, 0.12f));
        _skin = Mat(new Color(0.78f, 0.59f, 0.46f));
        _skinDark = Mat(new Color(0.49f, 0.33f, 0.23f));
        _shirt = Mat(new Color(0.84f, 0.84f, 0.81f));
        _robe = Mat(new Color(0.045f, 0.045f, 0.055f));
        _hair = Mat(new Color(0.07f, 0.055f, 0.045f));
        _hairGrey = Mat(new Color(0.28f, 0.28f, 0.30f));
        _orange = Mat(new Color(0.82f, 0.33f, 0.08f));
        _metal = Mat(new Color(0.62f, 0.64f, 0.67f), 0.55f, 0.8f);
        _wood = Mat(new Color(0.29f, 0.16f, 0.075f), 0.25f);
        _gold = Mat(new Color(0.80f, 0.66f, 0.30f), 0.55f, 0.7f);
        _black = Mat(new Color(0.02f, 0.02f, 0.025f));
        _flagBlue = Mat(new Color(0.05f, 0.11f, 0.30f));
        _flagRed = Mat(new Color(0.56f, 0.07f, 0.09f));
        _flagWhite = Mat(new Color(0.86f, 0.86f, 0.83f));
        _flagYellow = Mat(new Color(0.92f, 0.78f, 0.25f));
    }

    Material Mat(Color color, float smoothness = 0.12f, float metallic = 0f)
    {
        var m = new Material(Shader.Find("Standard"));
        m.color = color;
        m.SetFloat("_Glossiness", smoothness);
        m.SetFloat("_Metallic", metallic);
        return m;
    }

    // ------------------------------------------------------------------ фигуры

    void BuildCharacters()
    {
        var root = new GameObject("CIN_Characters").transform;
        float floorY = _cam.transform.position.y - 1.48f;

        _defendant = BuildStandingHumanoid(root, "CIN_Defendant",
            new Vector3(_cam.transform.position.x, floorY, _cam.transform.position.z),
            Quaternion.Euler(0f, _cam.transform.eulerAngles.y, 0f));

        // Судья за трибуной.
        BuildSeatedHumanoid(root, "CIN_Judge", new Vector3(626.07f, 337.05f, -92.55f), 0f,
            true, _robe, _skin, _hair, 0);

        // Присяжные: два ряда по четыре человека.
        float[] xs = { 623.18f, 625.45f, 628.70f, 631.02f };
        float y = 335.72f;
        Material[] suits = { _suitNavy, _suitCharcoal, _suitBrown, _suitGreen };

        for (int row = 0; row < 3; row++)
        {
            float z = -86.35f + row * 1.30f;
            for (int i = 0; i < xs.Length; i++)
            {
                int index = row * xs.Length + i;
                BuildSeatedHumanoid(root, "CIN_Juror_" + index,
                    new Vector3(xs[i], y, z), 180f, false,
                    suits[(index + row) % suits.Length],
                    (index % 3 == 0) ? _skinDark : _skin,
                    (index % 4 == 1) ? _hairGrey : _hair,
                    index);
            }
        }

        BuildGavel(root, floorY);
    }

    GameObject BuildStandingHumanoid(Transform parent, string name, Vector3 position, Quaternion rotation)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.SetPositionAndRotation(position, rotation);

        var t = go.transform;
        Part(t, PrimitiveType.Cube, "ShoeL", new Vector3(-0.13f, 0.045f, 0.05f), new Vector3(0.17f, 0.09f, 0.32f), _black);
        Part(t, PrimitiveType.Cube, "ShoeR", new Vector3(0.13f, 0.045f, 0.05f), new Vector3(0.17f, 0.09f, 0.32f), _black);
        Part(t, PrimitiveType.Cube, "LegL", new Vector3(-0.12f, 0.44f, 0f), new Vector3(0.17f, 0.78f, 0.19f), _orange);
        Part(t, PrimitiveType.Cube, "LegR", new Vector3(0.12f, 0.44f, 0f), new Vector3(0.17f, 0.78f, 0.19f), _orange);
        Part(t, PrimitiveType.Cube, "Hips", new Vector3(0f, 0.86f, 0f), new Vector3(0.43f, 0.16f, 0.25f), _orange);
        Part(t, PrimitiveType.Cube, "Torso", new Vector3(0f, 1.16f, 0f), new Vector3(0.47f, 0.55f, 0.28f), _orange);
        Part(t, PrimitiveType.Cube, "Belt", new Vector3(0f, 0.90f, 0f), new Vector3(0.48f, 0.06f, 0.29f), _black);
        Part(t, PrimitiveType.Cube, "Collar", new Vector3(0f, 1.41f, 0.145f), new Vector3(0.17f, 0.08f, 0.02f), _shirt);
        Part(t, PrimitiveType.Cylinder, "Neck", new Vector3(0f, 1.45f, 0f), new Vector3(0.10f, 0.06f, 0.10f), _skin);

        Part(t, PrimitiveType.Sphere, "Head", new Vector3(0f, 1.57f, 0f), new Vector3(0.25f, 0.28f, 0.25f), _skin);
        Part(t, PrimitiveType.Cube, "Hair", new Vector3(0f, 1.70f, -0.005f), new Vector3(0.255f, 0.09f, 0.255f), _hair);
        Part(t, PrimitiveType.Cube, "HairBack", new Vector3(0f, 1.61f, -0.115f), new Vector3(0.24f, 0.19f, 0.07f), _hair);
        Part(t, PrimitiveType.Cube, "EyeL", new Vector3(-0.055f, 1.59f, 0.118f), new Vector3(0.035f, 0.025f, 0.012f), _black);
        Part(t, PrimitiveType.Cube, "EyeR", new Vector3(0.055f, 1.59f, 0.118f), new Vector3(0.035f, 0.025f, 0.012f), _black);
        Part(t, PrimitiveType.Cube, "BrowL", new Vector3(-0.055f, 1.635f, 0.12f), new Vector3(0.07f, 0.014f, 0.012f), _hair);
        Part(t, PrimitiveType.Cube, "BrowR", new Vector3(0.055f, 1.635f, 0.12f), new Vector3(0.07f, 0.014f, 0.012f), _hair);
        Part(t, PrimitiveType.Cube, "Nose", new Vector3(0f, 1.56f, 0.135f), new Vector3(0.045f, 0.07f, 0.05f), _skin);
        Part(t, PrimitiveType.Cube, "Mouth", new Vector3(0f, 1.495f, 0.13f), new Vector3(0.09f, 0.014f, 0.012f), _black);

        Part(t, PrimitiveType.Cube, "ArmL", new Vector3(-0.30f, 1.20f, 0f), new Vector3(0.13f, 0.38f, 0.15f), _orange);
        Part(t, PrimitiveType.Cube, "ArmR", new Vector3(0.30f, 1.20f, 0f), new Vector3(0.13f, 0.38f, 0.15f), _orange);
        Part(t, PrimitiveType.Cube, "ForearmL", new Vector3(-0.21f, 1.00f, 0.20f), new Vector3(0.10f, 0.10f, 0.35f), _orange);
        Part(t, PrimitiveType.Cube, "ForearmR", new Vector3(0.21f, 1.00f, 0.20f), new Vector3(0.10f, 0.10f, 0.35f), _orange);
        Part(t, PrimitiveType.Sphere, "HandL", new Vector3(-0.18f, 1.00f, 0.38f), new Vector3(0.11f, 0.11f, 0.12f), _skin);
        Part(t, PrimitiveType.Sphere, "HandR", new Vector3(0.18f, 1.00f, 0.38f), new Vector3(0.11f, 0.11f, 0.12f), _skin);
        Part(t, PrimitiveType.Cube, "Cuffs", new Vector3(0f, 1.005f, 0.36f), new Vector3(0.30f, 0.035f, 0.035f), _metal);
        Part(t, PrimitiveType.Cylinder, "CuffL", new Vector3(-0.18f, 1.005f, 0.36f), new Vector3(0.08f, 0.014f, 0.08f), _metal, new Vector3(90f, 0f, 0f));
        Part(t, PrimitiveType.Cylinder, "CuffR", new Vector3(0.18f, 1.005f, 0.36f), new Vector3(0.08f, 0.014f, 0.08f), _metal, new Vector3(90f, 0f, 0f));

        return go;
    }

    void BuildSeatedHumanoid(Transform parent, string name, Vector3 position, float yaw,
        bool judge, Material suit, Material skin, Material hair, int variant)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));

        var t = go.transform;
        float torsoWidth = judge ? 0.52f : 0.44f;
        float torsoHeight = judge ? 0.56f : 0.52f;

        Part(t, PrimitiveType.Cube, "Torso", new Vector3(0f, 0.32f, 0f),
            new Vector3(torsoWidth, torsoHeight, 0.29f), suit);
        Part(t, PrimitiveType.Cube, "Shirt", new Vector3(0f, 0.42f, 0.152f),
            new Vector3(judge ? 0.14f : 0.12f, judge ? 0.20f : 0.22f, 0.02f), _shirt);
        if (judge)
        {
            Part(t, PrimitiveType.Cube, "Collar", new Vector3(0f, 0.61f, 0.15f),
                new Vector3(0.30f, 0.08f, 0.03f), _shirt);
            Part(t, PrimitiveType.Cube, "RobeLine", new Vector3(0f, 0.28f, 0.155f),
                new Vector3(0.025f, 0.44f, 0.02f), _black);
        }

        Part(t, PrimitiveType.Cylinder, "Neck", new Vector3(0f, 0.62f, 0f),
            new Vector3(0.10f, 0.05f, 0.10f), skin);
        Part(t, PrimitiveType.Sphere, "Head", new Vector3(0f, 0.73f, 0.01f),
            new Vector3(0.24f, 0.27f, 0.24f), skin);
        Part(t, PrimitiveType.Cube, "Hair", new Vector3(0f, 0.845f, 0f),
            new Vector3(0.25f, 0.04f, 0.25f), hair);
        Part(t, PrimitiveType.Cube, "HairBack", new Vector3(0f, 0.77f, -0.11f),
            new Vector3(0.235f, 0.17f, 0.06f), hair);
        Part(t, PrimitiveType.Cube, "EyeL", new Vector3(-0.055f, 0.745f, 0.122f),
            new Vector3(0.032f, 0.022f, 0.012f), _black);
        Part(t, PrimitiveType.Cube, "EyeR", new Vector3(0.055f, 0.745f, 0.122f),
            new Vector3(0.032f, 0.022f, 0.012f), _black);
        Part(t, PrimitiveType.Cube, "Mouth", new Vector3(0f, 0.675f, 0.124f),
            new Vector3(0.085f, 0.012f, 0.012f), _black);

        if (judge)
        {
            Part(t, PrimitiveType.Cube, "GlassesBar", new Vector3(0f, 0.765f, 0.135f),
                new Vector3(0.17f, 0.012f, 0.01f), _black);
            Part(t, PrimitiveType.Cube, "GlassesL", new Vector3(-0.06f, 0.755f, 0.13f),
                new Vector3(0.065f, 0.004f, 0.02f), _metal);
            Part(t, PrimitiveType.Cube, "GlassesR", new Vector3(0.06f, 0.755f, 0.13f),
                new Vector3(0.065f, 0.004f, 0.02f), _metal);
        }

        Part(t, PrimitiveType.Cube, "ArmL", new Vector3(-0.30f, 0.37f, 0.01f),
            new Vector3(0.12f, 0.34f, 0.14f), suit);
        Part(t, PrimitiveType.Cube, "ArmR", new Vector3(0.30f, 0.37f, 0.01f),
            new Vector3(0.12f, 0.34f, 0.14f), suit);
        Part(t, PrimitiveType.Cube, "ForearmL", new Vector3(-0.28f, 0.18f, 0.17f),
            new Vector3(0.10f, 0.10f, 0.33f), suit);
        Part(t, PrimitiveType.Cube, "ForearmR", new Vector3(0.28f, 0.18f, 0.17f),
            new Vector3(0.10f, 0.10f, 0.33f), suit);
        Part(t, PrimitiveType.Sphere, "HandL", new Vector3(-0.27f, 0.17f, 0.34f),
            new Vector3(0.11f, 0.10f, 0.11f), skin);
        Part(t, PrimitiveType.Sphere, "HandR", new Vector3(0.27f, 0.17f, 0.34f),
            new Vector3(0.11f, 0.10f, 0.11f), skin);

        Part(t, PrimitiveType.Cube, "ThighL", new Vector3(-0.12f, 0.10f, 0.24f),
            new Vector3(0.16f, 0.15f, 0.44f), suit);
        Part(t, PrimitiveType.Cube, "ThighR", new Vector3(0.12f, 0.10f, 0.24f),
            new Vector3(0.16f, 0.15f, 0.44f), suit);
        Part(t, PrimitiveType.Cube, "ShinL", new Vector3(-0.12f, -0.16f, 0.45f),
            new Vector3(0.14f, 0.42f, 0.14f), suit);
        Part(t, PrimitiveType.Cube, "ShinR", new Vector3(0.12f, -0.16f, 0.45f),
            new Vector3(0.14f, 0.42f, 0.14f), suit);
        Part(t, PrimitiveType.Cube, "ShoeL", new Vector3(-0.12f, -0.37f, 0.54f),
            new Vector3(0.16f, 0.09f, 0.28f), _black);
        Part(t, PrimitiveType.Cube, "ShoeR", new Vector3(0.12f, -0.37f, 0.54f),
            new Vector3(0.16f, 0.09f, 0.28f), _black);
    }

    void BuildGavel(Transform parent, float floorY)
    {
        var root = new GameObject("CIN_Gavel").transform;
        root.SetParent(parent, false);

        // Трибуна судьи находится примерно на высоте 337.4.
        Part(root, PrimitiveType.Cube, "Block", new Vector3(627.75f, 337.42f, -91.72f),
            new Vector3(0.36f, 0.07f, 0.30f), _wood);
        Part(root, PrimitiveType.Cube, "GavelBase", new Vector3(627.58f, 337.49f, -91.60f),
            new Vector3(0.50f, 0.035f, 0.035f), _wood, new Vector3(0f, 22f, 0f));
        Part(root, PrimitiveType.Cylinder, "GavelHead", new Vector3(627.24f, 337.53f, -91.53f),
            new Vector3(0.13f, 0.09f, 0.13f), _wood, new Vector3(90f, 22f, 0f));
    }

    // ------------------------------------------------------------------ свет

    void BuildLights()
    {
        AddSpot("CIN_SpotJudge", new Vector3(626.9f, 340.6f, -90.0f),
            new Vector3(626.07f, 337.8f, -92.55f), 4.2f, 52f);
        AddSpot("CIN_SpotJury", new Vector3(626.3f, 340.6f, -84.8f),
            new Vector3(626.2f, 336.2f, -84.8f), 3.6f, 68f);
        AddSpot("CIN_SpotDefendant", new Vector3(629.2f, 340.6f, -87.6f),
            new Vector3(629.5f, 336.3f, -88.4f), 3.2f, 46f);

        var warm = new GameObject("CIN_JudgeFill");
        warm.transform.position = new Vector3(626.7f, 338.1f, -91.4f);
        var light = warm.AddComponent<Light>();
        light.type = LightType.Point;
        light.range = 7f;
        light.intensity = 1.4f;
        light.color = new Color(1f, 0.82f, 0.60f);
    }

    void AddSpot(string name, Vector3 position, Vector3 target, float intensity, float angle)
    {
        var go = new GameObject(name);
        go.transform.position = position;
        go.transform.LookAt(target);

        var light = go.AddComponent<Light>();
        light.type = LightType.Spot;
        light.range = 16f;
        light.spotAngle = angle;
        light.intensity = intensity;
        light.color = new Color(1f, 0.93f, 0.82f);
        light.shadows = LightShadows.Soft;
    }

    // ------------------------------------------------------------------ табличка и флаги

    void BuildPlaqueAndFlags()
    {
        var root = new GameObject("CIN_Plaque").transform;

        var canvasGo = new GameObject("PlaqueCanvas", typeof(RectTransform), typeof(Canvas));
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.sortingOrder = 5;
        var rt = canvasGo.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(900f, 200f);
        canvasGo.transform.SetParent(root, false);
        canvasGo.transform.position = new Vector3(626.9f, 339.25f, -93.0f);
        // Плашка висит на стене за судьёй и должна читаться из зала (+z).
        canvasGo.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
        canvasGo.transform.localScale = Vector3.one * 0.0045f;

        var title = UiFactory.Label(canvasGo.transform, "PlaqueTitle", "SUPERIOR COURT OF ALASKA", 64f,
            new Color(0.86f, 0.74f, 0.42f, 1f), TextAlignmentOptions.Center, true, 6f);
        title.rectTransform.anchorMin = new Vector2(0f, 0.45f);
        title.rectTransform.anchorMax = new Vector2(1f, 1f);
        title.rectTransform.offsetMin = Vector2.zero;
        title.rectTransform.offsetMax = Vector2.zero;

        var sub = UiFactory.Label(canvasGo.transform, "PlaqueSub", "ANCHORAGE  ·  ALASKA", 34f,
            new Color(0.58f, 0.58f, 0.60f, 1f), TextAlignmentOptions.Center, false, 5f);
        sub.rectTransform.anchorMin = new Vector2(0f, 0f);
        sub.rectTransform.anchorMax = new Vector2(1f, 0.5f);
        sub.rectTransform.offsetMin = Vector2.zero;
        sub.rectTransform.offsetMax = Vector2.zero;

        BuildUsFlag(root, new Vector3(620.55f, 335.2f, -93.0f));
        BuildAlaskaFlag(root, new Vector3(633.25f, 335.2f, -93.0f));
    }

    void BuildUsFlag(Transform parent, Vector3 basePosition)
    {
        var root = new GameObject("CIN_UsFlag").transform;
        root.SetParent(parent, false);

        Part(root, PrimitiveType.Cylinder, "Pole", basePosition + new Vector3(0f, 2.0f, 0f),
            new Vector3(0.055f, 2.0f, 0.055f), _metal);
        Part(root, PrimitiveType.Sphere, "Finial", basePosition + new Vector3(0f, 4.02f, 0f),
            new Vector3(0.12f, 0.12f, 0.12f), _gold);

        float left = basePosition.x - 0.2f;
        float top = basePosition.y + 3.95f;
        float width = 1.55f;
        float height = 1.0f;
        float stripe = height / 13f;

        for (int i = 0; i < 13; i++)
        {
            var mat = (i % 2 == 0) ? _flagRed : _flagWhite;
            Part(root, PrimitiveType.Cube, "Stripe" + i,
                new Vector3(left + width * 0.5f, top - stripe * (i + 0.5f), basePosition.z),
                new Vector3(width, stripe, 0.02f), mat);
        }

        // Кантон флага.
        Part(root, PrimitiveType.Cube, "Canton",
            new Vector3(left + width * 0.22f, top - height * 0.20f, basePosition.z - 0.015f),
            new Vector3(width * 0.44f, height * 0.5f, 0.025f), _flagBlue);

        for (int i = 0; i < 6; i++)
        {
            float sx = left + width * 0.08f + (i % 3) * width * 0.13f;
            float sy = top - height * 0.12f - (i / 3) * height * 0.16f;
            Part(root, PrimitiveType.Cube, "Star" + i,
                new Vector3(sx, sy, basePosition.z - 0.03f),
                new Vector3(0.045f, 0.045f, 0.012f), _flagWhite);
        }
    }

    void BuildAlaskaFlag(Transform parent, Vector3 basePosition)
    {
        var root = new GameObject("CIN_AlaskaFlag").transform;
        root.SetParent(parent, false);

        Part(root, PrimitiveType.Cylinder, "Pole", basePosition + new Vector3(0f, 2.0f, 0f),
            new Vector3(0.055f, 2.0f, 0.055f), _metal);
        Part(root, PrimitiveType.Sphere, "Finial", basePosition + new Vector3(0f, 4.02f, 0f),
            new Vector3(0.12f, 0.12f, 0.12f), _gold);

        Part(root, PrimitiveType.Cube, "Cloth",
            basePosition + new Vector3(0f, 3.45f, 0f),
            new Vector3(1.45f, 0.95f, 0.02f), _flagBlue);

        // Большая Медведица и Полярная звезда (условно).
        Vector3[] stars =
        {
            new Vector3(-0.30f, 0.62f, 0f), new Vector3(-0.10f, 0.50f, 0f),
            new Vector3(0.10f, 0.58f, 0f), new Vector3(0.30f, 0.44f, 0f),
            new Vector3(-0.20f, 0.30f, 0f), new Vector3(0.02f, 0.18f, 0f),
            new Vector3(0.34f, 0.12f, 0f)
        };
        for (int i = 0; i < stars.Length; i++)
        {
            Part(root, PrimitiveType.Sphere, "Star" + i,
                basePosition + new Vector3(0f, 3.45f, 0f) + stars[i],
                new Vector3(0.075f, 0.075f, 0.02f), _flagYellow);
        }
    }

    // ------------------------------------------------------------------ кино-UI

    void BuildCinemaUI()
    {
        var canvas = UiFactory.CreateCanvas("CIN_UI", 100, false);

        var bars = UiFactory.Rect(canvas.transform, "Bars", Vector2.zero, Vector2.one,
            new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        bars.offsetMin = Vector2.zero;
        bars.offsetMax = Vector2.zero;
        _barsGroup = bars.gameObject.AddComponent<CanvasGroup>();
        _barsGroup.alpha = 0f;
        _barsGroup.blocksRaycasts = false;
        _barsGroup.interactable = false;

        var top = UiFactory.Panel(bars, "TopBar", new Color(0f, 0f, 0f, 0.94f),
            new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
            Vector2.zero, new Vector2(0f, 112f));
        top.rectTransform.offsetMin = new Vector2(0f, -112f);
        top.rectTransform.offsetMax = Vector2.zero;

        var bottom = UiFactory.Panel(bars, "BottomBar", new Color(0f, 0f, 0f, 0.94f),
            new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f),
            Vector2.zero, new Vector2(0f, 112f));
        bottom.rectTransform.offsetMin = Vector2.zero;
        bottom.rectTransform.offsetMax = new Vector2(0f, 112f);

        var topLine = UiFactory.Panel(bars, "TopGoldLine", new Color(0.62f, 0.50f, 0.24f, 0.8f),
            new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, -112f), new Vector2(0f, 1f));
        topLine.rectTransform.offsetMin = new Vector2(0f, -113f);
        topLine.rectTransform.offsetMax = new Vector2(0f, -112f);

        var topLeft = UiFactory.Label(bars, "CourtName", "SUPERIOR COURT OF ALASKA", 20f,
            new Color(0.72f, 0.62f, 0.38f, 1f), TextAlignmentOptions.Left, false, 6f);
        topLeft.rectTransform.anchorMin = new Vector2(0f, 1f);
        topLeft.rectTransform.anchorMax = new Vector2(0f, 1f);
        topLeft.rectTransform.pivot = new Vector2(0f, 1f);
        topLeft.rectTransform.anchoredPosition = new Vector2(52f, -34f);
        topLeft.rectTransform.sizeDelta = new Vector2(900f, 40f);

        var topRight = UiFactory.Label(bars, "CourtPlace", "ANCHORAGE · 2026", 20f,
            new Color(0.45f, 0.46f, 0.49f, 1f), TextAlignmentOptions.Right, false, 6f);
        topRight.rectTransform.anchorMin = new Vector2(1f, 1f);
        topRight.rectTransform.anchorMax = new Vector2(1f, 1f);
        topRight.rectTransform.pivot = new Vector2(1f, 1f);
        topRight.rectTransform.anchoredPosition = new Vector2(-52f, -34f);
        topRight.rectTransform.sizeDelta = new Vector2(900f, 40f);

        var skipHint = UiFactory.Label(bars, "SkipHint", "ПРОБЕЛ — ПРОПУСТИТЬ", 16f,
            new Color(0.34f, 0.35f, 0.38f, 1f), TextAlignmentOptions.Right, false, 4f);
        skipHint.rectTransform.anchorMin = new Vector2(1f, 0f);
        skipHint.rectTransform.anchorMax = new Vector2(1f, 0f);
        skipHint.rectTransform.pivot = new Vector2(1f, 0f);
        skipHint.rectTransform.anchoredPosition = new Vector2(-52f, 34f);
        skipHint.rectTransform.sizeDelta = new Vector2(500f, 32f);

        _caption = UiFactory.Label(canvas.transform, "Caption", "",
            34f, _ink, TextAlignmentOptions.Center);
        _caption.rectTransform.anchorMin = new Vector2(0.5f, 0f);
        _caption.rectTransform.anchorMax = new Vector2(0.5f, 0f);
        _caption.rectTransform.pivot = new Vector2(0.5f, 0f);
        _caption.rectTransform.anchoredPosition = new Vector2(0f, 10f);
        _caption.rectTransform.sizeDelta = new Vector2(1500f, 96f);
        UiFactory.AddOutline(_caption, new Color(0f, 0f, 0f, 0.9f), new Vector2(2f, -2f));

        _captionGroup = _caption.gameObject.AddComponent<CanvasGroup>();
        _captionGroup.alpha = 0f;
        _captionGroup.blocksRaycasts = false;
        _captionGroup.interactable = false;
    }

    // ------------------------------------------------------------------ вердикт

    void BuildVerdict()
    {
        var go = new GameObject("CIN_Verdict");
        _verdict = go.AddComponent<CourtVerdict>();
        _verdict.prisonScene = prisonScene;
    }

    // ------------------------------------------------------------------ UI вопросов

    void PrepareQuestionUI()
    {
        var canvas = _manager.GetComponentInParent<Canvas>();
        if (canvas != null)
        {
            var scaler = canvas.GetComponent<CanvasScaler>();
            if (scaler != null)
            {
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920f, 1080f);
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
                scaler.matchWidthOrHeight = 0.5f;
            }
        }

        var managerRect = _manager.GetComponent<RectTransform>();
        if (managerRect != null)
        {
            managerRect.anchorMin = Vector2.zero;
            managerRect.anchorMax = Vector2.one;
            managerRect.pivot = new Vector2(0.5f, 0.5f);
            managerRect.offsetMin = Vector2.zero;
            managerRect.offsetMax = Vector2.zero;
        }

        _manager.uiGroup = _manager.GetComponent<CanvasGroup>();
        if (_manager.uiGroup == null) _manager.uiGroup = _manager.gameObject.AddComponent<CanvasGroup>();

        var question = _manager.questionText as TextMeshProUGUI;
        var answerRoot = _manager.transform.Find("Answer") as RectTransform;

        if (question != null)
        {
            var qrt = question.rectTransform;
            qrt.anchorMin = new Vector2(0.5f, 1f);
            qrt.anchorMax = new Vector2(0.5f, 1f);
            qrt.pivot = new Vector2(0.5f, 1f);
            qrt.anchoredPosition = new Vector2(0f, -108f);
            qrt.sizeDelta = new Vector2(1500f, 210f);
            question.fontSize = 34f;
            question.alignment = TextAlignmentOptions.TopLeft;
            question.color = _ink;
            question.lineSpacing = 6f;
            question.margin = new Vector4(24f, 18f, 24f, 18f);
        }

        // Фон панели вопроса.
        var backdrop = UiFactory.Panel(_manager.transform, "QuestionBackdrop",
            new Color(0.015f, 0.018f, 0.024f, 0.90f),
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, -56f), new Vector2(1580f, 316f));
        backdrop.transform.SetSiblingIndex(0);

        var accent = UiFactory.Panel(backdrop.transform, "Accent", _goldColor,
            new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f),
            Vector2.zero, new Vector2(5f, 0f));
        accent.rectTransform.offsetMin = Vector2.zero;
        accent.rectTransform.offsetMax = new Vector2(5f, 0f);

        _manager.progressText = UiFactory.Label(_manager.transform, "Progress",
            "ВОПРОС 1 ИЗ 5", 22f, _goldColor, TextAlignmentOptions.Left, false, 4f);
        var prt = _manager.progressText.rectTransform;
        prt.anchorMin = new Vector2(0.5f, 1f);
        prt.anchorMax = new Vector2(0.5f, 1f);
        prt.pivot = new Vector2(0.5f, 1f);
        prt.anchoredPosition = new Vector2(0f, -62f);
        prt.sizeDelta = new Vector2(1500f, 34f);

        var caseLabel = UiFactory.Label(_manager.transform, "CaseLabel", "ДЕЛО № 2026-AL-0417",
            20f, new Color(0.45f, 0.46f, 0.49f, 1f), TextAlignmentOptions.Left, false, 3f);
        var clrt = caseLabel.rectTransform;
        clrt.anchorMin = new Vector2(0f, 1f);
        clrt.anchorMax = new Vector2(0f, 1f);
        clrt.pivot = new Vector2(0f, 1f);
        clrt.anchoredPosition = new Vector2(36f, -24f);
        clrt.sizeDelta = new Vector2(600f, 32f);

        var courtLabel = UiFactory.Label(_manager.transform, "CourtLabel", "СУД ШТАТА АЛЯСКА",
            20f, new Color(0.45f, 0.46f, 0.49f, 1f), TextAlignmentOptions.Right, false, 3f);
        var csrt = courtLabel.rectTransform;
        csrt.anchorMin = new Vector2(1f, 1f);
        csrt.anchorMax = new Vector2(1f, 1f);
        csrt.pivot = new Vector2(1f, 1f);
        csrt.anchoredPosition = new Vector2(-36f, -24f);
        csrt.sizeDelta = new Vector2(600f, 32f);

        if (answerRoot != null)
        {
            answerRoot.anchorMin = new Vector2(0.5f, 0f);
            answerRoot.anchorMax = new Vector2(0.5f, 0f);
            answerRoot.pivot = new Vector2(0.5f, 0f);
            answerRoot.anchoredPosition = new Vector2(0f, 54f);
            answerRoot.sizeDelta = new Vector2(1580f, 430f);
        }

        StyleAnswerButton(_manager.answerAText, answerRoot, 0f);
        StyleAnswerButton(_manager.answerBText, answerRoot, -132f);
        StyleAnswerButton(_manager.answerCText, answerRoot, -264f);

        var keys = UiFactory.Label(_manager.transform, "KeysHint",
            "1 / 2 / 3 — ответить   ·   мышь — выбрать", 18f,
            new Color(0.70f, 0.71f, 0.74f, 1f), TextAlignmentOptions.Center, false, 2f);
        UiFactory.AddOutline(keys, new Color(0f, 0f, 0f, 0.9f), new Vector2(1.5f, -1.5f));
        var krt = keys.rectTransform;
        krt.anchorMin = new Vector2(0.5f, 0f);
        krt.anchorMax = new Vector2(0.5f, 0f);
        krt.pivot = new Vector2(0.5f, 0f);
        krt.anchoredPosition = new Vector2(0f, 16f);
        krt.sizeDelta = new Vector2(1200f, 30f);

        TmpFontFix.ApplyAll();
    }

    void StyleAnswerButton(TMP_Text text, RectTransform answerRoot, float y)
    {
        if (text == null || answerRoot == null) return;

        var button = text.GetComponentInParent<Button>();
        if (button == null) return;

        var rt = button.GetComponent<RectTransform>();
        rt.SetParent(answerRoot, false);
        rt.anchorMin = new Vector2(0.5f, 1f);
        rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(0f, y);
        rt.sizeDelta = new Vector2(1560f, 118f);

        var image = button.GetComponent<Image>();
        if (image != null)
        {
            // Спрайт по умолчанию в этой сцене не отрисовывается в билде —
            // используем простой прямоугольник.
            image.sprite = null;
            image.type = Image.Type.Simple;
            image.color = new Color(0.035f, 0.040f, 0.052f, 0.94f);
            image.raycastTarget = true;
            image.canvasRenderer.SetAlpha(1f);
        }

        var colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1.35f, 1.16f, 0.72f, 1f);
        colors.pressedColor = new Color(0.72f, 0.70f, 0.64f, 1f);
        colors.selectedColor = Color.white;
        colors.fadeDuration = 0.10f;
        button.colors = colors;

        var trt = text.rectTransform;
        trt.anchorMin = Vector2.zero;
        trt.anchorMax = Vector2.one;
        trt.pivot = new Vector2(0.5f, 0.5f);
        trt.offsetMin = new Vector2(30f, 10f);
        trt.offsetMax = new Vector2(-30f, -10f);

        text.fontSize = 28f;
        text.alignment = TextAlignmentOptions.MidlineLeft;
        text.color = new Color(0.88f, 0.87f, 0.84f, 1f);
        text.lineSpacing = 2f;
        TmpFontFix.ApplyTo(text);

        // Золотая полоска слева внутри кнопки.
        var existing = button.transform.Find("CIN_Accent");
        if (existing == null)
        {
            var accent = UiFactory.Panel(button.transform, "CIN_Accent", _goldColor,
                new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f),
                Vector2.zero, new Vector2(5f, 0f));
            accent.rectTransform.offsetMin = Vector2.zero;
            accent.rectTransform.offsetMax = new Vector2(5f, 0f);
        }
    }

    // ------------------------------------------------------------------ интро

    IEnumerator RunIntro()
    {
        if (_look != null) _look.enabled = false;
        if (_defendant != null) _defendant.SetActive(true);

        _introRunning = true;
        _skipIntro = false;
        _introTime = 0f;

        yield return null;

        Vector3 fpPos = _cam.transform.position;
        Quaternion fpRot = _cam.transform.rotation;
        float fpFov = _cam.fieldOfView;

        float floorY = fpPos.y - 1.48f;
        Vector3 defendantHead = new Vector3(fpPos.x, floorY + 1.57f, fpPos.z);
        Quaternion bodyRot = Quaternion.Euler(0f, _cam.transform.eulerAngles.y, 0f);
        Vector3 facing = bodyRot * Vector3.forward;
        Vector3 right = bodyRot * Vector3.right;

        Vector3 judgeHead = new Vector3(626.07f, floorY + 2.55f, -92.55f);
        Vector3 juryHead = new Vector3(626.30f, floorY + 1.22f, -85.55f);

        // Начинаем с мягкого появления полос.
        float t = 0f;
        while (t < 0.45f)
        {
            if (_skipIntro) break;
            t += Time.deltaTime;
            _barsGroup.alpha = Mathf.Clamp01(t / 0.45f);
            yield return null;
        }
        _barsGroup.alpha = 1f;

        if (!_skipIntro)
        {
            // 1. Мы — подсудимый.
            yield return Shot(
                defendantHead + facing * 3.0f + right * 0.55f + Vector3.up * 0.30f,
                defendantHead + facing * 2.45f + right * 0.28f + Vector3.up * 0.10f,
                defendantHead + Vector3.up * 0.02f, 44f,
                "ПОДСУДИМЫЙ", "Вы");
        }

        if (!_skipIntro)
        {
            // 2. Судья.
            yield return Shot(
                new Vector3(627.95f, floorY + 3.00f, -89.55f),
                new Vector3(627.40f, floorY + 2.86f, -90.15f),
                judgeHead, 40f,
                "СУДЬЯ", "Достопочтенный Р. Харрингтон");
        }

        if (!_skipIntro)
        {
            // 3. Присяжные.
            yield return Shot(
                new Vector3(626.95f, floorY + 2.38f, -89.70f),
                new Vector3(626.45f, floorY + 2.15f, -89.05f),
                juryHead, 56f,
                "ПРИСЯЖНЫЕ", "Двенадцать граждан Аляски");
        }

        // Возвращаемся в первое лицо.
        _captionGroup.alpha = 0f;
        _barsGroup.alpha = 0f;
        _cam.transform.SetPositionAndRotation(fpPos, fpRot);
        _cam.fieldOfView = fpFov;
        if (_defendant != null) _defendant.SetActive(false);
        if (_look != null) _look.enabled = true;

        _introRunning = false;
        _manager.BeginQuestions();
    }

    IEnumerator Shot(Vector3 start, Vector3 end, Vector3 target, float fov,
        string title, string subtitle)
    {
        _cam.fieldOfView = fov;
        _caption.text =
            "<size=34><b>" + title + "</b></size>\n" +
            "<size=20><color=#BDB9AE>" + subtitle + "</color></size>";

        float elapsed = 0f;
        while (elapsed < shotDuration)
        {
            if (_skipIntro) yield break;

            elapsed += Time.deltaTime;
            float k = Mathf.Clamp01(elapsed / shotDuration);
            float eased = Mathf.SmoothStep(0f, 1f, k);

            _cam.transform.position = Vector3.Lerp(start, end, eased);
            _cam.transform.rotation = Quaternion.LookRotation(target - _cam.transform.position);

            float fadeIn = Mathf.Clamp01(elapsed / captionFade);
            float fadeOut = Mathf.Clamp01((shotDuration - elapsed) / captionFade);
            _captionGroup.alpha = Mathf.Min(fadeIn, fadeOut);

            yield return null;
        }

        _captionGroup.alpha = 0f;
    }

    void Update()
    {
        if (!_introRunning) return;

        _introTime += Time.deltaTime;
        if (_introTime > 0.6f &&
            (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) ||
             Input.GetMouseButtonDown(0)))
        {
            _skipIntro = true;
        }
    }

    /// <summary>Пропустить интро (используется в тестах/отладке).</summary>
    public void SkipIntro()
    {
        if (_introRunning) _skipIntro = true;
    }

    // ------------------------------------------------------------------ приговор

    public void ShowVerdict(int points)
    {
        if (_look != null) _look.enabled = false;
        _captionGroup.alpha = 0f;
        _barsGroup.alpha = 0f;

        string heading;
        string body;

        if (points == 15)
        {
            heading = "ВЕРДИКТ";
            body = BuildAcquittalVerdict();
        }
        else if (points <= 7)
        {
            heading = "ПРИГОВОР";
            body = BuildGuiltyVerdict(15, "строгий режим",
                "Суд не нашёл в поведении подсудимого ни одного смягчающего обстоятельства.");
        }
        else
        {
            heading = "ПРИГОВОР";
            body = BuildGuiltyVerdict(3, "общий режим",
                "Суд учёл признание вины и готовность возместить ущерб.");
        }

        if (_verdict != null)
            _verdict.Play(heading, body, prisonScene);
    }

    string BuildGuiltyVerdict(int years, string regime, string note)
    {
        return
            "<size=28><color=#8C8C8C>ВЕРХОВНЫЙ СУД ШТАТА АЛЯСКА</color></size>\n" +
            "<size=24><color=#6F6F72>ДЕЛО № 2026-AL-0417</color></size>\n\n\n" +
            "Подсудимый\n\n" +
            "<size=38><b>гражданин Российской Федерации</b></size>\n\n" +
            "признан виновным по всем пунктам обвинения.\n\n\n" +
            "<color=#8C8C8C>18 U.S.C. § 1546</color>\nподделка иммиграционных документов\n\n" +
            "<color=#8C8C8C>Alaska Stat. § 11.46.130</color>\nкража второй степени\n\n" +
            "<color=#8C8C8C>8 U.S.C. § 1325</color>\nнезаконное пересечение границы\n\n\n" +
            "<size=30><color=#C9A227><b>НАЗНАЧЕНО НАКАЗАНИЕ</b></color></size>\n\n" +
            "<size=80><b>" + years + " ЛЕТ</b></size>\n\n" +
            "лишения свободы\n\n" +
            "<size=26><color=#8C8C8C>Анкориджский исправительный комплекс</color></size>\n" +
            "<size=26><color=#8C8C8C>" + regime + "</color></size>\n\n\n" +
            "<size=24><color=#8C8C8C>" + note + "</color></size>\n\n\n" +
            "<color=#6F6F72>СУДЬЯ</color>\n<size=30>Достопочтенный Р. Харрингтон</size>\n\n" +
            "<color=#6F6F72>ПРИСЯЖНЫЕ</color>\n<size=30>единогласно: виновен</size>\n\n" +
            "<color=#6F6F72>СЕКРЕТАРЬ СУДА</color>\n<size=30>М. Колфилд</size>\n\n\n" +
            "<size=26><color=#8C8C8C>«Аляска не прощает ошибок.»</color></size>\n\n\n" +
            "<size=24><color=#C9A227>ДАЛЬШЕ — ТЮРЬМА</color></size>";
    }

    string BuildAcquittalVerdict()
    {
        return
            "<size=28><color=#8C8C8C>ВЕРХОВНЫЙ СУД ШТАТА АЛЯСКА</color></size>\n" +
            "<size=24><color=#6F6F72>ДЕЛО № 2026-AL-0417</color></size>\n\n\n" +
            "Присяжные заседатели\n\n" +
            "единогласно признали подсудимого\n\n" +
            "<size=52><b>НЕВИНОВНЫМ</b></size>\n\n" +
            "по всем пунктам обвинения.\n\n\n" +
            "<size=26><color=#8C8C8C>Однако иммиграционная служба США\n" +
            "не признаёт вердикт достаточным\n" +
            "для освобождения.</color></size>\n\n" +
            "Вам предписано оставаться под стражей\n" +
            "до завершения процедуры депортации.\n\n\n" +
            "<color=#6F6F72>МЕСТО СОДЕРЖАНИЯ</color>\n" +
            "<size=32>Анкориджский исправительный комплекс</size>\n\n\n" +
            "<color=#6F6F72>СУДЬЯ</color>\n<size=30>Достопочтенный Р. Харрингтон</size>\n\n" +
            "<color=#6F6F72>ПРИСЯЖНЫЕ</color>\n<size=30>единогласно: невиновен</size>\n\n\n" +
            "<size=26><color=#8C8C8C>«Иногда закон — это просто бумага.\n" +
            "Иногда — это стены.»</color></size>\n\n\n" +
            "<size=24><color=#C9A227>ДАЛЬШЕ — ТЮРЬМА</color></size>";
    }

    // ------------------------------------------------------------------ примитивы

    GameObject Part(Transform parent, PrimitiveType type, string name, Vector3 position,
        Vector3 scale, Material material, Vector3 euler = default(Vector3))
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = position;
        go.transform.localRotation = Quaternion.Euler(euler);
        go.transform.localScale = scale;

        var collider = go.GetComponent<Collider>();
        if (collider != null) Destroy(collider);

        var renderer = go.GetComponent<Renderer>();
        if (renderer != null)
        {
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            renderer.receiveShadows = true;
        }
        return go;
    }
}
