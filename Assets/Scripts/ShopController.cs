using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Controls the upgrade shop UI panel, supporting both individual upgrade buttons
/// placed in the scene and optional dynamic entry spawning, updating player coin
/// balances, and starting new runs.
/// </summary>
public class ShopController : MonoBehaviour
{
    [Serializable]
    public class UpgradeButtonSlot
    {
        [Tooltip("Upgrade ID matching UpgradeManager (e.g. max_health, health_drain, flashlight_battery, flashlight_range, move_speed, coin_magnet).")]
        public string upgradeId;

        [Tooltip("Individual UI Button in the shop for this upgrade.")]
        public Button button;

        [Tooltip("Optional TMP text on the button. If left empty, the first TextMeshProUGUI child of the button is used.")]
        public TextMeshProUGUI labelText;
    }

    [Header("Individual Upgrade Buttons")]
    [Tooltip("Assign individual upgrade buttons placed in a row/line on the ShopPanel.")]
    [SerializeField] private List<UpgradeButtonSlot> upgradeButtons = new List<UpgradeButtonSlot>();

    [Header("Optional Dynamic List (Leave Empty for Individual Buttons)")]
    [SerializeField] private Transform upgradeListContent;
    [SerializeField] private GameObject upgradeEntryPrefab;

    [Header("UI References")]
    [SerializeField] private TextMeshProUGUI playerCoinsText;
    [SerializeField] private Button startRunButton;
    [SerializeField] private Button refundAllButton;

    private bool _isSubscribedToCurrency;
    private bool _buttonsInitialized;
    private bool _autoRowBuilt;
    private TextMeshProUGUI _autoRefundLabel;

    private void Awake()
    {
        if (startRunButton != null)
        {
            startRunButton.onClick.AddListener(OnStartRunClicked);
        }

        if (refundAllButton != null)
        {
            refundAllButton.onClick.AddListener(OnRefundAllClicked);
        }

        InitializeIndividualButtons();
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

        if (refundAllButton != null)
        {
            refundAllButton.onClick.RemoveListener(OnRefundAllClicked);
        }
    }

