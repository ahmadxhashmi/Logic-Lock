using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class InteractionHUD : MonoBehaviour
{
    public static InteractionHUD Instance { get; private set; }

    private GameObject _hudRoot;
    private Image _crosshairDot;
    private RectTransform _crosshairRect;
    private GameObject _promptPill;
    private Outline _promptOutline;
    private Text _promptText;
    private string _noticeMessage;
    private Color _noticeColor;
    private float _noticeEndTime;

    private FPPPlayerController _player;
    private TerminalInteractable[] _terminals;
    private FloorExitTrigger[] _exits;
    private Door[] _doors;
    private Transform _autoDoor;
    private float _nextScanTime;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoCreate()
    {
        EnsureInstance();
    }

    public static InteractionHUD EnsureInstance()
    {
        if (Instance != null) return Instance;
        var go = new GameObject("InteractionHUDCanvas");
        DontDestroyOnLoad(go);
        Instance = go.AddComponent<InteractionHUD>();
        if (Instance._hudRoot == null) Instance.BuildUI();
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
        SceneManager.sceneLoaded += OnSceneLoaded;
        if (_hudRoot == null) BuildUI();
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene s, LoadSceneMode mode)
    {
        RefreshCache();
    }

    private void RefreshCache()
    {
        _player = FindFirstObjectByType<FPPPlayerController>();
        _terminals = FindObjectsByType<TerminalInteractable>(FindObjectsSortMode.None);
        _exits = FindObjectsByType<FloorExitTrigger>(FindObjectsSortMode.None);
        _doors = FindObjectsByType<Door>(FindObjectsSortMode.None);
        var ad = GameObject.Find("AutoDoor_Floor0");
        _autoDoor = ad != null ? ad.transform : null;
    }

    private void BuildUI()
    {
        if (_hudRoot != null) return;

        var canvas = GetComponent<Canvas>();
        if (canvas == null) canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 500;

        var scaler = GetComponent<CanvasScaler>();
        if (scaler == null) scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        // Root container
        var rootGo = new GameObject("HUDRoot");
        rootGo.transform.SetParent(transform, false);
        var rootRt = rootGo.AddComponent<RectTransform>();
        rootRt.anchorMin = Vector2.zero;
        rootRt.anchorMax = Vector2.one;
        rootRt.offsetMin = Vector2.zero;
        rootRt.offsetMax = Vector2.zero;
        _hudRoot = rootGo;

        // 1. Center White Crosshair Dot (circular procedural sprite with subtle dark outline)
        var dotGo = new GameObject("CrosshairDot");
        dotGo.transform.SetParent(rootGo.transform, false);
        _crosshairRect = dotGo.AddComponent<RectTransform>();
        _crosshairRect.anchorMin = new Vector2(0.5f, 0.5f);
        _crosshairRect.anchorMax = new Vector2(0.5f, 0.5f);
        _crosshairRect.anchoredPosition = Vector2.zero;
        _crosshairRect.sizeDelta = new Vector2(9f, 9f);
        _crosshairDot = dotGo.AddComponent<Image>();
        _crosshairDot.sprite = CreateCircleSprite(32);
        _crosshairDot.color = new Color(1f, 1f, 1f, 0.95f);
        _crosshairDot.raycastTarget = false;
        var dotOl = dotGo.AddComponent<Outline>();
        dotOl.effectColor = new Color(0f, 0f, 0f, 0.75f);
        dotOl.effectDistance = new Vector2(1.2f, -1.2f);

        // 2. Interaction Prompt Pill ("Press E to interact <object name>")
        var pillGo = new GameObject("InteractionPrompt");
        pillGo.transform.SetParent(rootGo.transform, false);
        var pillRt = pillGo.AddComponent<RectTransform>();
        pillRt.anchorMin = new Vector2(0.5f, 0.5f);
        pillRt.anchorMax = new Vector2(0.5f, 0.5f);
        pillRt.anchoredPosition = new Vector2(0f, -155f);
        pillRt.sizeDelta = new Vector2(560f, 52f);
        var pillImg = pillGo.AddComponent<Image>();
        pillImg.color = new Color(0.06f, 0.03f, 0.14f, 0.86f);
        pillImg.raycastTarget = false;
        _promptOutline = pillGo.AddComponent<Outline>();
        _promptOutline.effectColor = new Color(0.68f, 0.28f, 1.00f, 0.92f);
        _promptOutline.effectDistance = new Vector2(1.8f, -1.8f);
        _promptPill = pillGo;

        var txtGo = new GameObject("PromptText");
        txtGo.transform.SetParent(pillGo.transform, false);
        var txtRt = txtGo.AddComponent<RectTransform>();
        txtRt.anchorMin = Vector2.zero;
        txtRt.anchorMax = Vector2.one;
        txtRt.offsetMin = new Vector2(16f, 0f);
        txtRt.offsetMax = new Vector2(-16f, 0f);
        _promptText = txtGo.AddComponent<Text>();
        _promptText.font = font;
        _promptText.fontSize = 21;
        _promptText.fontStyle = FontStyle.Bold;
        _promptText.color = Color.white;
        _promptText.alignment = TextAnchor.MiddleCenter;
        _promptText.raycastTarget = false;

        _promptPill.SetActive(false);
    }

    public void ShowNotice(string message, Color borderColor, float duration = 2.5f)
    {
        _noticeMessage = message;
        _noticeColor = borderColor;
        _noticeEndTime = Time.unscaledTime + duration;
    }

    private void Update()
    {
        if (_hudRoot == null) return;

        if (_player == null)
        {
            if (Time.unscaledTime >= _nextScanTime)
            {
                RefreshCache();
                _nextScanTime = Time.unscaledTime + 1.0f;
            }
        }

        bool gameplayActive = _player != null
            && _player.enabled
            && _player.gameObject.activeInHierarchy
            && !TerminalUI.IsOpen
            && (FloorManager.Instance == null || !FloorManager.Instance.IsTransitioning);

        if (_hudRoot.activeSelf != gameplayActive)
            _hudRoot.SetActive(gameplayActive);

        if (!gameplayActive) return;

        bool showingNotice = Time.unscaledTime < _noticeEndTime && !string.IsNullOrEmpty(_noticeMessage);
        string promptLine = FindNearestPrompt(_player.transform.position, out Color borderColor);
        bool hasTarget = !string.IsNullOrEmpty(promptLine);

        if (_promptPill != null)
        {
            bool showPill = showingNotice || hasTarget;
            if (_promptPill.activeSelf != showPill)
                _promptPill.SetActive(showPill);

            if (showingNotice)
            {
                if (_promptText != null) _promptText.text = _noticeMessage;
                if (_promptOutline != null) _promptOutline.effectColor = _noticeColor;
            }
            else if (hasTarget)
            {
                if (_promptText != null) _promptText.text = promptLine;
                if (_promptOutline != null) _promptOutline.effectColor = borderColor;
            }
        }

        // Subtle crosshair dot feedback when aiming near an interactable
        if (_crosshairRect != null && _crosshairDot != null)
        {
            float targetSize = hasTarget ? 12f : 9f;
            float sz = Mathf.Lerp(_crosshairRect.sizeDelta.x, targetSize, Time.unscaledDeltaTime * 12f);
            _crosshairRect.sizeDelta = new Vector2(sz, sz);
            _crosshairDot.color = hasTarget
                ? new Color(0.86f, 0.72f, 1.00f, 1f)
                : new Color(1f, 1f, 1f, 0.95f);
        }
    }

    private string FindNearestPrompt(Vector3 playerPos, out Color borderColor)
    {
        string bestPrompt = null;
        float bestDist = float.MaxValue;
        borderColor = new Color(0.68f, 0.28f, 1.00f, 0.92f);

        // 1. Terminals (must be within tight range AND player looking toward the PC)
        if (_terminals != null)
        {
            foreach (var term in _terminals)
            {
                if (term == null || !term.isActiveAndEnabled) continue;
                if (!term.IsPlayerInRange()) continue;
                float d = Vector3.Distance(playerPos, term.transform.position);
                if (d < bestDist)
                {
                    bestDist = d;
                    string label = string.IsNullOrEmpty(term.displayName) ? "PC Terminal" : term.displayName;
                    bestPrompt = "Press E to interact " + label;
                    borderColor = new Color(0.68f, 0.28f, 1.00f, 0.92f);
                }
            }
        }

        // 2. Floor Exit Doors
        if (_exits != null)
        {
            foreach (var exit in _exits)
            {
                if (exit == null || !exit.isActiveAndEnabled || exit.targetFloorIndex < 0) continue;
                float d = Vector3.Distance(playerPos, exit.transform.position);
                if (d <= exit.interactionRange && d < bestDist)
                {
                    bestDist = d;
                    if (ExitDoorController.IsCurrentFloorUnlocked)
                    {
                        bestPrompt = "Press E to interact Exit Door [UNLOCKED]";
                        borderColor = new Color(0.24f, 0.95f, 0.55f, 0.95f);
                    }
                    else
                    {
                        bestPrompt = "Exit Door [LOCKED] — Use CCTV PC";
                        borderColor = new Color(1.00f, 0.28f, 0.34f, 0.95f);
                    }
                }
            }
        }

        // 3. Interactable Office Doors
        if (_doors != null)
        {
            foreach (var door in _doors)
            {
                if (door == null || !door.isActiveAndEnabled || door.isAutomatic) continue;
                if (door.gameObject.name.StartsWith("AutoDoor_Floor")) continue;
                var anim = door.GetComponent<Animation>();
                if (anim == null || anim.clip == null) continue;
                float d = Vector3.Distance(playerPos, door.transform.position);
                if (d <= door.interactionDistance && d < bestDist)
                {
                    bestDist = d;
                    bestPrompt = "Press E to interact Office Door";
                    borderColor = new Color(0.68f, 0.28f, 1.00f, 0.92f);
                }
            }
        }

        // 4. Sliding Auto Door
        if (_autoDoor != null && _player != null)
        {
            float d = Vector3.Distance(playerPos, _autoDoor.position);
            if (d <= _player.doorOpenDistance && d < bestDist)
            {
                bestDist = d;
                bestPrompt = "Press E to interact Sliding Door";
                borderColor = new Color(0.68f, 0.28f, 1.00f, 0.92f);
            }
        }

        return bestPrompt;
    }

    private static Sprite CreateCircleSprite(int size)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        float r = size * 0.5f;
        float rSq = (r - 1.5f) * (r - 1.5f);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = x + 0.5f - r;
                float dy = y + 0.5f - r;
                float dSq = dx * dx + dy * dy;
                float alpha = dSq <= rSq ? 1f : Mathf.Clamp01(1f - (Mathf.Sqrt(dSq) - (r - 1.5f)));
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
    }
}
