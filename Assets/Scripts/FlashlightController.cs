using System;
using System.Collections;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Controls the player's flashlight light component, battery consumption,
/// upgrade integration, toggle audio feedback, and low-battery flickering.
/// </summary>
[RequireComponent(typeof(Light))]
public class FlashlightController : MonoBehaviour
{
    [Header("Battery")]
    [Tooltip("Base maximum battery capacity before applying flashlight_battery upgrades.")]
    [SerializeField] private float baseBatteryMax = 100f;

    [Tooltip("Battery units drained per second while the flashlight is turned on.")]
    [SerializeField] private float baseDrainRate = 2f;

    [Header("Light Settings")]
    [Tooltip("Base light range before applying flashlight_range upgrades.")]
    [SerializeField] private float baseRange = 22f;

    [Tooltip("Standard light intensity when battery is above the flicker threshold.")]
    [SerializeField] private float baseIntensity = 5f;

    [Tooltip("Reduced light intensity used when battery drops below the flicker threshold.")]
    [SerializeField] private float dimIntensity = 1.2f;

    [Header("Controls")]
    [Tooltip("Key used to toggle the flashlight on and off.")]
    [SerializeField] private KeyCode toggleKey = KeyCode.F;

    [Header("Flicker")]
    [Tooltip("Battery percentage (0-100) below which the flashlight dims and begins flickering.")]
    [SerializeField] private float flickerThreshold = 20f;

    [Tooltip("Minimum delay in seconds between flicker toggles.")]
    [SerializeField] private float flickerMinInterval = 0.05f;

    [Tooltip("Maximum delay in seconds between flicker toggles.")]
    [SerializeField] private float flickerMaxInterval = 0.3f;

    [Header("Audio")]
    [Tooltip("Optional custom toggle SFX clip. If unassigned, AudioManager's configured flashlight toggle SFX is used.")]
    [SerializeField] private AudioClip toggleClip;

    private Light _light;
    private float _currentBattery;
    private float _maxBattery;
    private float _drainRate;
    private bool _isOn = true;
    private Coroutine _flickerCoroutine;

    /// <summary>
    /// Invoked whenever the flashlight battery level changes, passing (currentBattery, maxBattery).
    /// </summary>
    public event Action<float, float> OnBatteryChanged;

    /// <summary>
    /// Gets the normalized battery level in the range [0, 1].
    /// </summary>
    public float BatteryPercent => _maxBattery > 0f ? _currentBattery / _maxBattery : 0f;

    /// <summary>
    /// Gets whether the flashlight is currently switched on.
    /// </summary>
    public bool IsOn => _isOn;

