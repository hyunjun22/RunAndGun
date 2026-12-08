using UnityEngine;

[CreateAssetMenu(fileName = "StoreUpgrade", menuName = "Upgrade/Store Upgrade")]
public class StoreUpgradeData : ScriptableObject
{
    [Tooltip("Use a unique ID for each upgrade. Copies sharing an ID share their level.")]
    [SerializeField] string id;
    [SerializeField] string upgradeName;
    [SerializeField, TextArea] string description;
    [SerializeField] UpgradeType type;
    [Tooltip("Leave empty for pistol and movement-speed upgrades.")]
    [SerializeField] WeaponUpgradeData targetWeapon;
    [SerializeField, Min(0.01f)] float increasePerLevel = 1f;
    [SerializeField, Min(0)] int cost = 100;

    public string Id => id;
    public string UpgradeName => upgradeName;
    public string Description => (description ?? "").Replace("{Value}", increasePerLevel.ToString("0.##"));
    public UpgradeType Type => type;
    public WeaponUpgradeData TargetWeapon => targetWeapon;
    public float IncreasePerLevel => increasePerLevel;
    public int Cost => cost;
    protected bool HasValidPrice => !string.IsNullOrWhiteSpace(id) && cost >= 0;
    public virtual bool IsValid => HasValidPrice && increasePerLevel > 0f && (type switch
    {
        UpgradeType.MoveSpeed => targetWeapon == null,
        UpgradeType.Damage or UpgradeType.AttackSpeed => targetWeapon == null || targetWeapon.IsValid,
        UpgradeType.Pierce => targetWeapon != null && targetWeapon.IsValid &&
            increasePerLevel == Mathf.Floor(increasePerLevel),
        _ => false
    });
}
