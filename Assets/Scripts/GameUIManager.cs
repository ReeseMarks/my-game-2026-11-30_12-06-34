using UnityEngine;

/// <summary>
/// Central singleton manager responsible for switching between game UI panels
/// (Main Menu, HUD, Pause, Shop, and Death Screen) in response to game state changes
/// and completed run events.
/// </summary>
public class GameUIManager : MonoBehaviour
{
    /// <summary>
    /// Singleton instance of the <see cref="GameUIManager"/>.
    /// </summary>
    public static GameUIManager Instance { get; private set; }

    [Header("Panel References")]
    [SerializeField] private GameObject hudPanel;
    [SerializeField] private GameObject deathPanel;
    [SerializeField] private GameObject shopPanel;
    [SerializeField] private GameObject mainMenuPanel;
    [SerializeField] private GameObject pausePanel;

    [Header("Controllers")]
    [SerializeField] private HUDController hudController;
    [SerializeField] private DeathScreenController deathScreenController;
    [SerializeField] private ShopController shopController;

    private bool _isSubscribedToGameManager;
    private bool _isSubscribedToRunManager;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    private void Start()
    {
        SubscribeToEvents();

        // Sync initial UI state with GameManager if available.
        if (GameManager.Instance != null)
        {
            HandleGameStateChanged();
        }
    }

    private void OnDestroy()
    {
        UnsubscribeFromEvents();

        if (Instance == this)
        {
            Instance = null;
        }
    }

    /// <summary>
    /// Subscribes to <see cref="GameManager"/> and <see cref="RunManager"/> events.
    /// </summary>
    private void SubscribeToEvents()
    {
        if (!_isSubscribedToGameManager && GameManager.Instance != null)
        {
            GameManager.Instance.OnGameStateChanged += HandleGameStateChanged;
            _isSubscribedToGameManager = true;
        }

        if (!_isSubscribedToRunManager && RunManager.Instance != null)
        {
            RunManager.Instance.OnRunCompleted += HandleRunCompleted;
            _isSubscribedToRunManager = true;
        }
    }

    /// <summary>
    /// Unsubscribes from <see cref="GameManager"/> and <see cref="RunManager"/> events.
    /// </summary>
    private void UnsubscribeFromEvents()
    {
        if (_isSubscribedToGameManager && GameManager.Instance != null)
        {
            GameManager.Instance.OnGameStateChanged -= HandleGameStateChanged;
            _isSubscribedToGameManager = false;
        }

        if (_isSubscribedToRunManager && RunManager.Instance != null)
        {
            RunManager.Instance.OnRunCompleted -= HandleRunCompleted;
            _isSubscribedToRunManager = false;
        }
    }

    /// <summary>
    /// Deactivates all top-level UI panels.
    /// </summary>
    public void HideAll()
    {
        if (hudPanel != null) hudPanel.SetActive(false);
        if (deathPanel != null) deathPanel.SetActive(false);
        if (shopPanel != null) shopPanel.SetActive(false);
        if (mainMenuPanel != null) mainMenuPanel.SetActive(false);
        if (pausePanel != null) pausePanel.SetActive(false);
    }

    /// <summary>
    /// Hides all other panels and activates the in-game HUD panel.
    /// </summary>
    public void ShowHUD()
    {
        HideAll();
        if (hudPanel != null) hudPanel.SetActive(true);
    }

    /// <summary>
    /// Hides all other panels, activates the death screen panel, and displays the run summary.
    /// </summary>
    /// <param name="summary">Summary statistics from the completed run.</param>
    public void ShowDeathScreen(RunManager.RunSummary summary)
    {
        HideAll();
        if (deathPanel != null) deathPanel.SetActive(true);
        if (deathScreenController != null)
        {
            deathScreenController.Show(summary);
        }

        UnlockCursor();
    }

    /// <summary>
    /// Hides all other panels, activates the shop panel, and refreshes upgrade entries.
    /// </summary>
    public void ShowShop()
    {
        HideAll();
        if (shopPanel != null) shopPanel.SetActive(true);
        if (shopController != null)
        {
            shopController.RefreshShop();
        }
    }

    /// <summary>
    /// Hides all other panels and activates the main menu panel.
    /// </summary>
    public void ShowMainMenu()
    {
        HideAll();
        if (mainMenuPanel != null) mainMenuPanel.SetActive(true);
    }

    /// <summary>
    /// Activates the pause menu overlay without hiding the underlying HUD.
    /// </summary>
    public void ShowPause()
    {
        if (pausePanel != null) pausePanel.SetActive(true);
        UnlockCursor();
    }

    /// <summary>
    /// Deactivates the pause menu overlay.
    /// </summary>
    public void HidePause()
    {
        if (pausePanel != null) pausePanel.SetActive(false);
    }

    /// <summary>
    /// Handles game state transitions by showing the appropriate UI panel and updating cursor lock state.
    /// </summary>
    private void HandleGameStateChanged()
    {
        if (GameManager.Instance == null)
        {
            return;
        }

        switch (GameManager.Instance.CurrentState)
        {
            case GameState.MainMenu:
                ShowMainMenu();
                UnlockCursor();
                break;

            case GameState.Playing:
                ShowHUD();
                LockCursor();
                break;

            case GameState.Paused:
                ShowPause();
                break;

            case GameState.Dead:
                // Wait for RunManager.OnRunCompleted to invoke ShowDeathScreen(summary).
                UnlockCursor();
                break;

            case GameState.Shop:
                ShowShop();
                UnlockCursor();
                break;
        }
    }

    /// <summary>
    /// Handles completion of a run by presenting the death screen with the final summary.
    /// </summary>
    /// <param name="summary">The completed run's summary data.</param>
    private void HandleRunCompleted(RunManager.RunSummary summary)
    {
        ShowDeathScreen(summary);
    }

    private static void LockCursor()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private static void UnlockCursor()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }
}