    private void Start()
    {
        _light = GetComponent<Light>();
        ApplyUpgrades();
        ResetBattery();

        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnRunStarted += ResetBattery;
        }
    }

    private void OnDestroy()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnRunStarted -= ResetBattery;
        }
    }

    private void OnDisable()
    {
        StopFlicker();
    }

    private void Update()
    {
        if (GameManager.Instance == null || GameManager.Instance.CurrentState != GameState.Playing)
        {
            return;
        }

        if (WasToggleKeyPressedThisFrame())
        {
            ToggleFlashlight();
        }

        if (!_isOn)
        {
            return;
        }

        _currentBattery = Mathf.Max(0f, _currentBattery - _drainRate * Time.deltaTime);
        OnBatteryChanged?.Invoke(_currentBattery, _maxBattery);

        if (_currentBattery <= 0f)
        {
            ForceTurnOff();
            return;
        }

        if (IsBatteryLow())
        {
            _light.intensity = dimIntensity;
            if (_flickerCoroutine == null)
            {
                _flickerCoroutine = StartCoroutine(FlickerRoutine());
            }
        }
        else
        {
            _light.intensity = baseIntensity;
            StopFlicker();
        }
    }

    /// <summary>
    /// Refills battery to maximum, stops any active flicker, and turns the flashlight on.
    /// </summary>
    public void ResetBattery()
    {
        StopFlicker();
        ApplyUpgrades();

        _currentBattery = _maxBattery;
        _isOn = true;

        if (_light != null)
        {
            _light.intensity = baseIntensity;
            _light.enabled = true;
        }

        OnBatteryChanged?.Invoke(_currentBattery, _maxBattery);
    }

    /// <summary>
    /// Restores the specified amount of battery charge, clamped to <see cref="_maxBattery"/>.
    /// </summary>
    /// <param name="amount">Battery units to restore.</param>
    public void RestoreBattery(float amount)
    {
        if (amount <= 0f)
        {
            return;
        }

        _currentBattery = Mathf.Clamp(_currentBattery + amount, 0f, _maxBattery);

        if (_isOn && _light != null)
        {
            if (IsBatteryLow())
            {
                _light.intensity = dimIntensity;
            }
            else
            {
                StopFlicker();
                _light.intensity = baseIntensity;
                _light.enabled = true;
            }
        }

        OnBatteryChanged?.Invoke(_currentBattery, _maxBattery);
    }

    /// <summary>
    /// Applies battery capacity and range upgrades from <see cref="UpgradeManager"/>.
    /// </summary>
    private void ApplyUpgrades()
    {
        float batteryBonus = UpgradeManager.Instance != null
            ? UpgradeManager.Instance.GetUpgradeValue("flashlight_battery", 0f)
            : 0f;

        float rangeBonus = UpgradeManager.Instance != null
            ? UpgradeManager.Instance.GetUpgradeValue("flashlight_range", 0f)
            : 0f;

        _maxBattery = Mathf.Max(1f, baseBatteryMax + batteryBonus);
        _drainRate = Mathf.Max(0f, baseDrainRate);

        if (_light != null)
        {
            _light.range = Mathf.Max(1f, baseRange + rangeBonus);
        }
    }

    /// <summary>
    /// Toggles the flashlight state if battery remains, updating light visibility and playing toggle SFX.
    /// </summary>
    private void ToggleFlashlight()
    {
        if (!_isOn && _currentBattery <= 0f)
        {
            return;
        }

        _isOn = !_isOn;
        PlayToggleSound();

        if (_isOn)
        {
            _light.intensity = IsBatteryLow() ? dimIntensity : baseIntensity;
            _light.enabled = true;

            if (IsBatteryLow() && _flickerCoroutine == null)
            {
                _flickerCoroutine = StartCoroutine(FlickerRoutine());
            }
        }
        else
        {
            StopFlicker();
            _light.enabled = false;
        }
    }

    /// <summary>
    /// Immediately switches the flashlight off when the battery is completely depleted.
    /// </summary>
    private void ForceTurnOff()
    {
        _isOn = false;
        StopFlicker();

        if (_light != null)
        {
            _light.enabled = false;
        }
    }

    /// <summary>
    /// Plays the flashlight toggle sound effect via <see cref="AudioManager"/> when available.
    /// </summary>
    private void PlayToggleSound()
    {
        if (AudioManager.Instance == null)
        {
            return;
        }

        if (toggleClip != null)
        {
            AudioManager.Instance.PlaySFX(toggleClip);
        }
        else
        {
            AudioManager.Instance.PlayFlashlightToggle();
        }
    }

    /// <summary>
    /// Returns true when the battery percentage is strictly below <see cref="flickerThreshold"/>.
    /// </summary>
    private bool IsBatteryLow()
    {
        return (BatteryPercent * 100f) < flickerThreshold;
    }

    /// <summary>
    /// Stops the active flicker coroutine if one is running.
    /// </summary>
    private void StopFlicker()
    {
        if (_flickerCoroutine != null)
        {
            StopCoroutine(_flickerCoroutine);
            _flickerCoroutine = null;
        }
    }

    private bool WasToggleKeyPressedThisFrame()
    {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        if (Keyboard.current == null)
        {
            return false;
        }

        if (Enum.TryParse(toggleKey.ToString(), true, out Key key) && key != Key.None)
        {
            return Keyboard.current[key].wasPressedThisFrame;
        }

        return Keyboard.current.fKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(toggleKey);
#endif
    }

    /// <summary>
    /// Randomly toggles the light component on and off while battery remains low and switched on.
    /// </summary>
    private IEnumerator FlickerRoutine()
    {
        float minWait = Mathf.Max(0.01f, Mathf.Min(flickerMinInterval, flickerMaxInterval));
        float maxWait = Mathf.Max(minWait, flickerMaxInterval);

        while (_isOn && _currentBattery > 0f && IsBatteryLow())
        {
            if (GameManager.Instance != null && GameManager.Instance.CurrentState == GameState.Playing)
            {
                _light.enabled = !_light.enabled;
                yield return new WaitForSeconds(UnityEngine.Random.Range(minWait, maxWait));
            }
            else
            {
                yield return null;
            }
        }

        _flickerCoroutine = null;

        if (_light != null && _isOn && _currentBattery > 0f)
        {
            _light.enabled = true;
        }
    }
}
