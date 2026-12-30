using System;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Camera))]
public sealed class SolarSystemOrbits : MonoBehaviour
{
    [SerializeField] private Font koreanFont = null;

    private const double BaseDaysPerSecond = 12;
    private const double SecondsPerDay = 86400;
    private const double MercuryPeriod = 87.97;
    private const double VenusPeriod = 224.70;
    private const double EarthPeriod = 365.26;
    private const double MoonPeriod = 27.32;
    private const float MercuryOrbit = 1.70f;
    private const float VenusOrbit = 3.0f;
    private const float EarthOrbit = 4.5f;
    private const float MoonOrbit = 0.65f;
    private const float RingRadius = 0.970f;
    private static readonly Color Ink = new Color32(224, 236, 250, 255);
    private static readonly Color Muted = new Color32(152, 174, 200, 255);
    private static readonly Color SunColor = new Color32(255, 169, 59, 255);
    private static readonly Color MercuryColor = new Color32(185, 164, 151, 255);
    private static readonly Color VenusColor = new Color32(255, 210, 145, 255);
    private static readonly Color EarthColor = new Color32(81, 176, 255, 255);
    private static readonly Color MoonColor = new Color32(204, 220, 235, 255);
    private static readonly int[] Speeds = { 1, 2, 5, 10 };

    private readonly List<UnityEngine.Object> generatedAssets = new();
    private Camera orbitCamera;
    private Transform visuals;
    private Transform starfield;
    private Transform mercury;
    private Transform venus;
    private Transform earth;
    private Transform moon;
    private double elapsedDays;
    private int speedIndex;
    private bool paused;
    private GUIStyle heading;
    private GUIStyle caption;
    private GUIStyle detail;
    private GUIStyle button;

    private bool IsRealTime => speedIndex == Speeds.Length;
    private double CurrentDaysPerSecond => IsRealTime ? 1 / SecondsPerDay : BaseDaysPerSecond * Speeds[speedIndex];

    private void Awake()
    {
        orbitCamera = GetComponent<Camera>();
        orbitCamera.backgroundColor = new Color32(6, 12, 26, 255);
        orbitCamera.clearFlags = CameraClearFlags.SolidColor;
        orbitCamera.orthographic = true;

        visuals = new GameObject("태양계").transform;
        starfield = AddSprite("별 배경", CreateStarfield(), 1, -20, Color.white);
        Sprite ring = CreateRing(1024, 0.005f);
        AddOrbit("수성 궤도", MercuryOrbit, ring, new Color32(135, 150, 178, 150));
        AddOrbit("금성 궤도", VenusOrbit, ring, new Color32(135, 150, 178, 150));
        AddOrbit("지구 궤도", EarthOrbit, ring, new Color32(102, 147, 197, 170));

        Sprite glow = CreateSprite(128, 128, (x, y) =>
        {
            float falloff = Mathf.Clamp01(1 - Mathf.Sqrt(x * x + y * y));
            return new Color(1, 0.54f, 0.19f, falloff * falloff * 0.48f);
        });
        AddSprite("태양빛", glow, 3.4f, -3, Color.white);
        AddSprite("태양", CreateBody(SunColor, 0, true), 1.36f, 0, Color.white);
        mercury = AddBody("수성", CreateBody(MercuryColor, 2), 0.32f, 1, visuals);
        venus = AddBody("금성", CreateBody(VenusColor, 4), 0.49f, 1, visuals);
        earth = AddBody("지구", CreateBody(EarthColor, 8, terrain: true), 0.58f, 1, visuals);
        Sprite moonRing = CreateRing(256, 0.027f);
        AddOrbit("달 궤도", MoonOrbit, moonRing, new Color32(146, 193, 238, 185), earth);
        moon = AddBody("달", CreateBody(MoonColor, 12), 0.21f, 2, earth);
        UpdatePositions();
    }

    private void Update()
    {
        if (!paused)
        {
            elapsedDays += Time.unscaledDeltaTime * CurrentDaysPerSecond;
            UpdatePositions();
        }
    }

    private void LateUpdate()
    {
        float width = Mathf.Max(1, Screen.width);
        float height = Mathf.Max(1, Screen.height);
        float scale = InterfaceScale;
        float top = 108 * scale;
        float bottom = height - FooterHeight * scale;
        float chartHeight = Mathf.Max(1, bottom - top);
        float pixelsPerUnit = Mathf.Min((width - 24 * scale) / 11.3f, chartHeight / 10.7f);
        pixelsPerUnit = Mathf.Max(0.1f, pixelsPerUnit);
        orbitCamera.orthographicSize = height / (2 * pixelsPerUnit);
        float centerFromTop = (top + bottom) * 0.5f;
        float cameraY = (centerFromTop - height * 0.5f) / pixelsPerUnit;
        orbitCamera.transform.position = new Vector3(0, cameraY, -10);
        starfield.position = new Vector3(0, cameraY, 0);
        starfield.localScale = new Vector3(width / pixelsPerUnit, height / pixelsPerUnit, 1);
    }

