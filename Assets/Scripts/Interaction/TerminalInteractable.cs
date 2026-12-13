using UnityEngine;
using UnityEngine.InputSystem;

public class TerminalInteractable : MonoBehaviour
{
    [Header("Interaction")]
    public string displayName = "CCTV PC";
    public float interactionRange = 1.9f;
    [Range(0f, 1f)] public float lookDotThreshold = 0.55f;

    [Header("Terminal Content")]
    public string terminalTitle = "<LOGIC> LOCK  //  CCTV TERMINAL";
    [TextArea(2, 6)]
    public string terminalOutput = "Hello World";

    private Transform _player;

    public bool IsPlayerInRange()
    {
        if (_player == null)
        {
            var p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) _player = p.transform;
        }
        if (_player == null) return false;

        Vector3 toTerminal = transform.position - _player.position;
        if (toTerminal.magnitude > interactionRange) return false;

        // Also require the player camera to be looking generally toward the PC
        var cam = Camera.main;
        if (cam != null)
        {
            Vector3 dir = (transform.position - cam.transform.position).normalized;
            if (Vector3.Dot(cam.transform.forward, dir) < lookDotThreshold)
                return false;
        }
        return true;
    }

    private void Update()
    {
        if (TerminalUI.IsOpen || Time.frameCount <= TerminalUI.LastClosedFrame + 1) return;
        if (FloorManager.Instance != null && FloorManager.Instance.IsTransitioning) return;

        // Don't trigger while Main Menu is open
        var fpp = FindFirstObjectByType<FPPPlayerController>();
        if (fpp == null || !fpp.enabled) return;

        if (!IsPlayerInRange()) return;

        var kb = Keyboard.current;
        if (kb != null && kb.eKey.wasPressedThisFrame)
        {
            TerminalUI.EnsureInstance().Open(terminalTitle, terminalOutput);
        }
    }
}
