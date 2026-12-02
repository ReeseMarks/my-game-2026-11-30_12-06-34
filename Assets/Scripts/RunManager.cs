using System;
using UnityEngine;

/// <summary>
/// Scene-scoped singleton manager (not marked DontDestroyOnLoad) that tracks per-run
/// gameplay statistics—time alive, coins collected, and distance traveled—and emits
/// a <see cref="RunSummary"/> when the run ends.
/// </summary>
public class RunManager : MonoBehaviour
{
    #region Singleton

    /// <summary>
    /// Active scene singleton instance of <see cref="RunManager"/>.
    /// </summary>
    public static RunManager Instance { get; private set; }

    #endregion

    #region Data Types

    /// <summary>
    /// Snapshot of player performance metrics produced when a run completes.
    /// </summary>
    [Serializable]
    public class RunSummary
    {
        public float TimeAlive;
        public int CoinsCollected;
        public float DistanceTraveled;
    }

    #endregion

    #region Inspector Fields

    [Header("Tracking Settings")]
    [Tooltip("Tag used to locate the player GameObject for distance tracking.")]
    [SerializeField] private string playerTag = "Player";

    #endregion

    #region Private State

    private float timeAlive;
    private int coinsCollected;
    private float distanceTraveled;
    private Vector3 lastPlayerPosition;

    private Transform _playerTransform;
    private bool _hasInitialPosition;

    #endregion

    #region Properties & Events

    /// <summary>
    /// Gets whether a run is currently active and tracking stats.
    /// </summary>
    public bool IsRunActive { get; private set; }

    /// <summary>
    /// Gets the elapsed survival time in seconds for the current (or most recent) run.
    /// </summary>
    public float TimeAlive => timeAlive;

    /// <summary>
    /// Gets the number of coins collected during the current (or most recent) run.
    /// </summary>
    public int CoinsCollected => coinsCollected;

    /// <summary>
    /// Gets the total world-space distance in meters traveled by the player during the run.
    /// </summary>
    public float DistanceTraveled => distanceTraveled;

    /// <summary>
    /// Invoked when <see cref="EndRun"/> finishes an active run, passing the resulting <see cref="RunSummary"/>.
    /// </summary>
    public event Action<RunSummary> OnRunCompleted;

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
    }

    private void Start()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnRunStarted += StartRun;
            GameManager.Instance.OnRunEnded += EndRun;
        }
    }

    private void OnDestroy()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnRunStarted -= StartRun;
            GameManager.Instance.OnRunEnded -= EndRun;
        }

        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void Update()
    {
        if (!IsRunActive)
        {
            return;
        }

        timeAlive += Time.deltaTime;
        UpdatePlayerDistance();
    }

    #endregion

    #region Public Run Tracking API

    /// <summary>
    /// Resets all run statistics, marks the run active, and records the player's
    /// initial world position if the player object is already present in the scene.
    /// </summary>
    public void StartRun()
    {
        timeAlive = 0f;
        coinsCollected = 0;
        distanceTraveled = 0f;
        lastPlayerPosition = Vector3.zero;

        _playerTransform = null;
        _hasInitialPosition = false;

        IsRunActive = true;
        TryResolvePlayerAndInitialPosition();
    }

    /// <summary>
    /// Stops run tracking, builds a <see cref="RunSummary"/> from the collected stats,
    /// and invokes <see cref="OnRunCompleted"/>.
    /// </summary>
    public void EndRun()
    {
        if (!IsRunActive)
        {
            return;
        }

        IsRunActive = false;

        RunSummary summary = new RunSummary
        {
            TimeAlive = timeAlive,
            CoinsCollected = coinsCollected,
            DistanceTraveled = distanceTraveled
        };

        OnRunCompleted?.Invoke(summary);
    }

    /// <summary>
    /// Increments the number of coins collected during the current run.
    /// Intended to be called by coin pickups when collected.
    /// </summary>
    public void AddCoinToRun(int amount = 1)
    {
        if (amount > 0)
        {
            coinsCollected += amount;
        }
    }

    #endregion

    #region Private Helpers

    private void UpdatePlayerDistance()
    {
        if (_playerTransform == null)
        {
            TryResolvePlayerAndInitialPosition();
            return;
        }

        if (!_hasInitialPosition)
        {
            lastPlayerPosition = _playerTransform.position;
            _hasInitialPosition = true;
            return;
        }

        Vector3 currentPosition = _playerTransform.position;
        distanceTraveled += Vector3.Distance(currentPosition, lastPlayerPosition);
        lastPlayerPosition = currentPosition;
    }

    private void TryResolvePlayerAndInitialPosition()
    {
        if (string.IsNullOrEmpty(playerTag))
        {
            return;
        }

        GameObject playerObject = GameObject.FindGameObjectWithTag(playerTag);
        if (playerObject == null)
        {
            return;
        }

        _playerTransform = playerObject.transform;
        lastPlayerPosition = _playerTransform.position;
        _hasInitialPosition = true;
    }

    #endregion
}
