using System;
using System.IO;
using UnityEngine;

/// <summary>
/// Persistent singleton manager that tracks lifetime and per-run coin currency,
/// handles redundant persistence via <see cref="PlayerPrefs"/> and a JSON backup file,
/// and notifies listeners when coin totals change.
/// </summary>
public class CurrencyManager : MonoBehaviour
{
    #region Constants

    private const string TotalCoinsPrefsKey = "EM_TotalCoins";
    private const string BackupFileName = "currency_backup.json";

    #endregion

    #region Singleton

    /// <summary>
    /// Global singleton instance of <see cref="CurrencyManager"/>.
    /// </summary>
    public static CurrencyManager Instance { get; private set; }

    #endregion

    #region Serialized & Private Fields

    [Header("Debug")]
    [Tooltip("When enabled, logs currency save and load operations to the Console.")]
    [SerializeField] private bool logPersistenceEvents = false;

    private int _totalCoins;
    private int _currentRunCoins;

    #endregion

    #region Properties & Events

    /// <summary>
    /// Gets the player's lifetime accumulated coin balance.
    /// </summary>
    public int TotalCoins => _totalCoins;

    /// <summary>
    /// Gets the number of coins collected during the current run.
    /// </summary>
    public int CurrentRunCoins => _currentRunCoins;

    /// <summary>
    /// Invoked whenever <see cref="TotalCoins"/> changes, passing the updated total coin count.
    /// </summary>
    public event Action<int> OnCoinsChanged;

    #endregion

    #region Serialization Data

    [Serializable]
    private class CurrencyData
    {
        public int totalCoins;
    }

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

        Load();
    }

    private void OnApplicationQuit()
    {
        Save();
    }

    private void OnApplicationPause(bool pauseStatus)
    {
        if (pauseStatus)
        {
            Save();
        }
    }

    #endregion

    #region Public Currency API

    /// <summary>
    /// Awards coins to both the current run counter and lifetime balance,
    /// immediately saves to disk, and fires <see cref="OnCoinsChanged"/>.
    /// </summary>
    /// <param name="amount">Number of coins to add. Must be positive.</param>
    public void AddCoin(int amount = 1)
    {
        if (amount <= 0)
        {
            return;
        }

        _currentRunCoins += amount;
        _totalCoins += amount;

        Save();
        OnCoinsChanged?.Invoke(_totalCoins);
    }

    /// <summary>
    /// Attempts to spend the specified amount of lifetime coins.
    /// Saves and fires <see cref="OnCoinsChanged"/> if the purchase succeeds.
    /// </summary>
    /// <param name="amount">Number of coins to deduct. Must be positive.</param>
    /// <returns>True if the player had enough coins and the spend succeeded; otherwise false.</returns>
    public bool SpendCoins(int amount)
    {
        if (amount <= 0 || _totalCoins < amount)
        {
            return false;
        }

        _totalCoins -= amount;

        Save();
        OnCoinsChanged?.Invoke(_totalCoins);
        return true;
    }

    /// <summary>
    /// Resets the current run coin counter back to zero.
    /// </summary>
    public void ResetRunCoins()
    {
        _currentRunCoins = 0;
    }

    /// <summary>
    /// Persists <see cref="TotalCoins"/> to both <see cref="PlayerPrefs"/>
    /// and a JSON backup file in <see cref="Application.persistentDataPath"/>.
    /// </summary>
    public void Save()
    {
        PlayerPrefs.SetInt(TotalCoinsPrefsKey, _totalCoins);
        PlayerPrefs.Save();

        string backupPath = GetBackupFilePath();
        try
        {
            CurrencyData data = new CurrencyData { totalCoins = _totalCoins };
            string json = JsonUtility.ToJson(data, true);
            File.WriteAllText(backupPath, json);

            if (logPersistenceEvents)
            {
                Debug.Log($"[CurrencyManager] Saved {_totalCoins} total coins to PlayerPrefs and {backupPath}.");
            }
        }
        catch (Exception ex)
        {
            Debug.LogError($"[CurrencyManager] Failed to write currency backup to {backupPath}: {ex.Message}");
        }
    }

    /// <summary>
    /// Loads <see cref="TotalCoins"/> from both <see cref="PlayerPrefs"/> and the JSON backup file,
    /// keeping whichever value is higher to protect against partial save loss.
    /// </summary>
    public void Load()
    {
        int prefsCoins = Mathf.Max(0, PlayerPrefs.GetInt(TotalCoinsPrefsKey, 0));
        int jsonCoins = 0;

        string backupPath = GetBackupFilePath();
        if (File.Exists(backupPath))
        {
            try
            {
                string json = File.ReadAllText(backupPath);
                if (!string.IsNullOrEmpty(json))
                {
                    CurrencyData data = JsonUtility.FromJson<CurrencyData>(json);
                    if (data != null)
                    {
                        jsonCoins = Mathf.Max(0, data.totalCoins);
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"[CurrencyManager] Failed to read currency backup from {backupPath}: {ex.Message}");
            }
        }

        _totalCoins = Mathf.Max(prefsCoins, jsonCoins);

        if (logPersistenceEvents)
        {
            Debug.Log($"[CurrencyManager] Loaded coins (Prefs: {prefsCoins}, Backup: {jsonCoins}) -> Using {_totalCoins}.");
        }
    }

    #endregion

    #region Private Helpers

    private static string GetBackupFilePath()
    {
        return Application.persistentDataPath + "/" + BackupFileName;
    }

    #endregion
}
