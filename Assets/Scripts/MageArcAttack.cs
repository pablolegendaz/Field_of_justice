using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Максим: физический удар по четверти круга перед собой.
/// Зона удара всё время показана полупрозрачным сектором и поворачивается за курсором.
/// Берсерк (меньше 40% HP): кулдаун в 2 раза меньше.
/// Рак: каждый уровень = +1 удар в серии.
/// </summary>
public class MageArcAttack : PlayerAttack
{
    public const float Radius = 6.5f;   // было 2.6, теперь в 2.5 раза больше
    private const float ArcAngle = 90f;
    private const float DelayBetweenHits = 0.12f;
    private const float BerserkThreshold = 0.4f;

    private static readonly Color ReadyFill = new Color(1f, 0.6f, 0.2f, 0.20f);
    private static readonly Color ReadyLine = new Color(1f, 0.7f, 0.3f, 0.90f);
    private static readonly Color CooldownFill = new Color(0.7f, 0.7f, 0.7f, 0.07f);
    private static readonly Color CooldownLine = new Color(0.8f, 0.8f, 0.8f, 0.30f);

    private SectorIndicator indicator;
    private bool lastReady = true;

    protected override void OnInitialized()
    {
        indicator = new SectorIndicator(transform, Radius, ArcAngle);
        indicator.SetColors(ReadyFill, ReadyLine);
        lastReady = true;
    }

    private void OnDestroy()
    {
        if (indicator != null) indicator.Destroy();
    }

    // LateUpdate: чтобы сектор использовал уже обновлённое направление курсора
    private void LateUpdate()
    {
        if (indicator == null || aim == null) return;

        indicator.SetRotation(aim.AimAngle);

        bool ready = CooldownRemaining <= 0f;
        if (ready != lastReady)
        {
            indicator.SetColors(ready ? ReadyFill : CooldownFill, ready ? ReadyLine : CooldownLine);
            lastReady = ready;
        }
    }

    protected override float GetCooldown()
    {
        float cd = base.GetCooldown();
        bool berserk = stats.Health.Current / stats.Health.Max < BerserkThreshold;
        return berserk ? cd * 0.5f : cd;
    }

    protected override void Perform()
    {
        StartCoroutine(HitSeries());
    }

    private IEnumerator HitSeries()
    {
        int hits = 1 + stats.CancerLevel;
        for (int i = 0; i < hits; i++)
        {
            if (stats.Health.IsDead) yield break;
            DoHit();
            if (i < hits - 1) yield return new WaitForSeconds(DelayBetweenHits);
        }
    }

    private void DoHit()
    {
        Vector2 origin = transform.position;
        Vector2 dir = aim.AimDirection;

        AttackVFX.Arc(origin, aim.AimAngle, ArcAngle, Radius, new Color(1f, 0.6f, 0.2f, 0.9f), 0.15f);

        var damaged = new HashSet<Health>();
        foreach (Collider2D col in Physics2D.OverlapCircleAll(origin, Radius, enemyMask))
        {
            Vector2 to = col.ClosestPoint(origin) - origin;
            if (to.sqrMagnitude > 0.0001f && Vector2.Angle(dir, to) > ArcAngle * 0.5f) continue;

            Health h = col.GetComponentInParent<Health>();
            if (h == null || !damaged.Add(h)) continue;

            h.TakeDamage(stats.Damage, DamageType.Physical, gameObject);
        }
    }
}