    /// <summary>
    /// Rebuilds the shop upgrade list and refreshes the player's displayed coin balance.
    /// </summary>
    public void RefreshShop()
    {
        int totalCoins = CurrencyManager.Instance != null ? CurrencyManager.Instance.TotalCoins : 0;
        UpdatePlayerCoinsText(totalCoins);

        if (!HasAssignedButtons() && upgradeEntryPrefab == null)
        {
            BuildAutoUpgradeRow();
        }

        if (refundAllButton == null)
        {
            BuildAutoRefundButton();
        }

        RefreshIndividualButtons();
        RefreshRefundButton();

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

    private void InitializeIndividualButtons()
    {
        if (_buttonsInitialized || upgradeButtons == null)
        {
            return;
        }

        _buttonsInitialized = true;

        foreach (UpgradeButtonSlot slot in upgradeButtons)
        {
            if (slot == null || slot.button == null || string.IsNullOrEmpty(slot.upgradeId))
            {
                continue;
            }

            string id = slot.upgradeId;
            slot.button.onClick.AddListener(() =>
            {
                if (UpgradeManager.Instance != null && UpgradeManager.Instance.PurchaseUpgrade(id))
                {
                    AudioManager.Instance?.PlayUpgradePurchase();
                }

                RefreshShop();
            });
        }
    }

    private void RefreshIndividualButtons()
    {
        if (upgradeButtons == null || UpgradeManager.Instance == null)
        {
            return;
        }

        var allUpgrades = UpgradeManager.Instance.GetAllUpgrades();

        foreach (UpgradeButtonSlot slot in upgradeButtons)
        {
            if (slot == null || slot.button == null || string.IsNullOrEmpty(slot.upgradeId))
            {
                continue;
            }

            UpgradeManager.UpgradeDefinition def = allUpgrades?.Find(u => u != null && u.id == slot.upgradeId);
            string displayName = def != null ? def.displayName : slot.upgradeId;
            int currentLevel = UpgradeManager.Instance.GetUpgradeLevel(slot.upgradeId);
            int maxLevel = def != null ? def.maxLevel : 0;
            bool isMax = UpgradeManager.Instance.IsMaxLevel(slot.upgradeId);
            int cost = UpgradeManager.Instance.GetUpgradeCost(slot.upgradeId);

            slot.button.interactable = !isMax && UpgradeManager.Instance.CanAffordUpgrade(slot.upgradeId);

            TextMeshProUGUI label = slot.labelText != null
                ? slot.labelText
                : slot.button.GetComponentInChildren<TextMeshProUGUI>();

            if (label != null)
            {
                string costLabel = isMax ? "MAX" : $"{cost} coins";
                label.text = maxLevel > 0
                    ? $"{displayName}\nLv {currentLevel}/{maxLevel} - {costLabel}"
                    : $"{displayName}\n{costLabel}";
            }
        }
    }

    private bool HasAssignedButtons()
    {
        if (upgradeButtons == null)
        {
            return false;
        }

        foreach (UpgradeButtonSlot slot in upgradeButtons)
        {
            if (slot != null && slot.button != null)
            {
                return true;
            }
        }

        return false;
    }

    private void BuildAutoUpgradeRow()
    {
        if (_autoRowBuilt || UpgradeManager.Instance == null)
        {
            return;
        }

        var allUpgrades = UpgradeManager.Instance.GetAllUpgrades();
        if (allUpgrades == null || allUpgrades.Count == 0)
        {
            return;
        }

        _autoRowBuilt = true;

        GameObject rowObj = new GameObject("AutoUpgradesRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        RectTransform rowRect = rowObj.GetComponent<RectTransform>();
        rowRect.SetParent(transform, false);
        rowRect.anchorMin = new Vector2(0.05f, 0.38f);
        rowRect.anchorMax = new Vector2(0.95f, 0.62f);
        rowRect.offsetMin = Vector2.zero;
        rowRect.offsetMax = Vector2.zero;

        HorizontalLayoutGroup layout = rowObj.GetComponent<HorizontalLayoutGroup>();
        layout.spacing = 14f;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = true;

        if (upgradeButtons == null)
        {
            upgradeButtons = new List<UpgradeButtonSlot>();
        }
        else
        {
            upgradeButtons.Clear();
        }

        foreach (UpgradeManager.UpgradeDefinition upgrade in allUpgrades)
        {
            if (upgrade == null || string.IsNullOrEmpty(upgrade.id))
            {
                continue;
            }

            GameObject btnObj = new GameObject($"UpgradeBtn_{upgrade.id}", typeof(RectTransform), typeof(Image), typeof(Button));
            btnObj.transform.SetParent(rowRect, false);

            Image bg = btnObj.GetComponent<Image>();
            bg.color = new Color(0.16f, 0.18f, 0.22f, 0.95f);

            Button btn = btnObj.GetComponent<Button>();
            ColorBlock colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(0.85f, 0.9f, 1f, 1f);
            colors.pressedColor = new Color(0.7f, 0.75f, 0.85f, 1f);
            colors.disabledColor = new Color(0.45f, 0.45f, 0.45f, 0.6f);
            btn.colors = colors;

            GameObject textObj = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            RectTransform textRect = textObj.GetComponent<RectTransform>();
            textRect.SetParent(btnObj.transform, false);
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(10f, 10f);
            textRect.offsetMax = new Vector2(-10f, -10f);

            TextMeshProUGUI tmp = textObj.GetComponent<TextMeshProUGUI>();
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = 12f;
            tmp.fontSizeMax = 22f;

            upgradeButtons.Add(new UpgradeButtonSlot
            {
                upgradeId = upgrade.id,
                button = btn,
                labelText = tmp
            });
        }

        _buttonsInitialized = false;
        InitializeIndividualButtons();
    }

    private void BuildAutoRefundButton()
    {
        GameObject btnObj = new GameObject("AutoRefundAllButton", typeof(RectTransform), typeof(Image), typeof(Button));
        RectTransform rect = btnObj.GetComponent<RectTransform>();
        rect.SetParent(transform, false);
        rect.anchorMin = new Vector2(0.38f, 0.25f);
        rect.anchorMax = new Vector2(0.62f, 0.33f);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        Image bg = btnObj.GetComponent<Image>();
        bg.color = new Color(0.45f, 0.16f, 0.16f, 0.95f);

        Button btn = btnObj.GetComponent<Button>();
        ColorBlock colors = btn.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1f, 0.85f, 0.85f, 1f);
        colors.pressedColor = new Color(0.85f, 0.7f, 0.7f, 1f);
        colors.disabledColor = new Color(0.45f, 0.45f, 0.45f, 0.6f);
        btn.colors = colors;
        btn.onClick.AddListener(OnRefundAllClicked);

        GameObject textObj = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        RectTransform textRect = textObj.GetComponent<RectTransform>();
        textRect.SetParent(btnObj.transform, false);
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(8f, 4f);
        textRect.offsetMax = new Vector2(-8f, -4f);

        TextMeshProUGUI tmp = textObj.GetComponent<TextMeshProUGUI>();
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.white;
        tmp.textWrappingMode = TextWrappingModes.Normal;
        tmp.enableAutoSizing = true;
        tmp.fontSizeMin = 12f;
        tmp.fontSizeMax = 20f;

        refundAllButton = btn;
        _autoRefundLabel = tmp;
    }

    private void RefreshRefundButton()
    {
        if (refundAllButton == null)
        {
            return;
        }

        int spent = UpgradeManager.Instance != null ? UpgradeManager.Instance.GetTotalSpentCoins() : 0;
        refundAllButton.interactable = spent > 0;

        TextMeshProUGUI label = _autoRefundLabel != null
            ? _autoRefundLabel
            : refundAllButton.GetComponentInChildren<TextMeshProUGUI>();

        if (label != null)
        {
            label.text = spent > 0 ? $"Refund All (+{spent} coins)" : "Refund All";
        }
    }

    private void OnRefundAllClicked()
    {
        if (UpgradeManager.Instance != null && UpgradeManager.Instance.RefundAllUpgrades() > 0)
        {
            AudioManager.Instance?.PlayButtonClick();
        }

        RefreshShop();
    }

    private static void OnStartRunClicked()
    {
        GameManager.Instance?.StartRun();
    }
}