    private void UpdatePositions()
    {
        mercury.localPosition = PositionOnOrbit(elapsedDays, MercuryPeriod, MercuryOrbit, 147);
        venus.localPosition = PositionOnOrbit(elapsedDays, VenusPeriod, VenusOrbit, 221);
        earth.localPosition = PositionOnOrbit(elapsedDays, EarthPeriod, EarthOrbit, 36);
        moon.localPosition = PositionOnOrbit(elapsedDays, MoonPeriod, MoonOrbit, 27);
    }

    private static Vector3 PositionOnOrbit(double days, double period, float radius, double phase)
    {
        double angle = (days % period / period + phase / 360) * 2 * Math.PI;
        return new Vector3(radius * (float)Math.Cos(angle), radius * (float)Math.Sin(angle));
    }

    private void AddOrbit(string orbitName, float radius, Sprite ring, Color color, Transform parent = null)
    {
        AddSprite(orbitName, ring, radius * 2 / RingRadius, -1, color, parent);
    }

    private Sprite CreateRing(int size, float thickness)
    {
        return CreateSprite(size, size, (x, y) =>
        {
            float distance = Mathf.Abs(Mathf.Sqrt(x * x + y * y) - RingRadius);
            return new Color(1, 1, 1, 1 - Mathf.SmoothStep(0, 1, distance / thickness));
        });
    }

    private Transform AddBody(string bodyName, Sprite sprite, float size, int layer, Transform parent)
    {
        var anchor = new GameObject(bodyName).transform;
        anchor.SetParent(parent, false);
        AddSprite("표면", sprite, size, layer, Color.white, anchor);
        return anchor;
    }

    private Transform AddSprite(string objectName, Sprite sprite, float size, int layer, Color color,
        Transform parent = null)
    {
        var graphic = new GameObject(objectName).AddComponent<SpriteRenderer>();
        graphic.transform.SetParent(parent != null ? parent : visuals, false);
        graphic.transform.localScale = new Vector3(size, size, 1);
        graphic.sprite = sprite;
        graphic.sortingOrder = layer;
        graphic.color = color;
        return graphic.transform;
    }

    private Sprite CreateBody(Color color, float seed, bool luminous = false, bool terrain = false)
    {
        return CreateSprite(128, 128, (x, y) =>
        {
            float radiusSquared = x * x + y * y;
            if (radiusSquared >= 1)
                return Color.clear;

            float surface = Mathf.PerlinNoise(x * 4.3f + seed + 23, y * 4.3f + 9);
            float detailNoise = Mathf.PerlinNoise(x * 16 + seed + 23, y * 16 + 7);
            float depth = Mathf.Sqrt(1 - radiusSquared);
            float light = Mathf.Clamp01(-0.46f * x + 0.53f * y + 0.71f * depth);
            Color tint = color;
            if (terrain)
                tint = Color.Lerp(color, new Color32(85, 199, 134, 255), Mathf.SmoothStep(0, 1, (surface - 0.48f) * 7));
            if (luminous)
                tint = Color.Lerp(new Color32(234, 94, 26, 255), new Color32(255, 228, 133, 255),
                    Mathf.Clamp01(0.29f + 0.57f * surface + 0.24f * detailNoise + 0.22f * depth));
            float brightness = luminous ? 1 : (0.33f + 0.71f * light) * (0.80f + 0.26f * detailNoise);
            return new Color(tint.r * brightness, tint.g * brightness, tint.b * brightness,
                Mathf.Clamp01((1 - Mathf.Sqrt(radiusSquared)) * 65));
        });
    }

