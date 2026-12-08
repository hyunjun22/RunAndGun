using UnityEngine;

[CreateAssetMenu(fileName = "WeaponUpgrade", menuName = "Upgrade/Weapon Upgrade")]
public sealed class WeaponUpgradeData : StoreUpgradeData
{
    [Header("Weapon")]
    [SerializeField] Sprite weaponSprite;
    [SerializeField] AudioClip shotSound;
    [SerializeField] Vector2 muzzleOffset;
    [SerializeField, Min(1)] int projectilesPerShot = 1;
    [SerializeField, Range(0f, 180f)] float volleySpread;
    [SerializeField, Range(0f, 1f)] float pelletScatter;
    [SerializeField, Range(0f, 180f)] float aimSpread;
    [SerializeField, Min(.01f)] float attackRateMultiplier = 1f;
    [SerializeField, Min(.01f)] float projectileSpeedMultiplier = 1f;
    [SerializeField, Min(.01f)] float projectileDamageMultiplier = 1f;
    [SerializeField, Min(.1f)] float projectileRange = 20f;

    public Sprite WeaponSprite => weaponSprite;
    public AudioClip ShotSound => shotSound;
    public Vector2 MuzzleOffset => muzzleOffset;
    public int ProjectilesPerShot => projectilesPerShot;
    public float VolleySpread => volleySpread;
    public float PelletScatter => pelletScatter;
    public float AimSpread => aimSpread;
    public float AttackRateMultiplier => attackRateMultiplier;
    public float ProjectileSpeedMultiplier => projectileSpeedMultiplier;
    public float ProjectileDamageMultiplier => projectileDamageMultiplier;
    public float ProjectileRange => projectileRange;

    public float GetStatMultiplier(UpgradeType type)
    {
        return type switch
        {
            UpgradeType.Damage => ProjectileDamageMultiplier,
            UpgradeType.AttackSpeed => AttackRateMultiplier,
            _ => 1f
        };
    }

    public override bool IsValid => HasValidPrice && weaponSprite != null &&
        projectilesPerShot > 0 && attackRateMultiplier > 0f && projectileSpeedMultiplier > 0f &&
        projectileDamageMultiplier > 0f && projectileRange > 0f;
}
