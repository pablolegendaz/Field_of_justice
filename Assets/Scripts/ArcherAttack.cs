using UnityEngine;

/// <summary>
/// Молокосос: быстрые пули по курсору, одиночная цель.
/// Рак: каждый уровень = +1 снаряд (веером).
/// </summary>
public class ArcherAttack : PlayerAttack
{
    private const float BulletSpeed = 12f;
    private const float SpreadPerBullet = 8f; // градусов между пулями

    protected override void Perform()
    {
        int count = 1 + stats.CancerLevel;
        Vector2 origin = (Vector2)transform.position + aim.AimDirection * 0.6f;

        for (int i = 0; i < count; i++)
        {
            float offset = (i - (count - 1) / 2f) * SpreadPerBullet;
            Vector2 dir = Quaternion.Euler(0f, 0f, offset) * aim.AimDirection;

            Projectile.Spawn(origin, dir, BulletSpeed, stats.Damage, DamageType.Physical,
                enemyMask, gameObject, new Color(1f, 0.9f, 0.3f));
        }
    }
}
