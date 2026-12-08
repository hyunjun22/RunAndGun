using UnityEngine;

public class StoreUI : MonoBehaviour
{
    [System.Serializable]
    sealed class Category
    {
        public GameObject options;
        public GameObject highlight;
    }

    [SerializeField] PlayerBaseStats baseStats;
    [SerializeField] Category[] categories = System.Array.Empty<Category>();
    [SerializeField] UnityEngine.UI.Button firstCategoryButton;
    [SerializeField] GameObject descriptionPanel;
    [SerializeField] UnityEngine.UI.Button upgradeButton;
    [SerializeField] UnityEngine.UI.Button cancelButton;
    [SerializeField] UnityEngine.UI.Text nameText;
    [SerializeField] UnityEngine.UI.Text descriptionText;
    [SerializeField] UnityEngine.UI.Text recentStateText;
    [SerializeField] UnityEngine.UI.Text upgradeStateText;
    [SerializeField] UnityEngine.UI.Text spentGoldText;

    StoreUpgradeData selectedUpgrade;
    UnityEngine.UI.Text buttonText;
    string upgradeButtonLabel;
    UnityEngine.UI.Text recentStateHeading;
    string statHeading;

    void Awake()
    {
        if (upgradeButton != null)
        {
            buttonText = upgradeButton.GetComponentInChildren<UnityEngine.UI.Text>(true);
            upgradeButtonLabel = buttonText != null ? buttonText.text : string.Empty;
            upgradeButton.onClick.AddListener(PurchaseSelectedUpgrade);
        }
        if (cancelButton != null) cancelButton.onClick.AddListener(CloseDescription);
        if (recentStateText != null && recentStateText.transform.childCount > 0)
        {
            recentStateHeading = recentStateText.transform.GetChild(0).GetComponent<UnityEngine.UI.Text>();
            if (recentStateHeading != null) statHeading = recentStateHeading.text;
        }
    }

    void OnEnable()
    {
        GameProgress.GoldChanged += OnGoldChanged;
        SelectCategory(0);
        if (firstCategoryButton != null && UnityEngine.EventSystems.EventSystem.current != null)
            UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(firstCategoryButton.gameObject);
    }

    void OnDisable()
    {
        GameProgress.GoldChanged -= OnGoldChanged;
        CloseDescription();
    }

    void OnDestroy()
    {
        if (upgradeButton != null) upgradeButton.onClick.RemoveListener(PurchaseSelectedUpgrade);
        if (cancelButton != null) cancelButton.onClick.RemoveListener(CloseDescription);
    }

    public void ShowUpgrade(StoreUpgradeData data)
    {
        if (data == null || !data.IsValid || baseStats == null || !gameObject.activeInHierarchy) return;
        selectedUpgrade = data;
        RefreshDescription();
        descriptionPanel.SetActive(true);
    }

    public void SelectCategory(int index)
    {
        CloseDescription();
        for (int i = 0; i < categories.Length; i++)
        {
            bool selected = i == index;
            categories[i].options.SetActive(selected);
            categories[i].highlight.SetActive(selected);
        }
    }

    public void CloseDescription()
    {
        selectedUpgrade = null;
        if (descriptionPanel != null) descriptionPanel.SetActive(false);
        if (upgradeButton != null) upgradeButton.interactable = false;
    }

    public void PurchaseSelectedUpgrade()
    {
        if (selectedUpgrade == null || descriptionPanel == null || !descriptionPanel.activeInHierarchy) return;
        var upgrade = selectedUpgrade;
        int previousLevel = GameProgress.GetUpgradeLevel(upgrade.Id);
        if (GameProgress.BuyUpgrade(upgrade) && upgrade.Type != UpgradeType.MoveSpeed &&
            GameProgress.GetUpgradeLevel(upgrade.Id) > previousLevel)
            GameAudio.PlayWeaponUpgrade();
        RefreshDescription();
    }

    void OnGoldChanged(int amount) { RefreshDescription(); }

    void RefreshDescription()
    {
        if (selectedUpgrade == null || baseStats == null) return;
        nameText.text = selectedUpgrade.UpgradeName;
        descriptionText.text = selectedUpgrade.Description;

        if (selectedUpgrade is WeaponUpgradeData weapon)
        {
            RefreshWeaponDescription(weapon);
            return;
        }

        bool completed = GameProgress.IsUpgradeComplete(selectedUpgrade);
        if (recentStateHeading != null) recentStateHeading.text = statHeading;
        upgradeStateText.gameObject.SetActive(!completed);
        float current = GameProgress.GetWeaponStat(selectedUpgrade.Type, baseStats.GetStat(selectedUpgrade.Type), selectedUpgrade.TargetWeapon);
        recentStateText.text = current.ToString("0.##");
        upgradeStateText.text = (current + selectedUpgrade.IncreasePerLevel).ToString("0.##");
        spentGoldText.text = completed ? string.Empty : $"{selectedUpgrade.Cost:N0} G";
        if (buttonText != null)
        {
            if (completed)
                buttonText.text = "강화 완료";
            else
                buttonText.text = GameProgress.OwnsWeapon(selectedUpgrade.TargetWeapon) ? upgradeButtonLabel : "무기 구매 필요";
        }
        upgradeButton.interactable = GameProgress.CanBuyUpgrade(selectedUpgrade);
    }

    void RefreshWeaponDescription(WeaponUpgradeData weapon)
    {
        bool equipped = GameProgress.EquippedWeaponId == weapon.Id;
        bool owned = GameProgress.OwnsWeapon(weapon);
        if (recentStateHeading != null) recentStateHeading.text = "보유 상태";
        recentStateText.text = equipped ? "장착 중" : owned ? "보유 중" : "미보유";
        upgradeStateText.gameObject.SetActive(false);
        spentGoldText.text = owned ? string.Empty : $"{weapon.Cost:N0} G";
        if (buttonText != null)
            buttonText.text = equipped ? "장착 중" : owned ? "장착" : "구매 후 장착";
        upgradeButton.interactable = GameProgress.CanBuyUpgrade(weapon);
    }
}
