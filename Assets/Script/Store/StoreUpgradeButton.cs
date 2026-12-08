using UnityEngine;

[RequireComponent(typeof(UnityEngine.UI.Button))]
public class StoreUpgradeButton : MonoBehaviour
{
    [SerializeField] StoreUpgradeData upgradeData;
    [SerializeField] UnityEngine.UI.Image equippedBorder;
    [SerializeField] int categoryIndex = -1;

    void OnEnable()
    {
        GetComponent<UnityEngine.UI.Button>().onClick.AddListener(ShowDescription);
        if (equippedBorder == null)
            return;

        GameProgress.GoldChanged += RefreshEquippedBorder;
        RefreshEquippedBorder(GameProgress.Gold);
    }

    void OnDisable()
    {
        GetComponent<UnityEngine.UI.Button>().onClick.RemoveListener(ShowDescription);
        GameProgress.GoldChanged -= RefreshEquippedBorder;
    }

    void RefreshEquippedBorder(int _)
    {
        equippedBorder.enabled = upgradeData is WeaponUpgradeData weapon &&
            GameProgress.EquippedWeaponId == weapon.Id;
    }

    void ShowDescription()
    {
        var store = GetComponentInParent<StoreUI>();
        if (store == null) return;

        if (categoryIndex >= 0) store.SelectCategory(categoryIndex);
        store.ShowUpgrade(upgradeData);
    }
}
