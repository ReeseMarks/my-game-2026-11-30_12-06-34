using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Controls the pause menu panel buttons (Resume, Main Menu, and optional Shop/Quit).
/// </summary>
public class PauseMenuController : MonoBehaviour
{
    [Header("Buttons")]
    [Tooltip("Button that resumes gameplay from the pause menu.")]
    [SerializeField] private Button resumeButton;

    [Tooltip("Button that returns to the main menu.")]
    [SerializeField] private Button mainMenuButton;

    [Tooltip("Optional button to go directly to the upgrade shop.")]
    [SerializeField] private Button shopButton;

    [Tooltip("Optional button to quit the application.")]
    [SerializeField] private Button quitButton;

    private void Awake()
    {
        if (resumeButton != null)
        {
            resumeButton.onClick.AddListener(OnResumeClicked);
        }

        if (mainMenuButton != null)
        {
            mainMenuButton.onClick.AddListener(OnMainMenuClicked);
        }

        if (shopButton != null)
        {
            shopButton.onClick.AddListener(OnShopClicked);
        }

        if (quitButton != null)
        {
            quitButton.onClick.AddListener(OnQuitClicked);
        }
    }

    private void OnDestroy()
    {
        if (resumeButton != null)
        {
            resumeButton.onClick.RemoveListener(OnResumeClicked);
        }

        if (mainMenuButton != null)
        {
            mainMenuButton.onClick.RemoveListener(OnMainMenuClicked);
        }

        if (shopButton != null)
        {
            shopButton.onClick.RemoveListener(OnShopClicked);
        }

        if (quitButton != null)
        {
            quitButton.onClick.RemoveListener(OnQuitClicked);
        }
    }

    private void OnResumeClicked()
    {
        AudioManager.Instance?.PlayButtonClick();
        GameManager.Instance?.ResumeGame();
    }

    private void OnMainMenuClicked()
    {
        AudioManager.Instance?.PlayButtonClick();
        GameManager.Instance?.GoToMainMenu();
    }

    private void OnShopClicked()
    {
        AudioManager.Instance?.PlayButtonClick();
        GameManager.Instance?.GoToShop();
    }

    private void OnQuitClicked()
    {
        AudioManager.Instance?.PlayButtonClick();
        GameManager.Instance?.QuitGame();
    }
}
