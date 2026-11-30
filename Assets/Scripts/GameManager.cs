using System;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Represents the high-level lifecycle states of Endless Maze.
/// </summary>
public enum GameState
{
    MainMenu,
    Playing,
    Paused,
    Dead,
    Shop
}

/// <summary>
/// Persistent singleton manager responsible for coordinating overall game state,
/// cursor locking, time scale, and high-level run lifecycle events.
/// </summary>
public class GameManager : MonoBehaviour
{
    #region Singleton

    /// <summary>
    /// Global singleton instance of <see cref="GameManager"/>.
    /// </summary>
    public static GameManager Instance { get; private set; }

    #endregion

    #region Inspector Fields

    [Header("Initial Configuration")]
    [Tooltip("Game state applied when the GameManager first initializes.")]
    [SerializeField] private GameState initialState = GameState.MainMenu;

    #endregion

    #region Properties & Events

    /// <summary>
    /// Gets the current active state of the game.
    /// </summary>
    public GameState CurrentState { get; private set; }

    /// <summary>
    /// Invoked whenever <see cref="CurrentState"/> transitions to a new <see cref="GameState"/>.
    /// </summary>
    public event Action OnGameStateChanged;

    /// <summary>
    /// Invoked when a new maze run begins. Other managers listen to handle maze and player setup.
    /// </summary>
    public event Action OnRunStarted;

    /// <summary>
    /// Invoked when an active run concludes, regardless of outcome.
    /// </summary>
    public event Action OnRunEnded;

    /// <summary>
    /// Invoked when a run ends specifically because the player died.
    /// </summary>
    public event Action OnPlayerDied;

    #endregion

    #region Unity Lifecycle

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        CurrentState = initialState;
    }

    private void Update()
    {
        if (!WasEscapePressedThisFrame())
        {
            return;
        }

        if (CurrentState == GameState.Playing)
        {
            PauseGame();
        }
        else if (CurrentState == GameState.Paused)
        {
            ResumeGame();
        }
    }

    #endregion

    #region Public Flow Control

    /// <summary>
    /// Begins a new run by resetting time scale and run coins, locking the cursor,
    /// transitioning to <see cref="GameState.Playing"/>, and firing <see cref="OnRunStarted"/>.
    /// Maze generation and player spawning are delegated to listeners of <see cref="OnRunStarted"/>.
    /// </summary>
    public void StartRun()
    {
        Time.timeScale = 1f;

        if (CurrencyManager.Instance != null)
        {
            CurrencyManager.Instance.ResetRunCoins();
        }

        SetCursorLocked(true);
        ChangeState(GameState.Playing);
        OnRunStarted?.Invoke();
    }

    /// <summary>
    /// Ends the current run, ensures collected run coins are persisted via <see cref="CurrencyManager"/>,
    /// unlocks the cursor, fires end-of-run events, and transitions to <see cref="GameState.Dead"/>.
    /// </summary>
    /// <param name="playerDied">True if the run ended due to player death; otherwise false.</param>
    public void EndRun(bool playerDied)
    {
        Time.timeScale = 1f;
        SetCursorLocked(false);

        // Coins are accumulated during the run via CurrencyManager.AddCoin;
        // persist immediately here to guarantee run earnings are saved.
        if (CurrencyManager.Instance != null)
        {
            CurrencyManager.Instance.Save();
        }

        OnRunEnded?.Invoke();

        if (playerDied)
        {
            OnPlayerDied?.Invoke();
        }

        ChangeState(GameState.Dead);
    }

    /// <summary>
    /// Pauses gameplay by freezing <see cref="Time.timeScale"/>, unlocking the cursor,
    /// and transitioning to <see cref="GameState.Paused"/>.
    /// </summary>
    public void PauseGame()
    {
        if (CurrentState != GameState.Playing)
        {
            return;
        }

        Time.timeScale = 0f;
        SetCursorLocked(false);
        ChangeState(GameState.Paused);
    }

    /// <summary>
    /// Resumes gameplay from the paused state by restoring <see cref="Time.timeScale"/>,
    /// locking the cursor, and transitioning back to <see cref="GameState.Playing"/>.
    /// </summary>
    public void ResumeGame()
    {
        if (CurrentState != GameState.Paused)
        {
            return;
        }

        Time.timeScale = 1f;
        SetCursorLocked(true);
        ChangeState(GameState.Playing);
    }

    /// <summary>
    /// Transitions to the upgrade shop state and unlocks the cursor for UI interaction.
    /// </summary>
    public void GoToShop()
    {
        Time.timeScale = 1f;
        SetCursorLocked(false);
        ChangeState(GameState.Shop);
    }

    /// <summary>
    /// Transitions to the main menu state and unlocks the cursor for UI interaction.
    /// </summary>
    public void GoToMainMenu()
    {
        Time.timeScale = 1f;
        SetCursorLocked(false);
        ChangeState(GameState.MainMenu);
    }

    /// <summary>
    /// Saves persistent currency data and exits the application (or stops Play Mode in the Unity Editor).
    /// </summary>
    public void QuitGame()
    {
        if (CurrencyManager.Instance != null)
        {
            CurrencyManager.Instance.Save();
        }

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    #endregion

    #region Private Helpers

    /// <summary>
    /// Updates <see cref="CurrentState"/> and notifies subscribers of the state change.
    /// </summary>
    /// <param name="newState">The target state to transition into.</param>
    private void ChangeState(GameState newState)
    {
        if (CurrentState == newState)
        {
            return;
        }

        CurrentState = newState;
        OnGameStateChanged?.Invoke();
    }

    private static void SetCursorLocked(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }

    private static bool WasEscapePressedThisFrame()
    {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        return Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.Escape);
#endif
    }

    #endregion
}
