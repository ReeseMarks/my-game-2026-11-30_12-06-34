using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Persistent singleton manager responsible for defining permanent rogue-lite upgrades,
/// loading and saving purchased levels via <see cref="PlayerPrefs"/>, and handling upgrade purchases
/// through <see cref="CurrencyManager"/>.
///
/// Expected upgrade IDs configured in the Inspector:
/// - <c>max_health</c>: Increases maximum player health.
/// - <c>health_drain</c>: Reduces passive health drain rate in the maze.
/// - <c>flashlight_battery</c>: Increases flashlight battery capacity or reduces drain.
/// - <c>flashlight_range</c>: Extends flashlight illumination range.
/// - <c>move_speed</c>: Increases player movement speed.
/// - <c>coin_magnet</c>: Increases coin pickup attraction radius.
/// </summary>
public class UpgradeManager : MonoBehaviour
{
    #region Constants

    private const string UpgradePrefsKeyPrefix = "EM_Upgrade_";

    #endregion

    #region Singleton

    /// <summary>
    /// Global singleton instance of <see cref="UpgradeManager"/>.
    /// </summary>
    public static UpgradeManager Instance { get; private set; }

    #endregion

    #region Data Types

    /// <summary>
    /// Inspector-configurable definition for a multi-level persistent upgrade.
    /// </summary>
    [Serializable]
    public class UpgradeDefinition
    {
        [Tooltip("Unique identifier used in code and PlayerPrefs (e.g., max_health, health_drain, flashlight_battery, flashlight_range, move_speed, coin_magnet).")]
        public string id;

        [Tooltip("Human-readable title displayed in the shop UI.")]
        public string displayName;

        [TextArea(2, 4)]
        [Tooltip("Shop description explaining what this upgrade improves.")]
        public string description;

        [Min(1)]
        [Tooltip("Maximum purchasable level for this upgrade.")]
        public int maxLevel = 1;

        [Tooltip("Coin cost for each level (index 0 = cost to buy level 1, index 1 = cost for level 2, etc.).")]
        public int[] costPerLevel;

        [Tooltip("Stat value granted at each purchased level (index 0 = value at level 1, index 1 = value at level 2, etc.).")]
        public float[] valuePerLevel;
    }

    #endregion

    #region Inspector Fields

    [Header("Upgrades Configuration")]
    [Tooltip("List of all upgrades available in the shop. Expected IDs: max_health, health_drain, flashlight_battery, flashlight_range, move_speed, coin_magnet.")]
    [SerializeField] private List<UpgradeDefinition> upgrades = new List<UpgradeDefinition>();

    #endregion

    #region Private State

    private readonly Dictionary<string, int> purchasedLevels = new Dictionary<string, int>();

    #endregion

    #region Events

    /// <summary>
    /// Invoked when an upgrade is successfully purchased, passing the purchased upgrade's ID.
    /// </summary>
    public event Action<string> OnUpgradePurchased;

    /// <summary>
    /// Invoked after all upgrades are refunded, passing the total coins refunded.
    /// </summary>
    public event Action<int> OnUpgradesRefunded;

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

