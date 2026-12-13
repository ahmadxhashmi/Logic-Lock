using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class LoadingScreenUI : MonoBehaviour
{
    public static LoadingScreenUI Instance { get; private set; }

    private CanvasGroup _canvasGroup;
    private Text _floorText;
    private Text _statusText;
    private Text _percentText;
    private Image _progressFill;
    private GameObject _root;

    public static LoadingScreenUI EnsureInstance()
    {
        if (Instance != null) return Instance;
        var go = new GameObject("LoadingScreenCanvas");
        DontDestroyOnLoad(go);
        Instance = go.AddComponent<LoadingScreenUI>();
        if (Instance._root == null) Instance.BuildUI();
        return Instance;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        if (_root == null) BuildUI();
    }

    private void BuildUI()
    {
        if (_root != null) return;

        var canvas = GetComponent<Canvas>();
        if (canvas == null) canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;

        var scaler = GetComponent<CanvasScaler>();
        if (scaler == null) scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        if (GetComponent<GraphicRaycaster>() == null) gameObject.AddComponent<GraphicRaycaster>();
        _canvasGroup = GetComponent<CanvasGroup>();
        if (_canvasGroup == null) _canvasGroup = gameObject.AddComponent<CanvasGroup>();
        _canvasGroup.alpha = 0f;
        _canvasGroup.blocksRaycasts = false;

        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        // Fullscreen dark obsidian-purple backdrop
        var bg = MakeImg(transform, "LoadingBackdrop", new Color(0.045f, 0.024f, 0.085f, 1f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        _root = bg.gameObject;

        // Top & bottom neon purple bars
        MakeImg(bg.transform, "TopBar", new Color(0.68f, 0.20f, 1.00f, 0.95f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -2.5f), new Vector2(0f, 5f));
        MakeImg(bg.transform, "BottomBar", new Color(0.85f, 0.28f, 0.96f, 0.95f), new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 2.5f), new Vector2(0f, 5f));

        // Center content box
        var box = MakeImg(bg.transform, "CenterBox", new Color(0.08f, 0.04f, 0.15f, 0.92f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760f, 290f));
        var ol = box.gameObject.AddComponent<Outline>();
        ol.effectColor = new Color(0.68f, 0.24f, 1.00f, 0.85f);
        ol.effectDistance = new Vector2(2f, -2f);

        MakeTxt(box.transform, "Header", "<LOGIC> LOCK", font, 20, FontStyle.Bold, new Color(0.75f, 0.48f, 1.00f, 0.95f), new Vector2(0f, 95f), new Vector2(680f, 34f));
        _floorText = MakeTxt(box.transform, "FloorTitle", "FLOOR 2  •  IT DEPARTMENT", font, 34, FontStyle.Bold, new Color(0.96f, 0.93f, 1.00f, 1f), new Vector2(0f, 42f), new Vector2(680f, 50f));

        // Progress bar track
        var track = MakeImg(box.transform, "ProgressTrack", new Color(0.16f, 0.09f, 0.28f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -25f), new Vector2(620f, 22f));
        var trackOl = track.gameObject.AddComponent<Outline>();
        trackOl.effectColor = new Color(0.55f, 0.20f, 0.90f, 0.85f);
        trackOl.effectDistance = new Vector2(1.5f, -1.5f);

        // Progress bar fill (scales anchorMax.x from 0 to 1)
        _progressFill = MakeImg(track.transform, "ProgressFill", new Color(0.74f, 0.26f, 1.00f, 1f), new Vector2(0f, 0f), new Vector2(0f, 1f), Vector2.zero, Vector2.zero);
        _progressFill.rectTransform.offsetMin = Vector2.zero;
        _progressFill.rectTransform.offsetMax = Vector2.zero;

        _statusText = MakeTxt(box.transform, "StatusText", "LOADING NEXT FLOOR...", font, 18, FontStyle.Bold, new Color(0.80f, 0.68f, 0.96f, 0.9f), new Vector2(-110f, -78f), new Vector2(400f, 32f), TextAnchor.MiddleLeft);
        _percentText = MakeTxt(box.transform, "PercentText", "0%", font, 20, FontStyle.Bold, new Color(0.92f, 0.72f, 1.00f, 1f), new Vector2(210f, -78f), new Vector2(200f, 32f), TextAnchor.MiddleRight);

        _root.SetActive(false);
    }

    public IEnumerator Show(string floorLabel)
    {
        if (_root == null) BuildUI();
        _root.SetActive(true);
        if (_floorText != null) _floorText.text = floorLabel;
        SetProgress(0f);
        _canvasGroup.blocksRaycasts = true;

        float t = 0f;
        while (t < 0.25f)
        {
            t += Time.unscaledDeltaTime;
            _canvasGroup.alpha = Mathf.Lerp(0f, 1f, t / 0.25f);
            yield return null;
        }
        _canvasGroup.alpha = 1f;
    }

    public void SetProgress(float progress01)
    {
        float p = Mathf.Clamp01(progress01);
        if (_progressFill != null)
        {
            _progressFill.rectTransform.anchorMax = new Vector2(p, 1f);
            _progressFill.rectTransform.offsetMin = Vector2.zero;
            _progressFill.rectTransform.offsetMax = Vector2.zero;
        }
        if (_percentText != null)
            _percentText.text = Mathf.RoundToInt(p * 100f) + "%";
        if (_statusText != null)
        {
            int dots = ((int)(Time.unscaledTime * 3f)) % 4;
            _statusText.text = "LOADING NEXT FLOOR" + new string('.', dots);
        }
    }

    public IEnumerator Hide()
    {
        SetProgress(1f);
        float t = 0f;
        while (t < 0.35f)
        {
            t += Time.unscaledDeltaTime;
            _canvasGroup.alpha = Mathf.Lerp(1f, 0f, t / 0.35f);
            yield return null;
        }
        _canvasGroup.alpha = 0f;
        _canvasGroup.blocksRaycasts = false;
        if (_root != null) _root.SetActive(false);
    }

    private static Image MakeImg(Transform parent, string name, Color col, Vector2 aMin, Vector2 aMax, Vector2 pos, Vector2 size)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = aMin; rt.anchorMax = aMax;
        rt.anchoredPosition = pos; rt.sizeDelta = size;
        var img = go.AddComponent<Image>();
        img.color = col;
        return img;
    }

    private static Text MakeTxt(Transform parent, string name, string text, Font font, int size, FontStyle style, Color col, Vector2 pos, Vector2 box, TextAnchor align = TextAnchor.MiddleCenter)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f); rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos; rt.sizeDelta = box;
        var t = go.AddComponent<Text>();
        t.text = text; t.font = font; t.fontSize = size; t.fontStyle = style;
        t.color = col; t.alignment = align; t.raycastTarget = false;
        return t;
    }
}
