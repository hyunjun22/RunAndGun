using UnityEngine;

public class StoreUI : MonoBehaviour
{
    [SerializeField] PlayerBaseStats baseStats;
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
        CloseDescription();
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

    public void CloseDescription()
    {
        selectedUpgrade = null;
        if (descriptionPanel != null) descriptionPanel.SetActive(false);
        if (upgradeButton != null) upgradeButton.interactable = false;
    }

    public void PurchaseSelectedUpgrade()
    {
        if (selectedUpgrade == null || descriptionPanel == null || !descriptionPanel.activeInHierarchy) return;
        GameProgress.BuyUpgrade(selectedUpgrade);
        RefreshDescription();
    }

    public void EquipDefaultWeapon()
    {
        GameProgress.EquipDefaultWeapon();
        CloseDescription();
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

        if (recentStateHeading != null) recentStateHeading.text = statHeading;
        upgradeStateText.gameObject.SetActive(true);
        float current = baseStats.GetStat(selectedUpgrade.Type) + GameProgress.GetStatBonus(selectedUpgrade.Type);
        recentStateText.text = current.ToString("0.##");
        upgradeStateText.text = (current + selectedUpgrade.IncreasePerLevel).ToString("0.##");
        spentGoldText.text = $"{selectedUpgrade.Cost:N0} G";
        if (buttonText != null) buttonText.text = upgradeButtonLabel;
        upgradeButton.interactable = selectedUpgrade.IsValid && GameProgress.Gold >= selectedUpgrade.Cost;
    }

    void RefreshWeaponDescription(WeaponUpgradeData weapon)
    {
        bool equipped = GameProgress.EquippedWeaponId == weapon.Id;
        bool owned = GameProgress.GetUpgradeLevel(weapon.Id) > 0;
        if (recentStateHeading != null) recentStateHeading.text = "보유 상태";
        recentStateText.text = equipped ? "장착 중" : owned ? "보유 중" : "미보유";
        upgradeStateText.gameObject.SetActive(false);
        spentGoldText.text = owned ? string.Empty : $"{weapon.Cost:N0} G";
        if (buttonText != null)
            buttonText.text = equipped ? "장착 중" : owned ? "장착" : "구매 후 장착";
        upgradeButton.interactable = !equipped && (owned || GameProgress.Gold >= weapon.Cost);
    }
}
