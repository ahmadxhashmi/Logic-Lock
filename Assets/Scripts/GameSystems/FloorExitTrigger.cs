using UnityEngine;
using UnityEngine.SceneManagement;

public class FloorExitTrigger : MonoBehaviour
{
    public int targetFloorIndex = -1;
    public float interactionRange = 4f;
    public string exitPrompt = "Press E to exit";

    private bool triggered = false;
    private GameObject player;

    private void Update()
    {
        if (triggered) return;
        if (targetFloorIndex < 0) return;
        if (TerminalUI.IsOpen) return;

        if (player == null)
            player = GameObject.FindGameObjectWithTag("Player");

        if (player == null) return;

        float dist = Vector3.Distance(player.transform.position, transform.position);

        var kb = UnityEngine.InputSystem.Keyboard.current;
        if (kb != null && kb.eKey.wasPressedThisFrame)
        {
            if (dist <= interactionRange)
            {
                if (!ExitDoorController.IsCurrentFloorUnlocked)
                {
                    Debug.Log($"[FloorExitTrigger] Exit door is LOCKED on {gameObject.name}. Run openDoor(); on CCTV PC first.");
                    InteractionHUD.EnsureInstance().ShowNotice("EXIT DOOR LOCKED — Run openDoor(); on CCTV PC", new Color(1.0f, 0.25f, 0.32f, 0.95f), 2.5f);
                    return;
                }

                Debug.Log($"[FloorExitTrigger] E pressed on {gameObject.name}! Unlocking transition to target={targetFloorIndex}");
                triggered = true;
                if (FloorManager.Instance != null)
                {
                    FloorManager.Instance.TransitionToFloor(targetFloorIndex);
                }
                else
                {
                    ApplyTheme(targetFloorIndex);
                    SceneManager.LoadScene(GetSceneName(targetFloorIndex), LoadSceneMode.Single);
                }
            }
        }
    }

    private void ApplyTheme(int floorIndex)
    {
        if (floorIndex == 0) { RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared; RenderSettings.fogColor = new Color(0.08f,0.05f,0.02f); RenderSettings.fogDensity = 0.035f; RenderSettings.ambientSkyColor = new Color(0.24f,0.15f,0.06f); }
        if (floorIndex == 1) { RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared; RenderSettings.fogColor = new Color(0.02f,0.05f,0.15f); RenderSettings.fogDensity = 0.045f; RenderSettings.ambientSkyColor = new Color(0.06f,0.15f,0.45f); }
        if (floorIndex == 2) { RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared; RenderSettings.fogColor = new Color(0.01f,0.08f,0.02f); RenderSettings.fogDensity = 0.045f; RenderSettings.ambientSkyColor = new Color(0.03f,0.24f,0.06f); }
        if (floorIndex == 3) { RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared; RenderSettings.fogColor = new Color(0.08f,0.01f,0.01f); RenderSettings.fogDensity = 0.04f; RenderSettings.ambientSkyColor = new Color(0.24f,0.03f,0.03f); }
        if (floorIndex == 4) { RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared; RenderSettings.fogColor = new Color(0.04f,0.01f,0.1f); RenderSettings.fogDensity = 0.045f; RenderSettings.ambientSkyColor = new Color(0.12f,0.03f,0.3f); }
        if (floorIndex == 5) { RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared; RenderSettings.fogColor = new Color(0.08f,0.05f,0.01f); RenderSettings.fogDensity = 0.04f; RenderSettings.ambientSkyColor = new Color(0.24f,0.15f,0.03f); }
    }

    private string GetSceneName(int index)
    {
        switch (index) { case 0: return "Floor1_Reception"; case 1: return "Floor2_IT"; case 2: return "Floor3_SoftwareDev"; case 3: return "Floor4_Cybersecurity"; case 4: return "Floor5_RnD"; default: return ""; }
    }
}
