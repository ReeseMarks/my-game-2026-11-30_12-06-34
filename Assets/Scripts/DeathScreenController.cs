using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Controls the death screen UI panel, presenting the player's run summary statistics
/// (time survived, coins collected with count-up animation, distance traveled, and total coins)
/// and navigation buttons to visit the shop or start a new run.
/// </summary>
public class DeathScreenController : MonoBehaviour
{
    [Header("Summary Texts")]
    [SerializeField] private TextMeshProUGUI timeSurvivedText;
    [SerializeField] private TextMeshProUGUI coinsCollectedText;
    [SerializeField] private TextMeshProUGUI distanceTraveledText;
    [SerializeField] private TextMeshProUGUI totalCoinsText;

    [Header("Buttons")]
    [SerializeField] private Button continueToShopButton;
    [SerializeField] private Button newRunButton;

    [Header("Animation")]
    [SerializeField] private float coinCountDuration = 1f;

    private Coroutine _coinCountCoroutine;

    private void Awake()
    {
        if (continueToShopButton != null)
        {
            continueToShopButton.onClick.AddListener(OnContinueToShopClicked);
        }

        if (newRunButton != null)
        {
            newRunButton.onClick.AddListener(OnNewRunClicked);
        }
    }

    private void OnDestroy()
    {
        if (continueToShopButton != null)
        {
            continueToShopButton.onClick.RemoveListener(OnContinueToShopClicked);
        }

        if (newRunButton != null)
        {
            newRunButton.onClick.RemoveListener(OnNewRunClicked);
        }
    }

    private void OnDisable()
    {
        if (_coinCountCoroutine != null)
        {
            StopCoroutine(_coinCountCoroutine);
            _coinCountCoroutine = null;
        }
    }

    /// <summary>
    /// Populates the death screen fields with the completed run's statistics
    /// and starts the coin count-up animation.
    /// </summary>
    /// <param name="summary">Summary data for the finished run.</param>
    public void Show(RunManager.RunSummary summary)
    {
        if (summary == null)
        {
            return;
        }
        if (timeSurvivedText != null)
        {
            float timeAlive = Mathf.Max(0f, summary.TimeAlive);
            int minutes = Mathf.FloorToInt(timeAlive / 60f);
            int seconds = Mathf.FloorToInt(timeAlive % 60f);
            timeSurvivedText.text = $"{minutes} min {seconds} sec";
        }

        if (distanceTraveledText != null)
        {
            distanceTraveledText.text = $"{summary.DistanceTraveled:F1} meters";
        }

        if (totalCoinsText != null)
        {
            int totalCoins = CurrencyManager.Instance != null ? CurrencyManager.Instance.TotalCoins : 0;
            totalCoinsText.text = totalCoins.ToString();
        }

        if (coinsCollectedText != null)
        {
            if (_coinCountCoroutine != null)
            {
                StopCoroutine(_coinCountCoroutine);
            }

            _coinCountCoroutine = StartCoroutine(AnimateCoinCount(Mathf.Max(0, summary.CoinsCollected)));
        }
    }

    /// <summary>
    /// Animates the displayed run coin counter from 0 up to <paramref name="target"/> over time.
    /// </summary>
    /// <param name="target">Final number of coins collected in the run.</param>
    private IEnumerator AnimateCoinCount(int target)
    {
        float duration = Mathf.Max(0.01f, coinCountDuration);
        float elapsed = 0f;

        coinsCollectedText.text = "0";

        while (elapsed < duration)
        {
            // Use unscaledDeltaTime so the animation still plays if Time.timeScale is 0 on death.
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            int displayedCoins = Mathf.RoundToInt(Mathf.Lerp(0f, target, t));
            coinsCollectedText.text = displayedCoins.ToString();
            yield return null;
        }

        coinsCollectedText.text = target.ToString();
        _coinCountCoroutine = null;
    }

    private static void OnContinueToShopClicked()
    {
        GameManager.Instance?.GoToShop();
    }

    private static void OnNewRunClicked()
    {
        GameManager.Instance?.StartRun();
    }
}