    private Sprite CreateStarfield()
    {
        const int size = 1024;
        var pixels = new Color32[size * size];
        var random = new System.Random(86);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float nx = x / (float)size - 0.55f;
                float ny = y / (float)size - 0.51f;
                float glow = Mathf.Clamp01(1 - 2 * Mathf.Sqrt(nx * nx + ny * ny));
                pixels[y * size + x] = new Color32(7, (byte)(12 + glow * 9), (byte)(25 + glow * 15), 255);
            }
        }
        for (int i = 0; i < 850; i++)
        {
            int x = random.Next(2, size - 2);
            int y = random.Next(2, size - 2);
            int brightness = random.Next(24, 100);
            pixels[y * size + x] = new Color32((byte)brightness, (byte)(brightness + 13), (byte)(brightness + 35), 255);
        }
        return CreateSprite(size, size, pixels);
    }

    private Sprite CreateSprite(int width, int height, Func<float, float, Color> sample)
    {
        var pixels = new Color32[width * height];
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
                pixels[y * width + x] = sample(2f * (x + 0.5f) / width - 1, 2f * (y + 0.5f) / height - 1);
        return CreateSprite(width, height, pixels);
    }

    private Sprite CreateSprite(int width, int height, Color32[] pixels)
    {
        var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        var sprite = Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), width,
            0, SpriteMeshType.FullRect);
        generatedAssets.Add(sprite);
        generatedAssets.Add(texture);
        return sprite;
    }

    private float InterfaceScale => Mathf.Min(Mathf.Clamp(Screen.height / 660f, 0.60f, 1.35f), Screen.width / 355f);
    private bool Narrow => Screen.width / InterfaceScale < 650;
    private float FooterHeight => Narrow ? 153 : 106;

    private void OnGUI()
    {
        InitializeStyles();
        var previousMatrix = GUI.matrix;
        var previousColor = GUI.color;
        float scale = InterfaceScale;
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
        float width = Screen.width / scale;
        float height = Screen.height / scale;
        float footer = height - FooterHeight;

        GUI.Label(new Rect(21, 15, width - 42, 39), "태양계 공전 시뮬레이션", heading);
        GUI.Label(new Rect(22, 57, width - 44, 23), "원형 궤도 · 크기와 거리는 보기 쉽게 조정", detail);
        Paint(new Rect(22, 88, width - 44, 1), new Color32(59, 81, 111, 255));

        DrawControls(width, footer);
        DrawLegend(width, footer + 52);
        GUI.color = previousColor;
        GUI.matrix = previousMatrix;
    }

    private void DrawControls(float width, float top)
    {
        Paint(new Rect(22, top, width - 44, 1), new Color32(59, 81, 111, 255));
        if (GUI.Button(new Rect(22, top + 10, 69, 31), paused ? "재생" : "일시 정지", button))
            paused = !paused;
        if (GUI.Button(new Rect(98, top + 10, 64, 31), "초기화", button))
        {
            elapsedDays = 0;
            UpdatePositions();
        }
        string speedLabel = IsRealTime ? "실시간" : $"속도 {Speeds[speedIndex]}배";
        if (GUI.Button(new Rect(169, top + 10, 81, 31), speedLabel, button))
            speedIndex = (speedIndex + 1) % (Speeds.Length + 1);
        GUI.Label(new Rect(255, top + 12, width - 265, 27), FormatElapsedTime(), caption);
    }

    private string FormatElapsedTime()
    {
        if (!IsRealTime)
            return $"{elapsedDays:0.0}일 경과";

        TimeSpan time = TimeSpan.FromDays(elapsedDays);
        string clock = time.ToString(@"hh\:mm\:ss");
        return time.Days > 0 ? $"{time.Days}일 {clock}" : clock;
    }

    private void DrawLegend(float width, float top)
    {
        int columns = Narrow ? 3 : 5;
        float cell = (width - 44) / columns;
        DrawLegendItem("태양", "공전 중심", SunColor, 0, columns, cell, top);
        DrawLegendItem("수성", $"{MercuryPeriod:0.##}일", MercuryColor, 1, columns, cell, top);
        DrawLegendItem("금성", $"{VenusPeriod:0.##}일", VenusColor, 2, columns, cell, top);
        DrawLegendItem("지구", $"{EarthPeriod:0.##}일", EarthColor, 3, columns, cell, top);
        DrawLegendItem("달", $"{MoonPeriod:0.##}일", MoonColor, 4, columns, cell, top);
    }

    private void DrawLegendItem(string bodyName, string period, Color tint, int index, int columns, float cell, float top)
    {
        float x = 22 + index % columns * cell;
        float y = top + index / columns * 45;
        Paint(new Rect(x, y + 8, 7, 7), tint);
        GUI.Label(new Rect(x + 13, y, cell - 13, 23), bodyName, caption);
        GUI.Label(new Rect(x + 13, y + 20, cell - 13, 20), period, detail);
    }

    private static void Paint(Rect rect, Color color)
    {
        GUI.color = color;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = Color.white;
    }

    private void InitializeStyles()
    {
        if (heading != null)
            return;
        heading = new GUIStyle(GUI.skin.label) { font = koreanFont, fontSize = 28, fontStyle = FontStyle.Bold, normal = { textColor = Ink } };
        caption = new GUIStyle(GUI.skin.label) { font = koreanFont, fontSize = 14, fontStyle = FontStyle.Bold, normal = { textColor = Ink } };
        detail = new GUIStyle(GUI.skin.label) { font = koreanFont, fontSize = 13, normal = { textColor = Muted } };
        button = new GUIStyle(GUI.skin.button) { font = koreanFont, fontSize = 13 };
    }

    private void OnDestroy()
    {
        if (visuals != null)
            Destroy(visuals.gameObject);
        foreach (var asset in generatedAssets)
            Destroy(asset);
    }
}
