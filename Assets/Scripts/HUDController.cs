using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Controls the in-game HUD elements including health bar, flashlight battery bar,
/// current run coin counter, survival timer, and full-screen damage flash overlay.
/// </summary>
public class HUDController : MonoBehaviour
{
    [Header("Health")]
    [SerializeField] private Image healthBarFill;
    [SerializeField] private Gradient healthColorGradient;

    [Header("Battery")]
    [SerializeField] private Image batteryBarFill;
    [SerializeField] private Gradient batteryColorGradient;

    [Header("Coins")]
    [SerializeField] private TextMeshProUGUI coinCountText;

    [Header("Timer")]
    [SerializeField] private TextMeshProUGUI timerText;

    [Header("Damage Flash")]
    [SerializeField] private Image damageFlashImage;
    [SerializeField] private float flashDuration = 0.3f;
    [SerializeField] private Color flashColor = new Color(1f, 0f, 0f, 0.3f);

    private PlayerHealth _playerHealth;
    private FlashlightController _flashlightController;
    private Coroutine _damageFlashCoroutine;
    private bool _isSubscribedToCurrency;

    private static Sprite _fallbackWhiteSprite;

    private void Awake()
    {
        EnsureDefaultGradients();
        EnsureFilledBarSetup(healthBarFill);
        EnsureFilledBarSetup(batteryBarFill);
        ResetDamageFlash();
    }

    private void OnEnable()
    {
        EnsureDefaultGradients();
        EnsureFilledBarSetup(healthBarFill);
        EnsureFilledBarSetup(batteryBarFill);

        _playerHealth = FindObjectOfType<PlayerHealth>();
        if (_playerHealth != null)
        {
            _playerHealth.OnHealthChanged += UpdateHealth;
            UpdateHealth(_playerHealth.CurrentHealth, _playerHealth.MaxHealth);
        }

        _flashlightController = FindObjectOfType<FlashlightController>();
        if (_flashlightController != null)
        {
            _flashlightController.OnBatteryChanged += UpdateBattery;
            UpdateBattery(_flashlightController.BatteryPercent, 1f);
        }

        if (CurrencyManager.Instance != null)
        {
            CurrencyManager.Instance.OnCoinsChanged += UpdateCoins;
            _isSubscribedToCurrency = true;
        }

        ResetDamageFlash();
        UpdateCoins(CurrencyManager.Instance != null ? CurrencyManager.Instance.TotalCoins : 0);
    }

    private void OnDisable()
    {
        if (_playerHealth != null)
        {
            _playerHealth.OnHealthChanged -= UpdateHealth;
            _playerHealth = null;
        }

        if (_flashlightController != null)
        {
            _flashlightController.OnBatteryChanged -= UpdateBattery;
            _flashlightController = null;
        }

        if (_isSubscribedToCurrency && CurrencyManager.Instance != null)
        {
            CurrencyManager.Instance.OnCoinsChanged -= UpdateCoins;
        }
        _isSubscribedToCurrency = false;

        if (_damageFlashCoroutine != null)
        {
            StopCoroutine(_damageFlashCoroutine);
            _damageFlashCoroutine = null;
        }

        ResetDamageFlash();
    }

    private void Update()
    {
        if (timerText == null || RunManager.Instance == null)
        {
            return;
        }

        float timeAlive = Mathf.Max(0f, RunManager.Instance.TimeAlive);
        int minutes = Mathf.FloorToInt(timeAlive / 60f);
        int seconds = Mathf.FloorToInt(timeAlive % 60f);
        timerText.text = $"{minutes:00}:{seconds:00}";
    }

    /// <summary>
    /// Updates the health bar fill amount and evaluates its color from <see cref="healthColorGradient"/>.
    /// </summary>
    /// <param name="current">Current player health.</param>
    /// <param name="max">Maximum player health.</param>
    public void UpdateHealth(float current, float max)
    {
        if (healthBarFill == null)
        {
            return;
        }

        float normalized = max > 0f ? Mathf.Clamp01(current / max) : 0f;
        healthBarFill.fillAmount = normalized;

        if (healthColorGradient != null)
        {
            healthBarFill.color = healthColorGradient.Evaluate(normalized);
        }
    }

