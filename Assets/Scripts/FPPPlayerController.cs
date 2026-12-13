using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class FPPPlayerController : MonoBehaviour
{
    [Header("Movement")]
    public float walkSpeed = 3.0f;
    public float sprintSpeed = 5.2f;
    public float jumpHeight = 1.4f;
    public float gravity = -18.0f;

    [Header("Mouse Look")]
    public Transform playerCamera;
    public float mouseSensitivity = 0.15f;
    public float maxLookAngle = 85f;

    [Header("Door Exploration")]
    public float doorOpenDistance = 3.5f;

    private CharacterController _cc;
    private float _verticalVelocity;
    private float _pitch;
    private bool _cursorLocked = true;

    private readonly string[] _doorNames = { "AutoDoor_Floor0", "AutoDoor_Floor1", "AutoDoor_Floor2" };
    private Transform[] _doors;
    private bool[] _doorOpen;

    [Header("Breathing & Immersion")]
    public float breatheAmplitude = 0.008f;
    public float breatheFrequency = 0.8f;

    [Header("Head Bob")]
    public float bobAmount = 0.02f;
    public float bobSwayAmount = 0.008f;
    public float bobWalkSpeed = 1.6f;
    public float bobRunSpeed = 2.4f;

    private Vector3 _cameraBaseLocalPos;
    private float _bobTimer;
    private float _currentSpeed;
    private float _speedVelocity;

    private void Awake()
    {
        _cc = GetComponent<CharacterController>();
        if (playerCamera == null && Camera.main != null)
            playerCamera = Camera.main.transform;

        _doors = new Transform[_doorNames.Length];
        _doorOpen = new bool[_doorNames.Length];
        for (int i = 0; i < _doorNames.Length; i++)
        {
            var go = GameObject.Find(_doorNames[i]);
            if (go != null) _doors[i] = go.transform;
        }
    }

    private void Start()
    {
        LockCursor(true);
        if (playerCamera != null)
            _cameraBaseLocalPos = playerCamera.localPosition;
        _currentSpeed = walkSpeed;
    }

    private void Update()
    {
        var kb = Keyboard.current;
        var mouse = Mouse.current;
        if (kb == null || mouse == null) return;

        if (TerminalUI.IsOpen || Time.frameCount <= TerminalUI.LastClosedFrame + 1) return;

        if (kb.escapeKey.wasPressedThisFrame)
            LockCursor(false);
        else if (mouse.leftButton.wasPressedThisFrame && !_cursorLocked)
            LockCursor(true);

        if (_cursorLocked)
            HandleLook(mouse);

        HandleMovement(kb);
        HandleAutoDoors(kb);
    }

    private void HandleLook(Mouse mouse)
    {
        Vector2 delta = mouse.delta.ReadValue() * mouseSensitivity;
        transform.Rotate(Vector3.up * delta.x);

        _pitch = Mathf.Clamp(_pitch - delta.y, -maxLookAngle, maxLookAngle);
        if (playerCamera != null)
            playerCamera.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
    }

    private void HandleMovement(Keyboard kb)
    {
        float x = 0f, z = 0f;
        if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) x -= 1f;
        if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) x += 1f;
        if (kb.sKey.isPressed || kb.downArrowKey.isPressed) z -= 1f;
        if (kb.wKey.isPressed || kb.upArrowKey.isPressed) z += 1f;
        bool hasInput = x != 0f || z != 0f;

        Vector3 move = (transform.right * x + transform.forward * z).normalized;
        float targetSpeed = (hasInput && kb.leftShiftKey.isPressed) ? sprintSpeed : walkSpeed;
        float accel = hasInput ? 0.15f : 0.1f;
        _currentSpeed = Mathf.SmoothDamp(_currentSpeed, targetSpeed, ref _speedVelocity, accel);

        if (_cc.isGrounded && _verticalVelocity < 0f)
            _verticalVelocity = -2f;

        if (_cc.isGrounded && kb.spaceKey.wasPressedThisFrame)
            _verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);

        _verticalVelocity += gravity * Time.deltaTime;

        Vector3 velocity = move * _currentSpeed + Vector3.up * _verticalVelocity;
        _cc.Move(velocity * Time.deltaTime);

        // Camera effects
        if (hasInput && _cc.isGrounded)
        {
            ApplyHeadBob();
        }
        else
        {
            ApplyBreathing();
        }
    }

    private void HandleAutoDoors(Keyboard kb)
    {
        for (int i = 0; i < _doors.Length; i++)
        {
            var door = _doors[i];
            if (door == null) continue;

            float dist = Vector3.Distance(transform.position, door.position);
            // Auto-open when nearby (or toggle with E) so player can freely explore all floors
            bool shouldOpen = dist <= doorOpenDistance;
            if (kb.eKey.wasPressedThisFrame && dist <= doorOpenDistance + 1.5f)
                _doorOpen[i] = !_doorOpen[i];
            else
                _doorOpen[i] = shouldOpen;

            var left = door.Find("LeftLeaf");
            var right = door.Find("RightLeaf");
            float targetOffset = _doorOpen[i] ? 1.15f : 0f;

            if (left != null)
                left.localPosition = Vector3.Lerp(left.localPosition, new Vector3(-targetOffset, 0f, 0f), Time.deltaTime * 6f);
            if (right != null)
                right.localPosition = Vector3.Lerp(right.localPosition, new Vector3(targetOffset, 0f, 0f), Time.deltaTime * 6f);
        }
    }

    
    /// <summary>
    /// Re-scans the scene for door objects matching the name prefix.
    /// Call this after a floor transition so the controller picks up new doors.
    /// </summary>
    public void RefreshDoorCache()
    {
        _doors = new Transform[_doorNames.Length];
        _doorOpen = new bool[_doorNames.Length];
        for (int i = 0; i < _doorNames.Length; i++)
        {
            var go = GameObject.Find(_doorNames[i]);
            if (go != null) _doors[i] = go.transform;
        }
    }


    private void ApplyBreathing()
    {
        if (playerCamera == null) return;
        float breathe = Mathf.Sin(Time.time * breatheFrequency * 2f * Mathf.PI) * breatheAmplitude;
        Vector3 targetPos = _cameraBaseLocalPos;
        targetPos.y += breathe;
        playerCamera.localPosition = Vector3.Lerp(playerCamera.localPosition, targetPos, Time.deltaTime * 8f);
    }

    private void ApplyHeadBob()
    {
        if (playerCamera == null) return;
        float bobSpeed = _currentSpeed > walkSpeed * 1.15f ? bobRunSpeed : bobWalkSpeed;
        _bobTimer += Time.deltaTime * bobSpeed;

        // Continuous sine/cosine waves (no modulo discontinuity) + smooth lerp to prevent any camera vibration
        float yOffset = Mathf.Sin(_bobTimer * Mathf.PI * 2f) * bobAmount;
        float xOffset = Mathf.Cos(_bobTimer * Mathf.PI) * bobSwayAmount;

        Vector3 targetPos = _cameraBaseLocalPos;
        targetPos.y += yOffset;
        targetPos.x += xOffset;
        playerCamera.localPosition = Vector3.Lerp(playerCamera.localPosition, targetPos, Time.deltaTime * 10f);
    }

    private void LockCursor(bool locked)
    {
        _cursorLocked = locked;
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }
}
