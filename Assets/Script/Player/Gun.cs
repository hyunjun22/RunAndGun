using UnityEngine;
using UnityEngine.InputSystem;

public class Gun : MonoBehaviour
{
    [SerializeField] ObjectPoolingManager ObjPoolManager;
    [SerializeField] Transform Muzzle;
    [SerializeField] PlayerStats playerStats;
    [SerializeField, Range(0f, 90f)] float angleBetweenBullets = 15f;
    [SerializeField, Range(0f, 180f)] float maxSpreadAngle = 90f;
    [SerializeField] WeaponUpgradeData[] weaponUpgrades = System.Array.Empty<WeaponUpgradeData>();

    SpriteRenderer spriteRenderer;
    WeaponUpgradeData equippedWeapon;
    float nextAttackTime;

    public float AttackRate => playerStats.GetAttackSpeed(equippedWeapon);
    public float ProjectileDamage => playerStats.GetDamage(equippedWeapon);

    void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        foreach (var weapon in weaponUpgrades)
        {
            if (weapon == null || !weapon.IsValid || weapon.Id != GameProgress.EquippedWeaponId)
                continue;

            equippedWeapon = weapon;
            spriteRenderer.sprite = weapon.WeaponSprite;
            break;
        }
    }

    void Update()
    {
        if (Time.timeScale == 0f)
            return;

        var mouse = Mouse.current;
        var camera = Camera.main;
        if (mouse == null || camera == null)
            return;

        Vector2 aim = camera.ScreenToWorldPoint(mouse.position.ReadValue()) - transform.position;
        if (aim.sqrMagnitude > 0f)
            transform.right = aim.normalized;
        spriteRenderer.flipY = transform.right.x < 0f;

        if (!mouse.leftButton.isPressed || Time.time < nextAttackTime)
            return;

        float attackRate = AttackRate;
        if (attackRate <= 0f)
            return;
        nextAttackTime = Time.time + 1f / attackRate;
        FireVolley(transform.right);
    }

    void FireVolley(Vector2 direction)
    {
        direction = direction.sqrMagnitude > 0f ? direction.normalized : (Vector2)transform.right;
        int count = playerStats.ProjectileCount;
        Vector3 origin = Muzzle.position;
        float speed = playerStats.BulletSpeed;
        float damage = ProjectileDamage;
        int pierceCount = playerStats.GetPierceCount(equippedWeapon);
        float aimOffset = 0f;
        float pelletScatter = 0f;

        if (equippedWeapon != null)
        {
            count += equippedWeapon.ProjectilesPerShot - 1;
            speed *= equippedWeapon.ProjectileSpeedMultiplier;
            float halfCone = equippedWeapon.AimSpread * 0.5f;
            aimOffset = Random.Range(-halfCone, halfCone);
            pelletScatter = equippedWeapon.PelletScatter;
            Vector2 muzzleOffset = equippedWeapon.MuzzleOffset;
            if (spriteRenderer.flipY)
                muzzleOffset.y = -muzzleOffset.y;
            origin = transform.TransformPoint(muzzleOffset);
        }

        float spread = Mathf.Min(angleBetweenBullets * (count - 1), maxSpreadAngle);
        if (equippedWeapon != null && count > 1)
            spread = equippedWeapon.VolleySpread;
        float step = count > 1 ? spread / (count - 1) : 0f;

        for (int i = 0; i < count; i++)
        {
            float angle = -spread * 0.5f + step * i;
            if (pelletScatter > 0f && count > 1)
            {
                // Sample each pellet's section of the cone so the spread varies without clustering on one side.
                float sampledAngle = -spread * 0.5f + spread * (i + Random.value) / count;
                angle = Mathf.Lerp(angle, sampledAngle, pelletScatter);
            }
            Quaternion offset = Quaternion.Euler(0f, 0f, angle + aimOffset);
            Vector2 shotDirection = offset * direction;
            GameObject bullet = ObjPoolManager.GetBullet();
            if (bullet == null) return;
            bullet.transform.position = origin;
            bullet.transform.rotation = Quaternion.Euler(0f, 0f,
                Mathf.Atan2(shotDirection.y, shotDirection.x) * Mathf.Rad2Deg);
            bullet.SetActive(true);
            bullet.GetComponent<Rigidbody2D>().linearVelocity = shotDirection * speed;
            Bullet bulletScript = bullet.GetComponent<Bullet>();
            bulletScript.SetDamage(damage);
            bulletScript.SetPierceCount(pierceCount);
            bulletScript.SetExplosion(playerStats.ExplosionDamage, ObjPoolManager);
            if (equippedWeapon != null)
                bulletScript.SetTravelDistance(equippedWeapon.ProjectileRange);
            if (i == 0)
                GameAudio.PlayGunshot(equippedWeapon != null ? equippedWeapon.ShotSound : null);
        }
    }
}
