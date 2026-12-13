using UnityEngine;
using System.Collections;
using UnityEngine.SceneManagement;

public class FloorManager : MonoBehaviour
{
    public static FloorManager Instance { get; private set; }

    [Header("Floor Configs")]
    public FloorConfig[] floors;

    [Header("Transition Settings")]
    public float loadingScreenDuration = 3.0f;

    [Header("References")]
    public GameObject playerController;
    public FloorThemeApplicator themeApplicator;

    public int CurrentFloorIndex { get; private set; } = 0;
    public bool IsTransitioning { get; private set; }
    public FloorConfig CurrentConfig => floors != null && floors.Length > 0 ? floors[CurrentFloorIndex] : null;

    public event System.Action OnTransitionEnd;
    public event System.Action<int> OnFloorChanged;

    private Coroutine _transitionRoutine;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void Start()
    {
        if (floors == null || floors.Length == 0) return;
        if (themeApplicator == null)
            themeApplicator = GetComponent<FloorThemeApplicator>();
        ApplyFloorTheme(floors[0]);
        if (floors.Length > 1)
            StartCoroutine(LoadInitialFloorRoutine());
    }

    private IEnumerator LoadInitialFloorRoutine()
    {
        string sceneName = floors[0].sceneName;
        if (!string.IsNullOrEmpty(sceneName))
        {
            Scene initialScene = SceneManager.GetSceneByName(sceneName);
            if (!initialScene.isLoaded)
            {
                AsyncOperation op = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Additive);
                if (op != null)
                    yield return new WaitUntil(() => op.isDone);
                initialScene = SceneManager.GetSceneByName(sceneName);
            }
            if (initialScene.isLoaded)
                SceneManager.SetActiveScene(initialScene);
        }
        CurrentFloorIndex = 0;
        if (floors[0] != null)
        {
            PositionPlayer(floors[0]);
            ApplyFloorTheme(floors[0]);
        }
    }

    public void TransitionToFloor(int nextFloorIndex)
    {
        if (IsTransitioning) return;
        if (floors == null || floors.Length == 0) return;
        if (nextFloorIndex < 0 || nextFloorIndex >= floors.Length) return;
        if (nextFloorIndex == CurrentFloorIndex) return;
        if (_transitionRoutine != null) StopCoroutine(_transitionRoutine);
        _transitionRoutine = StartCoroutine(TransitionRoutine(nextFloorIndex));
    }

    private IEnumerator TransitionRoutine(int nextFloorIndex)
    {
        IsTransitioning = true;
        var nextConfig = floors[nextFloorIndex];
        string nextSceneName = nextConfig.sceneName;
        if (playerController != null) playerController.SetActive(false);

        // Show 3-second purple loading screen (building floors count down: 05 -> 01)
        var loadingUI = LoadingScreenUI.EnsureInstance();
        int buildingFloorNum = floors.Length - nextFloorIndex;
        string floorLabel = $"FLOOR {buildingFloorNum:D2}  •  {(string.IsNullOrEmpty(nextConfig.displayName) ? nextSceneName : nextConfig.displayName.ToUpper())}";
        yield return loadingUI.Show(floorLabel);

        float startTime = Time.unscaledTime;

        string currentSceneName = floors[CurrentFloorIndex] != null ? floors[CurrentFloorIndex].sceneName : "";
        if (!string.IsNullOrEmpty(nextSceneName))
        {
            Scene existingNext = SceneManager.GetSceneByName(nextSceneName);
            if (!existingNext.isLoaded)
            {
                AsyncOperation loadOp = SceneManager.LoadSceneAsync(nextSceneName, LoadSceneMode.Additive);
                while (loadOp != null && !loadOp.isDone)
                {
                    float elapsed = Time.unscaledTime - startTime;
                    loadingUI.SetProgress(Mathf.Min(0.85f, elapsed / Mathf.Max(0.1f, loadingScreenDuration)));
                    yield return null;
                }
            }
        }

        Scene newScene = SceneManager.GetSceneByName(nextSceneName);
        if (newScene.isLoaded)
            SceneManager.SetActiveScene(newScene);

        if (!string.IsNullOrEmpty(currentSceneName) && currentSceneName != nextSceneName)
        {
            Scene currentScene = SceneManager.GetSceneByName(currentSceneName);
            if (currentScene.isLoaded)
            {
                AsyncOperation unloadOp = SceneManager.UnloadSceneAsync(currentScene);
                while (unloadOp != null && !unloadOp.isDone)
                {
                    float elapsed = Time.unscaledTime - startTime;
                    loadingUI.SetProgress(Mathf.Min(0.95f, elapsed / Mathf.Max(0.1f, loadingScreenDuration)));
                    yield return null;
                }
            }
        }

        PositionPlayer(nextConfig);
        ApplyFloorTheme(nextConfig);
        CurrentFloorIndex = nextFloorIndex;

        // Hold remaining time up to full loadingScreenDuration (3 seconds) while smoothly filling bar to 100%
        while (Time.unscaledTime - startTime < loadingScreenDuration)
        {
            float elapsed = Time.unscaledTime - startTime;
            loadingUI.SetProgress(elapsed / Mathf.Max(0.1f, loadingScreenDuration));
            yield return null;
        }

        yield return loadingUI.Hide();

        if (playerController != null) playerController.SetActive(true);
        IsTransitioning = false;
        OnTransitionEnd?.Invoke();
        OnFloorChanged?.Invoke(nextFloorIndex);
    }

    private void PositionPlayer(FloorConfig config)
    {
        GameObject target = playerController != null
            ? playerController
            : GameObject.FindGameObjectWithTag("Player");
        if (target == null) return;
        var cc = target.GetComponent<CharacterController>();
        if (cc != null) cc.enabled = false;
        target.transform.position = config.playerSpawnPosition;
        target.transform.eulerAngles = config.playerSpawnRotation;
        if (cc != null) cc.enabled = true;
        var fpp = target.GetComponent<FPPPlayerController>();
        if (fpp != null) fpp.RefreshDoorCache();
    }

    private void ApplyFloorTheme(FloorConfig config)
    {
        if (themeApplicator != null) themeApplicator.ApplyTheme(config);
    }

    public FloorConfig GetConfig(int floorIndex)
    {
        if (floors == null || floorIndex < 0 || floorIndex >= floors.Length) return null;
        return floors[floorIndex];
    }

    public int GetCurrentFloorIndex() => CurrentFloorIndex;
}
