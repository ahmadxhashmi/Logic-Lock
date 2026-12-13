using UnityEngine;
using UnityEngine.SceneManagement;
public class ExitDoorController : MonoBehaviour
{
    public static ExitDoorController Instance { get; private set; }
    public static bool IsCurrentFloorUnlocked => Instance != null && Instance.IsDoorUnlocked;

    public bool IsDoorUnlocked { get; private set; }
    public string requiredCommand = "openDoor();";

    public event System.Action<bool> OnDoorStateChanged;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoCreate()
    {
        EnsureInstance();
    }

    public static ExitDoorController EnsureInstance()
    {
        if (Instance != null) return Instance;
        var go = new GameObject("ExitDoorController");
        DontDestroyOnLoad(go);
        Instance = go.AddComponent<ExitDoorController>();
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
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // Lock the exit door again for each newly loaded floor
        LockDoor();
    }

    public void LockDoor()
    {
        IsDoorUnlocked = false;
        OnDoorStateChanged?.Invoke(false);
    }

    public void UnlockDoor()
    {
        IsDoorUnlocked = true;
        OnDoorStateChanged?.Invoke(true);
    }

    /// <summary>
    /// Evaluates a command typed in the PC Terminal and returns terminal output feedback.
    /// </summary>
    public bool TryExecuteCommand(string rawInput, out string response, out bool clearConsole)
    {
        clearConsole = false;
        string cmd = (rawInput ?? "").Trim();

        if (string.IsNullOrEmpty(cmd))
        {
            response = "";
            return false;
        }

        if (cmd.Equals("clear", System.StringComparison.OrdinalIgnoreCase))
        {
            clearConsole = true;
            response = "";
            return true;
        }

        if (cmd.Equals("help", System.StringComparison.OrdinalIgnoreCase))
        {
            response =
                "Available commands:\n" +
                "  openDoor();  - Unlock this floor's Exit Door\n" +
                "  status       - Check current Exit Door lock state\n" +
                "  clear        - Clear terminal output";
            return true;
        }

        if (cmd.Equals("status", System.StringComparison.OrdinalIgnoreCase))
        {
            response = IsDoorUnlocked
                ? "[STATUS] EXIT DOOR: UNLOCKED (Ready for floor transition)"
                : "[STATUS] EXIT DOOR: LOCKED (Run openDoor(); to unlock)";
            return true;
        }

        // Exact command check: openDoor();
        if (cmd == requiredCommand)
        {
            if (IsDoorUnlocked)
            {
                response = "[INFO] Exit Door is already UNLOCKED. Proceed to the Exit Door.";
                return true;
            }
            UnlockDoor();
            response = "[ACCESS GRANTED] Exit Door UNLOCKED!\nProceed to the Red Exit Door and press E.";
            return true;
        }

        // Helpful syntax hints for common mistakes
        if (cmd.Equals("openDoor()", System.StringComparison.OrdinalIgnoreCase))
        {
            response = "[SYNTAX ERROR] Missing semicolon ';'. Expected: openDoor();";
            return false;
        }
        if (cmd.Equals("openDoor", System.StringComparison.OrdinalIgnoreCase))
        {
            response = "[SYNTAX ERROR] Missing parentheses and semicolon. Expected: openDoor();";
            return false;
        }
        if (cmd.Equals("opendoor();", System.StringComparison.OrdinalIgnoreCase))
        {
            response = "[SYNTAX ERROR] Case mismatch (camelCase required). Expected: openDoor();";
            return false;
        }

        response = $"[ERROR] Unknown command '{cmd}'. Type 'help' for valid commands.";
        return false;
    }
}
