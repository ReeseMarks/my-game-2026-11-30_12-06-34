using UnityEngine;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem;
#endif

/// <summary>
/// First-person player controller handling WASD movement, gravity,
/// clamped mouse look, cursor lock state management, and footstep audio.
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [Header("Movement")]
    [Tooltip("Base horizontal movement speed in meters per second before upgrades.")]
    [SerializeField] private float baseMoveSpeed = 5f;

    [Tooltip("Downward gravitational acceleration applied when airborne.")]
    [SerializeField] private float gravity = -20f;

    [Header("Mouse Look")]
    [Tooltip("Multiplier applied to raw Mouse X and Mouse Y input.")]
    [SerializeField] private float mouseSensitivity = 2f;

    [Tooltip("Child transform holding the player camera, rotated vertically for pitch look.")]
    [SerializeField] private Transform cameraHolder;

    [Header("Footsteps")]
    [Tooltip("Time interval in seconds between footstep sounds while moving on the ground.")]
    [SerializeField] private float footstepInterval = 0.4f;

    [Tooltip("Pool of footstep audio clips played at random while walking.")]
    [SerializeField] private AudioClip[] footstepClips;

    [Header("Ambient Glow")]
    [Tooltip("Creates a subtle point light around the player so they can still barely see nearby walls when the flashlight dies.")]
    [SerializeField] private bool enableAmbientGlow = true;

    [SerializeField] private float glowRange = 2.5f;
    [SerializeField] private float glowIntensity = 0.25f;
    [SerializeField] private Color glowColor = new Color(0.6f, 0.7f, 0.85f);

    private CharacterController _characterController;
    private AudioSource _audioSource;
    private float _moveSpeed;
    private float _verticalVelocity;
    private float _xRotation;
    private float _footstepTimer;

    /// <summary>
    /// Gets the player's current world-space position for distance tracking.
    /// </summary>
    public Vector3 Position => transform.position;

    private void Start()
    {
        _characterController = GetComponent<CharacterController>();
        _audioSource = GetComponent<AudioSource>();
        if (_audioSource == null)
        {
            _audioSource = gameObject.AddComponent<AudioSource>();
            _audioSource.playOnAwake = false;
        }

        _footstepTimer = footstepInterval;
        ApplyUpgrades();
        SetupAmbientGlow();

        if (MazeGenerator.Instance != null)
        {
            MazeGenerator.Instance.OnMazeGenerated += HandleMazeGenerated;
        }
    }

    private void SetupAmbientGlow()
    {
        if (!enableAmbientGlow)
        {
            return;
        }

        GameObject glowObj = new GameObject("PlayerAmbientGlow");
        glowObj.transform.SetParent(transform, false);
        glowObj.transform.localPosition = new Vector3(0f, 0.4f, 0f);

        Light glowLight = glowObj.AddComponent<Light>();
        glowLight.type = LightType.Point;
        glowLight.range = glowRange;
        glowLight.intensity = glowIntensity;
        glowLight.color = glowColor;
        glowLight.shadows = LightShadows.None;
    }

    private void OnDestroy()
    {
        if (MazeGenerator.Instance != null)
        {
            MazeGenerator.Instance.OnMazeGenerated -= HandleMazeGenerated;
        }
    }

    /// <summary>
    /// Teleports the player to the generated maze's spawn cell and refreshes speed upgrades.
    /// </summary>
    private void HandleMazeGenerated()
    {
        ApplyUpgrades();

        if (MazeGenerator.Instance == null)
        {
            return;
        }

        Vector3 spawnPos = MazeGenerator.Instance.GetSpawnPosition() + Vector3.up * 1f;
        if (_characterController != null)
        {
            _characterController.enabled = false;
            transform.position = spawnPos;
            _characterController.enabled = true;
        }
        else
        {
            transform.position = spawnPos;
        }

        _verticalVelocity = 0f;
    }

    private void Update()
    {
        bool isPlaying = GameManager.Instance != null && GameManager.Instance.CurrentState == GameState.Playing;
        UpdateCursorState(isPlaying);

        if (!isPlaying)
        {
            return;
        }

        HandleMouseLook();
        HandleMovement();
    }

    /// <summary>
    /// Recomputes effective movement speed by combining <see cref="baseMoveSpeed"/>
    /// with any "move_speed" upgrade registered in <see cref="UpgradeManager"/>.
    /// </summary>
    public void ApplyUpgrades()
    {
        float speedBonus = UpgradeManager.Instance != null
            ? UpgradeManager.Instance.GetUpgradeValue("move_speed", 0f)
            : 0f;

        _moveSpeed = Mathf.Max(0.5f, baseMoveSpeed + speedBonus);
    }

    /// <summary>
    /// Reads mouse axes, rotates the player horizontally around Y, and pitches
    /// <see cref="cameraHolder"/> around X clamped between -89 and 89 degrees.
    /// </summary>
    private void HandleMouseLook()
    {
        Vector2 lookDelta = ReadMouseDelta();
        float mouseX = lookDelta.x * mouseSensitivity;
        float mouseY = lookDelta.y * mouseSensitivity;

        _xRotation -= mouseY;
        _xRotation = Mathf.Clamp(_xRotation, -89f, 89f);

        if (cameraHolder != null)
        {
            cameraHolder.localRotation = Quaternion.Euler(_xRotation, 0f, 0f);
        }

        transform.Rotate(Vector3.up * mouseX);
    }

    /// <summary>
    /// Applies WASD movement relative to player orientation, accumulates gravity,
    /// moves the <see cref="CharacterController"/>, and updates footstep audio.
    /// </summary>
    private void HandleMovement()
    {
        Vector2 moveInput = ReadMoveInput();
        float horizontal = moveInput.x;
        float vertical = moveInput.y;

        Vector3 moveDirection = transform.right * horizontal + transform.forward * vertical;
        if (moveDirection.sqrMagnitude > 1f)
        {
            moveDirection.Normalize();
        }

        if (_characterController.isGrounded && _verticalVelocity < 0f)
        {
            _verticalVelocity = -2f;
        }
        else
        {
            _verticalVelocity += gravity * Time.deltaTime;
        }

        Vector3 velocity = moveDirection * _moveSpeed;
        velocity.y = _verticalVelocity;
        _characterController.Move(velocity * Time.deltaTime);

        float inputMagnitude = new Vector2(horizontal, vertical).magnitude;
        HandleFootsteps(inputMagnitude);
    }

    /// <summary>
    /// Counts down the footstep timer while grounded and moving, playing a random
    /// clip from <see cref="footstepClips"/> whenever the timer reaches zero.
    /// </summary>
    /// <param name="inputMagnitude">Magnitude of the horizontal/vertical movement input vector.</param>
    private void HandleFootsteps(float inputMagnitude)
    {
        if (_characterController.isGrounded && inputMagnitude > 0.1f)
        {
            _footstepTimer -= Time.deltaTime;
            if (_footstepTimer <= 0f)
            {
                PlayRandomFootstep();
                _footstepTimer = footstepInterval;
            }
        }
        else
        {
            _footstepTimer = footstepInterval;
        }
    }

    /// <summary>
    /// Plays a randomly selected clip from <see cref="footstepClips"/> via the local <see cref="AudioSource"/>.
    /// </summary>
    private void PlayRandomFootstep()
    {
        if (_audioSource == null || footstepClips == null || footstepClips.Length == 0)
        {
            return;
        }

        AudioClip clip = footstepClips[Random.Range(0, footstepClips.Length)];
        if (clip != null)
        {
            _audioSource.PlayOneShot(clip);
        }
    }

    /// <summary>
    /// Synchronizes cursor lock and visibility state when transitioning into or out of gameplay.
    /// </summary>
    /// <param name="shouldLock">True to lock and hide the cursor; false to unlock and show it.</param>
    private void UpdateCursorState(bool shouldLock)
    {
        CursorLockMode targetMode = shouldLock ? CursorLockMode.Locked : CursorLockMode.None;
        if (Cursor.lockState != targetMode || Cursor.visible == shouldLock)
        {
            SetCursorLocked(shouldLock);
        }
    }

    private static Vector2 ReadMouseDelta()
    {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        if (Mouse.current == null)
        {
            return Vector2.zero;
        }

        // Scale pixel delta to match legacy Input.GetAxis("Mouse X/Y") feel.
        return Mouse.current.delta.ReadValue() * 0.1f;
#else
        return new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y"));
#endif
    }

    private static Vector2 ReadMoveInput()
    {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        if (Keyboard.current == null)
        {
            return Vector2.zero;
        }

        float horizontal = 0f;
        if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) horizontal += 1f;
        if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) horizontal -= 1f;

        float vertical = 0f;
        if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed) vertical += 1f;
        if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed) vertical -= 1f;

        return new Vector2(horizontal, vertical);
#else
        return new Vector2(Input.GetAxis("Horizontal"), Input.GetAxis("Vertical"));
#endif
    }

    /// <summary>
    /// Applies the specified cursor lock and visibility settings.
    /// </summary>
    /// <param name="locked">True to lock and hide the cursor; false to free and show it.</param>
    private static void SetCursorLocked(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }
}
