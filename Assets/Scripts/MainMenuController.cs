using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Controls the main menu UI panel, displaying the player's total coins
/// and handling Play (navigate to shop) and Quit button actions.
/// </summary>
public class MainMenuController : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private TextMeshProUGUI titleText;
    [SerializeField] private TextMeshProUGUI totalCoinsText;
    [SerializeField] private Button playButton;
    [SerializeField] private Button quitButton;

    private void Start()
    {
        if (playButton != null)
        {
            playButton.onClick.AddListener(OnPlayClicked);
        }

        if (quitButton != null)
        {
            quitButton.onClick.AddListener(QuitGame);
        }
    }

    private void OnEnable()
    {
        if (totalCoinsText != null)
        {
            int totalCoins = CurrencyManager.Instance?.TotalCoins ?? 0;
            totalCoinsText.text = totalCoins.ToString();
        }
    }

    private void OnDestroy()
    {
        if (playButton != null)
        {
            playButton.onClick.RemoveListener(OnPlayClicked);
        }

        if (quitButton != null)
        {
            quitButton.onClick.RemoveListener(QuitGame);
        }
    }

    /// <summary>
    /// Exits play mode in the Unity Editor or quits the built application.
    /// </summary>
    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private static void OnPlayClicked()
    {
        GameManager.Instance?.GoToShop();
    }
}
