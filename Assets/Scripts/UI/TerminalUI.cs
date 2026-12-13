using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class TerminalUI : MonoBehaviour
{
    public static TerminalUI Instance { get; private set; }
    public static bool IsOpen { get; private set; }
    public static int LastClosedFrame { get; private set; } = -10;

    private GameObject _root;
    private Text _titleText;
    private Text _outputText;
    private Text _statusLeftText;
    private InputField _commandInput;
    private readonly List<string> _lines = new List<string>();
    private const int MaxLines = 16;
    private FPPPlayerController _cachedPlayer;

    public static TerminalUI EnsureInstance()
    {
        if (Instance != null) return Instance;
        var go = new GameObject("TerminalUICanvas");
        DontDestroyOnLoad(go);
        Instance = go.AddComponent<TerminalUI>();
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
        canvas.sortingOrder = 950;

        var scaler = GetComponent<CanvasScaler>();
        if (scaler == null) scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        if (GetComponent<GraphicRaycaster>() == null) gameObject.AddComponent<GraphicRaycaster>();

        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        // Fullscreen dimmed cyber backdrop
        var backdrop = MakeImg(transform, "TerminalBackdrop", new Color(0.025f, 0.012f, 0.055f, 0.84f),
            Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        _root = backdrop.gameObject;

        // Main terminal window
        var window = MakeImg(backdrop.transform, "TerminalWindow", new Color(0.045f, 0.025f, 0.095f, 0.98f),
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1140f, 700f));
        var winOutline = window.gameObject.AddComponent<Outline>();
        winOutline.effectColor = new Color(0.68f, 0.26f, 1.00f, 0.95f);
        winOutline.effectDistance = new Vector2(2.5f, -2.5f);

        // Top title bar
        var titleBar = MakeImg(window.transform, "TitleBar", new Color(0.11f, 0.05f, 0.22f, 1f),
            new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -28f), new Vector2(0f, 56f));
        MakeImg(titleBar.transform, "TitleAccent", new Color(0.75f, 0.28f, 1.00f, 1f),
            new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 1f), new Vector2(0f, 2f));

        // Window traffic-light dots
        MakeImg(titleBar.transform, "Dot1", new Color(0.95f, 0.30f, 0.42f, 1f),
            new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(26f, 0f), new Vector2(14f, 14f));
        MakeImg(titleBar.transform, "Dot2", new Color(1.00f, 0.72f, 0.22f, 1f),
            new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(48f, 0f), new Vector2(14f, 14f));
        MakeImg(titleBar.transform, "Dot3", new Color(0.24f, 0.95f, 0.55f, 1f),
            new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(70f, 0f), new Vector2(14f, 14f));

        _titleText = MakeTxt(titleBar.transform, "TitleText", "<LOGIC> LOCK  //  CCTV TERMINAL", font, 20, FontStyle.Bold,
            new Color(0.92f, 0.82f, 1.00f, 1f), new Vector2(0f, 0f), new Vector2(760f, 40f), TextAnchor.MiddleCenter);

        // Close button [ESC] on top-right
        var closeBg = MakeImg(titleBar.transform, "CloseButton", new Color(0.45f, 0.14f, 0.65f, 0.9f),
            new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-78f, 0f), new Vector2(120f, 34f));
        var closeBtn = closeBg.gameObject.AddComponent<Button>();
        closeBtn.onClick.AddListener(Close);
        MakeTxt(closeBg.transform, "CloseLabel", "[ESC] CLOSE", font, 15, FontStyle.Bold,
            Color.white, Vector2.zero, new Vector2(120f, 34f), TextAnchor.MiddleCenter);

        // Inner console screen area
        var consoleBg = MakeImg(window.transform, "ConsoleScreen", new Color(0.02f, 0.015f, 0.045f, 1f),
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 24f), new Vector2(1076f, 480f));
        var conOutline = consoleBg.gameObject.AddComponent<Outline>();
        conOutline.effectColor = new Color(0.38f, 0.16f, 0.62f, 0.7f);
        conOutline.effectDistance = new Vector2(1.5f, -1.5f);

        _outputText = MakeTxt(consoleBg.transform, "OutputText", "", font, 22, FontStyle.Normal,
            new Color(0.42f, 1.00f, 0.68f, 1f), new Vector2(0f, 0f), new Vector2(1030f, 444f), TextAnchor.UpperLeft);
        _outputText.lineSpacing = 1.22f;

        // Command Input Bar
        var inputBar = MakeImg(window.transform, "CommandInputBar", new Color(0.05f, 0.025f, 0.11f, 1f),
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-72f, -256f), new Vector2(932f, 54f));
        var inOutline = inputBar.gameObject.AddComponent<Outline>();
        inOutline.effectColor = new Color(0.68f, 0.28f, 1.00f, 0.9f);
        inOutline.effectDistance = new Vector2(1.8f, -1.8f);

        MakeTxt(inputBar.transform, "PromptCaret", ">", font, 26, FontStyle.Bold,
            new Color(0.75f, 0.35f, 1.00f, 1f), new Vector2(-444f, 0f), new Vector2(30f, 44f), TextAnchor.MiddleCenter);

        var inputText = MakeTxt(inputBar.transform, "InputText", "", font, 23, FontStyle.Bold,
            new Color(0.95f, 1.00f, 0.95f, 1f), new Vector2(14f, 0f), new Vector2(876f, 44f), TextAnchor.MiddleLeft);
        inputText.supportRichText = false;

        var placeholder = MakeTxt(inputBar.transform, "Placeholder", "Type command (e.g. openDoor();) and press Enter...", font, 20, FontStyle.Italic,
            new Color(0.55f, 0.45f, 0.72f, 0.75f), new Vector2(14f, 0f), new Vector2(876f, 44f), TextAnchor.MiddleLeft);

        _commandInput = inputBar.gameObject.AddComponent<InputField>();
        _commandInput.textComponent = inputText;
        _commandInput.placeholder = placeholder;
        _commandInput.caretColor = new Color(0.42f, 1.00f, 0.68f, 1f);
        _commandInput.caretWidth = 3;
        _commandInput.selectionColor = new Color(0.55f, 0.22f, 0.90f, 0.45f);
        _commandInput.lineType = InputField.LineType.SingleLine;

        // Run [ENTER] button next to input bar
        var runBg = MakeImg(window.transform, "RunButton", new Color(0.48f, 0.16f, 0.78f, 1f),
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(468f, -256f), new Vector2(140f, 54f));
        var runOutline = runBg.gameObject.AddComponent<Outline>();
        runOutline.effectColor = new Color(0.82f, 0.45f, 1.00f, 0.95f);
        runOutline.effectDistance = new Vector2(1.5f, -1.5f);
        var runBtn = runBg.gameObject.AddComponent<Button>();
        runBtn.onClick.AddListener(SubmitCurrentCommand);
        MakeTxt(runBg.transform, "RunLabel", "RUN [↵]", font, 19, FontStyle.Bold,
            Color.white, Vector2.zero, new Vector2(140f, 54f), TextAnchor.MiddleCenter);

        // Bottom status bar
        var statusBar = MakeImg(window.transform, "StatusBar", new Color(0.08f, 0.035f, 0.16f, 1f),
            new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 22f), new Vector2(0f, 44f));
        _statusLeftText = MakeTxt(statusBar.transform, "StatusLeft", "EXIT DOOR: LOCKED  •  LOGIC_LOCK OS v1.0", font, 15, FontStyle.Bold,
            new Color(1.00f, 0.45f, 0.45f, 1f), new Vector2(-260f, 0f), new Vector2(560f, 30f), TextAnchor.MiddleLeft);
        MakeTxt(statusBar.transform, "StatusRight", "[ENTER] RUN COMMAND  |  [ESC] EXIT", font, 15, FontStyle.Bold,
            new Color(0.92f, 0.72f, 1.00f, 1f), new Vector2(300f, 0f), new Vector2(460f, 30f), TextAnchor.MiddleRight);

        _root.SetActive(false);
    }

    private void Update()
    {
        if (!IsOpen) return;

        var kb = Keyboard.current;
        if (kb == null) return;

        if (kb.escapeKey.wasPressedThisFrame)
        {
            Close();
            return;
        }

        if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame)
        {
            SubmitCurrentCommand();
        }
    }

    private void SubmitCurrentCommand()
    {
        if (_commandInput == null) return;
        string raw = _commandInput.text;
        _commandInput.text = "";

        if (!string.IsNullOrWhiteSpace(raw))
        {
            AppendLine("> " + raw.Trim());
            var controller = ExitDoorController.EnsureInstance();
            controller.TryExecuteCommand(raw, out string response, out bool clearConsole);

            if (clearConsole)
            {
                _lines.Clear();
                RefreshOutputText();
            }
            else if (!string.IsNullOrEmpty(response))
            {
                foreach (var line in response.Split('\n'))
                    AppendLine(line);
            }
            UpdateStatusBar();
        }

        FocusInput();
    }

    private void AppendLine(string line)
    {
        _lines.Add(line);
        while (_lines.Count > MaxLines)
            _lines.RemoveAt(0);
        RefreshOutputText();
    }

    private void RefreshOutputText()
    {
        if (_outputText != null)
            _outputText.text = string.Join("\n", _lines);
    }

    private void UpdateStatusBar()
    {
        if (_statusLeftText == null) return;
        bool unlocked = ExitDoorController.IsCurrentFloorUnlocked;
        _statusLeftText.text = unlocked
            ? "EXIT DOOR: UNLOCKED  •  LOGIC_LOCK OS v1.0"
            : "EXIT DOOR: LOCKED  •  LOGIC_LOCK OS v1.0";
        _statusLeftText.color = unlocked
            ? new Color(0.32f, 1.00f, 0.58f, 1f)
            : new Color(1.00f, 0.42f, 0.42f, 1f);
    }

    private void FocusInput()
    {
        if (_commandInput == null) return;
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(_commandInput.gameObject);
        _commandInput.ActivateInputField();
        _commandInput.MoveTextEnd(false);
    }

    public void Open(string title, string outputMessage)
    {
        if (_root == null) BuildUI();
        ExitDoorController.EnsureInstance();

        IsOpen = true;
        _root.SetActive(true);

        if (_titleText != null)
            _titleText.text = string.IsNullOrEmpty(title) ? "<LOGIC> LOCK  //  CCTV TERMINAL" : title;

        _lines.Clear();
        _lines.Add("LOGIC_LOCK OS [Version 1.0]");
        _lines.Add("Connected to CCTV Security Workstation");
        _lines.Add("----------------------------------------------------");
        if (!string.IsNullOrEmpty(outputMessage))
            _lines.Add(outputMessage);
        _lines.Add(ExitDoorController.IsCurrentFloorUnlocked
            ? "[STATUS] EXIT DOOR: UNLOCKED"
            : "[STATUS] EXIT DOOR: LOCKED  —  Run openDoor(); to unlock");
        _lines.Add("");
        RefreshOutputText();
        UpdateStatusBar();

        _cachedPlayer = FindFirstObjectByType<FPPPlayerController>();
        if (_cachedPlayer != null)
            _cachedPlayer.enabled = false;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (_commandInput != null)
        {
            _commandInput.text = "";
            FocusInput();
        }
    }

    public void Close()
    {
        if (!IsOpen) return;
        IsOpen = false;
        LastClosedFrame = Time.frameCount;

        if (_commandInput != null)
            _commandInput.DeactivateInputField();
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);

        if (_root != null)
            _root.SetActive(false);

        if (_cachedPlayer == null)
            _cachedPlayer = FindFirstObjectByType<FPPPlayerController>();
        if (_cachedPlayer != null)
            _cachedPlayer.enabled = true;

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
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

    private static Text MakeTxt(Transform parent, string name, string text, Font font, int size, FontStyle style, Color col, Vector2 pos, Vector2 box, TextAnchor align)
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