    /// <summary>
    /// Updates the flashlight battery bar fill amount.
    /// </summary>
    /// <param name="current">Current battery level.</param>
    /// <param name="max">Maximum battery capacity.</param>
    public void UpdateBattery(float current, float max)
    {
        if (batteryBarFill == null)
        {
            return;
        }

        float normalized = max > 0f ? Mathf.Clamp01(current / max) : 0f;
        batteryBarFill.fillAmount = normalized;

        if (batteryColorGradient != null)
        {
            batteryBarFill.color = batteryColorGradient.Evaluate(normalized);
        }
    }

    /// <summary>
    /// Updates the HUD coin counter with the coins collected during the current run.
    /// </summary>
    /// <param name="total">Total coin count passed by the currency change event (unused; run coins are shown).</param>
    public void UpdateCoins(int total)
    {
        if (coinCountText == null)
        {
            return;
        }

        int runCoins = RunManager.Instance?.CoinsCollected ?? 0;
        coinCountText.text = runCoins.ToString();
    }

    /// <summary>
    /// Triggers a brief red screen flash that fades out over <see cref="flashDuration"/> seconds.
    /// </summary>
    public void TriggerDamageFlash()
    {
        if (damageFlashImage == null)
        {
            return;
        }

        if (_damageFlashCoroutine != null)
        {
            StopCoroutine(_damageFlashCoroutine);
        }

        _damageFlashCoroutine = StartCoroutine(FadeDamageFlash());
    }

    /// <summary>
    /// Fades <see cref="damageFlashImage"/> alpha from <see cref="flashColor"/> alpha down to 0.
    /// </summary>
    private IEnumerator FadeDamageFlash()
    {
        damageFlashImage.color = flashColor;

        float elapsed = 0f;
        float duration = Mathf.Max(0.01f, flashDuration);

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            Color currentColor = flashColor;
            currentColor.a = Mathf.Lerp(flashColor.a, 0f, t);
            damageFlashImage.color = currentColor;
            yield return null;
        }

        ResetDamageFlash();
        _damageFlashCoroutine = null;
    }

    private void EnsureDefaultGradients()
    {
        if (IsUnconfiguredWhiteGradient(healthColorGradient))
        {
            healthColorGradient = CreateGradient(
                new Color(0.85f, 0.15f, 0.15f),
                new Color(0.95f, 0.8f, 0.15f),
                new Color(0.2f, 0.85f, 0.3f));
        }

        if (IsUnconfiguredWhiteGradient(batteryColorGradient))
        {
            batteryColorGradient = CreateGradient(
                new Color(0.9f, 0.25f, 0.1f),
                new Color(0.95f, 0.75f, 0.2f),
                new Color(0.25f, 0.8f, 1f));
        }
    }

    private static bool IsUnconfiguredWhiteGradient(Gradient gradient)
    {
        if (gradient == null || gradient.colorKeys == null || gradient.colorKeys.Length == 0)
        {
            return true;
        }

        foreach (GradientColorKey key in gradient.colorKeys)
        {
            if (key.color != Color.white)
            {
                return false;
            }
        }

        return true;
    }

    private static Gradient CreateGradient(Color low, Color mid, Color high)
    {
        Gradient g = new Gradient();
        g.SetKeys(
            new[]
            {
                new GradientColorKey(low, 0f),
                new GradientColorKey(mid, 0.5f),
                new GradientColorKey(high, 1f)
            },
            new[]
            {
                new GradientAlphaKey(1f, 0f),
                new GradientAlphaKey(1f, 1f)
            });
        return g;
    }

    private static void EnsureFilledBarSetup(Image barImage)
    {
        if (barImage == null)
        {
            return;
        }

        if (barImage.sprite == null)
        {
            if (_fallbackWhiteSprite == null)
            {
                Texture2D tex = Texture2D.whiteTexture;
                _fallbackWhiteSprite = Sprite.Create(
                    tex,
                    new Rect(0f, 0f, tex.width, tex.height),
                    new Vector2(0.5f, 0.5f));
            }

            barImage.sprite = _fallbackWhiteSprite;
        }

        barImage.type = Image.Type.Filled;
        barImage.fillMethod = Image.FillMethod.Horizontal;
    }

    private void ResetDamageFlash()
    {
        if (damageFlashImage == null)
        {
            return;
        }

        Color transparentColor = flashColor;
        transparentColor.a = 0f;
        damageFlashImage.color = transparentColor;
    }
}