        LoadUpgrades();
    }

    #endregion

    #region Public Upgrade API

    /// <summary>
    /// Returns the currently purchased level for the specified upgrade ID.
    /// </summary>
    /// <param name="id">Unique upgrade identifier.</param>
    /// <returns>The purchased level (0 if not yet purchased or unknown).</returns>
    public int GetUpgradeLevel(string id)
    {
        if (string.IsNullOrEmpty(id))
        {
            return 0;
        }

        return purchasedLevels.TryGetValue(id, out int level) ? level : 0;
    }

    /// <summary>
    /// Returns the stat value corresponding to the current purchased level of the upgrade,
    /// or <paramref name="defaultValue"/> if the upgrade is at level 0 or not found.
    /// </summary>
    /// <param name="id">Unique upgrade identifier.</param>
    /// <param name="defaultValue">Fallback value returned when upgrade level is 0 or invalid.</param>
    /// <returns>The configured level value or <paramref name="defaultValue"/>.</returns>
    public float GetUpgradeValue(string id, float defaultValue)
    {
        int currentLevel = GetUpgradeLevel(id);
        if (currentLevel <= 0)
        {
            return defaultValue;
        }

        UpgradeDefinition definition = GetUpgradeDefinition(id);
        if (definition == null || definition.valuePerLevel == null)
        {
            return defaultValue;
        }

        int index = currentLevel - 1;
        if (index < 0 || index >= definition.valuePerLevel.Length)
        {
            return defaultValue;
        }

        return definition.valuePerLevel[index];
    }

    /// <summary>
    /// Attempts to purchase the next level of the specified upgrade using <see cref="CurrencyManager"/>.
    /// Deducts coins, increments level, saves to <see cref="PlayerPrefs"/>, and fires <see cref="OnUpgradePurchased"/>.
    /// </summary>
    /// <param name="id">Unique upgrade identifier.</param>
    /// <returns>True if the upgrade was purchased; otherwise false.</returns>
    public bool PurchaseUpgrade(string id)
    {
        if (!CanAffordUpgrade(id))
        {
            return false;
        }

        int cost = GetUpgradeCost(id);
        if (cost < 0 || CurrencyManager.Instance == null)
        {
            return false;
        }

        if (!CurrencyManager.Instance.SpendCoins(cost))
        {
            return false;
        }

        int nextLevel = GetUpgradeLevel(id) + 1;
        purchasedLevels[id] = nextLevel;

        SaveUpgrade(id);
        OnUpgradePurchased?.Invoke(id);
        return true;
    }

    /// <summary>
    /// Checks whether the upgrade exists, is not at max level, and the player has enough coins
    /// in <see cref="CurrencyManager.TotalCoins"/> to buy the next level.
    /// </summary>
    /// <param name="id">Unique upgrade identifier.</param>
    /// <returns>True if the next level can be purchased; otherwise false.</returns>
    public bool CanAffordUpgrade(string id)
    {
        if (IsMaxLevel(id))
        {
            return false;
        }

        int cost = GetUpgradeCost(id);
        if (cost < 0 || CurrencyManager.Instance == null)
        {
            return false;
        }

        return CurrencyManager.Instance.TotalCoins >= cost;
    }

    /// <summary>
    /// Gets the coin cost for the next level of the specified upgrade.
    /// </summary>
    /// <param name="id">Unique upgrade identifier.</param>
    /// <returns>The cost of the next level, or -1 if maxed out or not found.</returns>
    public int GetUpgradeCost(string id)
    {
        UpgradeDefinition definition = GetUpgradeDefinition(id);
        if (definition == null || IsMaxLevel(id))
        {
            return -1;
        }

        int currentLevel = GetUpgradeLevel(id);
        if (definition.costPerLevel == null || currentLevel < 0 || currentLevel >= definition.costPerLevel.Length)
        {
            return -1;
        }

        return definition.costPerLevel[currentLevel];
    }

    /// <summary>
    /// Returns the list of all configured upgrade definitions.
    /// </summary>
    /// <returns>The configured <see cref="UpgradeDefinition"/> list.</returns>
    public List<UpgradeDefinition> GetAllUpgrades()
    {
        return upgrades;
    }

    /// <summary>
    /// Checks whether the specified upgrade has reached its configured <see cref="UpgradeDefinition.maxLevel"/>.
    /// </summary>
    /// <param name="id">Unique upgrade identifier.</param>
    /// <returns>True if maxed out; false if not maxed or if the upgrade definition is missing.</returns>
    public bool IsMaxLevel(string id)
    {
        UpgradeDefinition definition = GetUpgradeDefinition(id);
        if (definition == null)
        {
            return false;
        }

        return GetUpgradeLevel(id) >= definition.maxLevel;
    }

    /// <summary>
    /// Calculates the total number of coins spent across all currently purchased upgrade levels.
    /// </summary>
    public int GetTotalSpentCoins()
    {
        if (upgrades == null)
        {
            return 0;
        }

        int total = 0;
        foreach (UpgradeDefinition definition in upgrades)
        {
            if (definition == null || string.IsNullOrEmpty(definition.id) || definition.costPerLevel == null)
            {
                continue;
            }

            int level = GetUpgradeLevel(definition.id);
            int maxIndex = Mathf.Min(level, definition.costPerLevel.Length);
            for (int i = 0; i < maxIndex; i++)
            {
                total += Mathf.Max(0, definition.costPerLevel[i]);
            }
        }

        return total;
    }

    /// <summary>
    /// Resets all purchased upgrades back to level 0 and refunds 100% of spent coins
    /// to <see cref="CurrencyManager"/>.
    /// </summary>
    /// <returns>The total number of coins refunded.</returns>
    public int RefundAllUpgrades()
    {
        if (upgrades == null)
        {
            return 0;
        }

        int refundAmount = GetTotalSpentCoins();

        foreach (UpgradeDefinition definition in upgrades)
        {
            if (definition == null || string.IsNullOrEmpty(definition.id))
            {
                continue;
            }

            purchasedLevels[definition.id] = 0;
            SaveUpgrade(definition.id);
        }

        PlayerPrefs.Save();

        if (refundAmount > 0 && CurrencyManager.Instance != null)
        {
            CurrencyManager.Instance.AddCoin(refundAmount);
        }

        OnUpgradesRefunded?.Invoke(refundAmount);
        return refundAmount;
    }

    #endregion

    #region Persistence

    /// <summary>
    /// Loads saved upgrade levels from <see cref="PlayerPrefs"/> for all configured upgrades.
    /// </summary>
    private void LoadUpgrades()
    {
        purchasedLevels.Clear();

        if (upgrades == null)
        {
            return;
        }

        for (int i = 0; i < upgrades.Count; i++)
        {
            UpgradeDefinition definition = upgrades[i];
            if (definition == null || string.IsNullOrEmpty(definition.id))
            {
                continue;
            }

            int savedLevel = PlayerPrefs.GetInt(GetPrefsKey(definition.id), 0);
            int clampedLevel = Mathf.Clamp(savedLevel, 0, Mathf.Max(0, definition.maxLevel));
            purchasedLevels[definition.id] = clampedLevel;
        }
    }

    /// <summary>
    /// Persists the current purchased level of the specified upgrade to <see cref="PlayerPrefs"/>.
    /// </summary>
    /// <param name="id">Unique upgrade identifier.</param>
    private void SaveUpgrade(string id)
    {
        if (string.IsNullOrEmpty(id))
        {
            return;
        }

        PlayerPrefs.SetInt(GetPrefsKey(id), GetUpgradeLevel(id));
        PlayerPrefs.Save();
    }

    #endregion

    #region Private Helpers

    private UpgradeDefinition GetUpgradeDefinition(string id)
    {
        if (string.IsNullOrEmpty(id) || upgrades == null)
        {
            return null;
        }

        for (int i = 0; i < upgrades.Count; i++)
        {
            UpgradeDefinition definition = upgrades[i];
            if (definition != null && definition.id == id)
            {
                return definition;
            }
        }

        return null;
    }

    private static string GetPrefsKey(string id)
    {
        return UpgradePrefsKeyPrefix + id;
    }

    #endregion
}
