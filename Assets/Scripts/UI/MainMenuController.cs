using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class MainMenuController : MonoBehaviour
{
    [Header("Root Panels")]
    public CanvasGroup menuCanvasGroup;
    public GameObject menuRoot;
    public GameObject inGameHUD;

    [Header("HUD Elements")]
    public Text hudFloorText;
    public Text hudDeptText;

    [Header("Main Buttons")]
    public Button playButton;
    public Button quitButton;

    [Header("Animation")]
    public float fadeOutDuration = 0.35f;

    private FPPPlayerController _playerController;
    private bool _isStarting;

    private static readonly string[] FloorTitles = {
        "FLOOR 05", "FLOOR 04", "FLOOR 03", "FLOOR 02", "FLOOR 01"
    };
    private static readonly string[] FloorDepts = {
        "RECEPTION", "IT DEPARTMENT", "SOFTWARE DEV", "CYBERSECURITY", "R&D LAB"
    };

    private void Start()
    {
        var playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
            _playerController = playerObj.GetComponent<FPPPlayerController>();

        if (playButton != null) playButton.onClick.AddListener(OnPlayClicked);
        if (quitButton != null) quitButton.onClick.AddListener(OnQuitClicked);

        if (FloorManager.Instance != null)
            FloorManager.Instance.OnFloorChanged += UpdateHUD;

        UpdateHUD(0);
        ShowMenu();
    }

    private void OnDestroy()
    {
        if (FloorManager.Instance != null)
            FloorManager.Instance.OnFloorChanged -= UpdateHUD;
    }

    public void ShowMenu()
    {
        _isStarting = false;
        if (menuRoot != null) menuRoot.SetActive(true);
        if (inGameHUD != null) inGameHUD.SetActive(false);

        if (menuCanvasGroup != null)
        {
            menuCanvasGroup.alpha = 1f;
            menuCanvasGroup.interactable = true;
            menuCanvasGroup.blocksRaycasts = true;
        }
        if (_playerController != null)
            _playerController.enabled = false;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void OnPlayClicked()
    {
        if (_isStarting) return;
        _isStarting = true;
        StartCoroutine(FadeOutAndPlay());
    }

    private IEnumerator FadeOutAndPlay()
    {
        if (menuCanvasGroup != null)
        {
            menuCanvasGroup.interactable = false;
            float t = 0f;
            while (t < fadeOutDuration)
            {
                t += Time.unscaledDeltaTime;
                menuCanvasGroup.alpha = Mathf.Lerp(1f, 0f, t / fadeOutDuration);
                yield return null;
            }
            menuCanvasGroup.alpha = 0f;
            menuCanvasGroup.blocksRaycasts = false;
        }

        if (menuRoot != null) menuRoot.SetActive(false);
        if (inGameHUD != null) inGameHUD.SetActive(true);

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        if (_playerController != null)
            _playerController.enabled = true;
    }

    public void UpdateHUD(int floorIndex)
    {
        if (floorIndex < 0 || floorIndex >= FloorTitles.Length) return;
        if (hudFloorText != null) hudFloorText.text = FloorTitles[floorIndex];
        if (hudDeptText != null) hudDeptText.text = FloorDepts[floorIndex];
    }

    public void OnQuitClicked()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}

public class MenuButtonFX : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public float hoverScale = 1.06f;
    public float lerpSpeed = 14f;
    public Image glowTarget;
    public float normalGlowAlpha = 0.20f;
    public float hoverGlowAlpha = 0.65f;

    private Vector3 _targetScale = Vector3.one;
    private float _targetGlow;

    private void Start()
    {
        _targetGlow = normalGlowAlpha;
    }

    private void Update()
    {
        transform.localScale = Vector3.Lerp(transform.localScale, _targetScale, Time.unscaledDeltaTime * lerpSpeed);
        if (glowTarget != null)
        {
            Color c = glowTarget.color;
            c.a = Mathf.Lerp(c.a, _targetGlow, Time.unscaledDeltaTime * lerpSpeed);
            glowTarget.color = c;
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        _targetScale = Vector3.one * hoverScale;
        _targetGlow = hoverGlowAlpha;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        _targetScale = Vector3.one;
        _targetGlow = normalGlowAlpha;
    }
}
