using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Controls the upgrade shop UI panel, dynamically populating upgrade entries from
/// <see cref="UpgradeManager"/>, updating player coin balances, and starting new runs.
/// </summary>
public class ShopController : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private Transform upgradeListContent;
    [SerializeField] private GameObject upgradeEntryPrefab;
    [SerializeField] private TextMeshProUGUI playerCoinsText;
    [SerializeField] private Button startRunButton;

    private bool _isSubscribedToCurrency;

    private void Awake()
    {
        if (startRunButton != null)
        {
            startRunButton.onClick.AddListener(OnStartRunClicked);
        }
    }

    private void OnEnable()
    {
        if (CurrencyManager.Instance != null)
        {
            CurrencyManager.Instance.OnCoinsChanged += UpdatePlayerCoinsText;
            _isSubscribedToCurrency = true;
            UpdatePlayerCoinsText(CurrencyManager.Instance.TotalCoins);
        }
        else
        {
            UpdatePlayerCoinsText(0);
        }
    }

    private void OnDisable()
    {
        if (_isSubscribedToCurrency && CurrencyManager.Instance != null)
        {
            CurrencyManager.Instance.OnCoinsChanged -= UpdatePlayerCoinsText;
        }
        _isSubscribedToCurrency = false;
    }

    private void OnDestroy()
    {
        if (startRunButton != null)
        {
            startRunButton.onClick.RemoveListener(OnStartRunClicked);
        }
    }

    /// <summary>
    /// Rebuilds the shop upgrade list and refreshes the player's displayed coin balance.
    /// </summary>
    public void RefreshShop()
    {
        int totalCoins = CurrencyManager.Instance != null ? CurrencyManager.Instance.TotalCoins : 0;
        UpdatePlayerCoinsText(totalCoins);

        if (upgradeListContent == null)
        {
            return;
        }

        // Clear existing upgrade entry UI elements before repopulating.
        for (int i = upgradeListContent.childCount - 1; i >= 0; i--)
        {
            Destroy(upgradeListContent.GetChild(i).gameObject);
        }

        if (upgradeEntryPrefab == null || UpgradeManager.Instance == null)
        {
            return;
        }

        var upgrades = UpgradeManager.Instance.GetAllUpgrades();
        if (upgrades == null)
        {
            return;
        }

        foreach (UpgradeManager.UpgradeDefinition upgrade in upgrades)
        {
            if (upgrade == null)
            {
                continue;
            }

            GameObject entryObj = Instantiate(upgradeEntryPrefab, upgradeListContent);
            PopulateUpgradeEntry(entryObj.transform, upgrade);
        }
    }

    /// <summary>
    /// Binds an instantiated upgrade entry prefab's UI components to the given <see cref="UpgradeManager.UpgradeDefinition"/>.
    /// </summary>
    /// <param name="entryRoot">Root transform of the instantiated upgrade entry.</param>
    /// <param name="upgrade">Upgrade metadata to display.</param>
    private void PopulateUpgradeEntry(Transform entryRoot, UpgradeManager.UpgradeDefinition upgrade)
    {
        string upgradeId = upgrade.id;

        TextMeshProUGUI nameText = FindChildComponent<TextMeshProUGUI>(entryRoot, "NameText");
        TextMeshProUGUI descriptionText = FindChildComponent<TextMeshProUGUI>(entryRoot, "DescriptionText");
        TextMeshProUGUI levelText = FindChildComponent<TextMeshProUGUI>(entryRoot, "LevelText");
        TextMeshProUGUI costText = FindChildComponent<TextMeshProUGUI>(entryRoot, "CostText");
        Button purchaseButton = FindChildComponent<Button>(entryRoot, "PurchaseButton");

        if (nameText != null)
        {
            nameText.text = upgrade.displayName;
        }

        if (descriptionText != null)
        {
            descriptionText.text = upgrade.description;
        }

        int currentLevel = UpgradeManager.Instance.GetUpgradeLevel(upgradeId);
        if (levelText != null)
        {
            levelText.text = $"Level {currentLevel} / {upgrade.maxLevel}";
        }

        bool isMaxLevel = UpgradeManager.Instance.IsMaxLevel(upgradeId);

        if (isMaxLevel)
        {
            if (costText != null)
            {
                costText.text = "MAX";
            }

            if (purchaseButton != null)
            {
                purchaseButton.interactable = false;
            }
        }
        else
        {
            int cost = UpgradeManager.Instance.GetUpgradeCost(upgradeId);
            if (costText != null)
            {
                costText.text = $"{cost} coins";
            }

            if (purchaseButton != null)
            {
                purchaseButton.interactable = UpgradeManager.Instance.CanAffordUpgrade(upgradeId);
                purchaseButton.onClick.AddListener(() =>
                {
                    UpgradeManager.Instance.PurchaseUpgrade(upgradeId);
                    RefreshShop();
                });
            }
        }
    }

    /// <summary>
    /// Updates the player's total coin text in the shop header.
    /// </summary>
    /// <param name="totalCoins">Current total coins owned by the player.</param>
    private void UpdatePlayerCoinsText(int totalCoins)
    {
        if (playerCoinsText != null)
        {
            playerCoinsText.text = totalCoins.ToString();
        }
    }

    /// <summary>
    /// Searches direct and nested children of <paramref name="parent"/> for a named object
    /// and returns component <typeparamref name="T"/> if found.
    /// </summary>
    private static T FindChildComponent<T>(Transform parent, string childName) where T : Component
    {
        Transform direct = parent.Find(childName);
        if (direct != null)
        {
            return direct.GetComponent<T>();
        }

        foreach (Transform child in parent)
        {
            if (child.name == childName)
            {
                T component = child.GetComponent<T>();
                if (component != null)
                {
                    return component;
                }
            }

            T nested = FindChildComponent<T>(child, childName);
            if (nested != null)
            {
                return nested;
            }
        }

        return null;
    }

    private static void OnStartRunClicked()
    {
        GameManager.Instance?.StartRun();
    }
}
