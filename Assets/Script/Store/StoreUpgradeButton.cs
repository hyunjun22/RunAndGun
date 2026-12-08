using UnityEngine;

[RequireComponent(typeof(UnityEngine.UI.Button))]
public class StoreUpgradeButton : MonoBehaviour
{
    [SerializeField] StoreUpgradeData upgradeData;
    [SerializeField] UnityEngine.UI.Image equippedBorder;
    [SerializeField] TMPro.TMP_Text priceLabel;
    [SerializeField] int categoryIndex = -1;

    void OnEnable()
    {
        GetComponent<UnityEngine.UI.Button>().onClick.AddListener(ShowDescription);
        if (equippedBorder == null && priceLabel == null)
            return;

        GameProgress.GoldChanged += RefreshStatus;
        RefreshStatus(GameProgress.Gold);
    }

    void OnDisable()
    {
        GetComponent<UnityEngine.UI.Button>().onClick.RemoveListener(ShowDescription);
        GameProgress.GoldChanged -= RefreshStatus;
    }

    void RefreshStatus(int _)
    {
        if (equippedBorder != null)
            equippedBorder.enabled = upgradeData is WeaponUpgradeData weapon &&
                GameProgress.EquippedWeaponId == weapon.Id;

        if (priceLabel != null && upgradeData != null)
            priceLabel.text = GameProgress.IsUpgradeComplete(upgradeData) ? "강화 완료" : $"{upgradeData.Cost:N0} G";
    }

    void ShowDescription()
    {
        var store = GetComponentInParent<StoreUI>();
        if (store == null) return;

        if (categoryIndex >= 0) store.SelectCategory(categoryIndex);
        store.ShowUpgrade(upgradeData);
    }
}
