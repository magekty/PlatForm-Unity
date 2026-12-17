using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

public enum GameState
{
    Title,
    Play,
    Pause,
    GameOver
}

public class GameCore : MonoBehaviour
{
    public static GameCore Instance { get; private set; }

    public GameState State { get; private set; } = GameState.Title;

    public float Dt => State == GameState.Play ? Time.deltaTime : 0f;
    public float RealDt => Time.unscaledDeltaTime;

    private Coroutine _timeScaleRoutine;
    private Font _cachedFont;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        State = GameState.Title;
        Time.timeScale = 1f;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    public void SetState(GameState newState)
    {
        State = newState;

        if (_timeScaleRoutine != null)
        {
            StopCoroutine(_timeScaleRoutine);
            _timeScaleRoutine = null;
        }

        if (State == GameState.Pause)
        {
            Time.timeScale = 0f;
        }
        else
        {
            Time.timeScale = 1f;
        }
    }

    public void SetTimeScale(float scale, float duration)
    {
        if (_timeScaleRoutine != null)
        {
            StopCoroutine(_timeScaleRoutine);
            _timeScaleRoutine = null;
        }

        if (duration <= 0f)
        {
            Time.timeScale = State == GameState.Pause ? 0f : Mathf.Max(0f, scale);
            return;
        }

        _timeScaleRoutine = StartCoroutine(CoTimeScale(Mathf.Max(0f, scale), duration));
    }

    private IEnumerator CoTimeScale(float scale, float duration)
    {
        Time.timeScale = scale;
        yield return new WaitForSecondsRealtime(duration);
        Time.timeScale = State == GameState.Pause ? 0f : 1f;
        _timeScaleRoutine = null;
    }

    public Sprite CreateRectSprite(int w, int h, Color color)
    {
        int width = Mathf.Max(1, w);
        int height = Mathf.Max(1, h);

        Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        tex.wrapMode = TextureWrapMode.Clamp;

        Color[] pixels = new Color[width * height];
        for (int i = 0; i < pixels.Length; i++)
        {
            pixels[i] = color;
        }

        tex.SetPixels(pixels);
        tex.Apply();

        return Sprite.Create(
            tex,
            new Rect(0f, 0f, width, height),
            new Vector2(0.5f, 0.5f),
            32f
        );
    }

    public Sprite CreateCircleSprite(int radius, Color color)
    {
        int r = Mathf.Max(1, radius);
        int size = r * 2;

        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;

        Color[] pixels = new Color[size * size];
        float center = r - 0.5f;
        float rSq = r * r;
        float innerRSq = Mathf.Max(0f, (r - 1.5f) * (r - 1.5f));

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = x - center;
                float dy = y - center;
                float distSq = dx * dx + dy * dy;

                if (distSq <= innerRSq)
                {
                    pixels[y * size + x] = color;
                }
                else if (distSq <= rSq)
                {
                    float dist = Mathf.Sqrt(distSq);
                    float alphaFactor = Mathf.Clamp01(r - dist);
                    pixels[y * size + x] = new Color(color.r, color.g, color.b, color.a * alphaFactor);
                }
                else
                {
                    pixels[y * size + x] = Color.clear;
                }
            }
        }

        tex.SetPixels(pixels);
        tex.Apply();

        return Sprite.Create(
            tex,
            new Rect(0f, 0f, size, size),
            new Vector2(0.5f, 0.5f),
            32f
        );
    }

    public Canvas CreateCanvas(string name, int sortOrder)
    {
        EnsureEventSystem();

        GameObject canvasObj = new GameObject(string.IsNullOrEmpty(name) ? "RuntimeCanvas" : name);
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = sortOrder;

        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        canvasObj.AddComponent<GraphicRaycaster>();

        return canvas;
    }

    public Text CreateText(Transform parent, string content, int fontSize, TextAnchor align, Color color)
    {
        GameObject textObj = new GameObject("Text");
        if (parent != null)
        {
            textObj.transform.SetParent(parent, false);
        }

        RectTransform rt = textObj.AddComponent<RectTransform>();
        rt.sizeDelta = new Vector2(400f, 60f);

        Text text = textObj.AddComponent<Text>();
        text.font = GetSafeFont(fontSize);
        text.text = content ?? string.Empty;
        text.fontSize = Mathf.Max(8, fontSize);
        text.alignment = align;
        text.color = color;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.raycastTarget = false;

        return text;
    }

    public Button CreateButton(Transform parent, string label, UnityAction onClick)
    {
        GameObject btnObj = new GameObject("Button");
        if (parent != null)
        {
            btnObj.transform.SetParent(parent, false);
        }

        RectTransform btnRt = btnObj.AddComponent<RectTransform>();
        btnRt.sizeDelta = new Vector2(260f, 56f);

        Image bg = btnObj.AddComponent<Image>();
        bg.color = new Color(0.14f, 0.22f, 0.30f, 0.95f);

        Button button = btnObj.AddComponent<Button>();
        button.targetGraphic = bg;

        ColorBlock colors = button.colors;
        colors.normalColor = new Color(0.14f, 0.22f, 0.30f, 0.95f);
        colors.highlightedColor = new Color(0.22f, 0.36f, 0.48f, 1f);
        colors.pressedColor = new Color(0.10f, 0.16f, 0.22f, 1f);
        colors.selectedColor = colors.highlightedColor;
        colors.disabledColor = new Color(0.10f, 0.12f, 0.14f, 0.5f);
        button.colors = colors;

        if (onClick != null)
        {
            button.onClick.AddListener(onClick);
        }

        Text labelText = CreateText(btnObj.transform, label, 22, TextAnchor.MiddleCenter, Color.white);
        RectTransform labelRt = labelText.GetComponent<RectTransform>();
        labelRt.anchorMin = Vector2.zero;
        labelRt.anchorMax = Vector2.one;
        labelRt.offsetMin = new Vector2(8f, 4f);
        labelRt.offsetMax = new Vector2(-8f, -4f);

        return button;
    }

    private void EnsureEventSystem()
    {
        EventSystem existing = FindFirstObjectByType<EventSystem>();
        if (existing == null)
        {
            GameObject esObj = new GameObject("EventSystem");
            esObj.AddComponent<EventSystem>();
            esObj.AddComponent<InputSystemUIInputModule>();
        }
        else if (existing.GetComponent<InputSystemUIInputModule>() == null)
        {
            StandaloneInputModule legacyModule = existing.GetComponent<StandaloneInputModule>();
            if (legacyModule != null)
            {
                Destroy(legacyModule);
            }
            existing.gameObject.AddComponent<InputSystemUIInputModule>();
        }
    }

    private Font GetSafeFont(int fontSize)
    {
        if (_cachedFont == null)
        {
            _cachedFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (_cachedFont == null)
            {
                _cachedFont = Font.CreateDynamicFontFromOSFont("Arial", Mathf.Max(14, fontSize));
            }
        }
        return _cachedFont;
    }
}
