using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Кактус: постоянная аура магического урона вокруг себя.
/// Враг, который бьёт кактуса, получает в ответ урон x10.
/// Рак: каждый уровень = +25% радиуса ауры.
/// </summary>
public class CactusAuraAttack : PlayerAttack
{
    private const float BaseRadius = BigAreaRadius;
    private const float RadiusPerCancerLevel = 0.25f;
    private const float ReflectMultiplier = 10f;

    private SpriteRenderer fill;
    private LineRenderer ring;
    private float shownRadius = -1f;

    private float Radius => BaseRadius * (1f + RadiusPerCancerLevel * stats.CancerLevel);

    protected override bool UsesButton => false; // тикает сама

    protected override void OnInitialized()
    {
        stats.Health.OnDamaged += ReflectDamage;
        fill = AttackVFX.CreateFilledCircle(transform, new Color(0.2f, 1f, 0.3f, 0.12f));
        ring = AttackVFX.CreateCircleRenderer(transform, new Color(0.3f, 1f, 0.4f, 0.6f), 0.05f);
    }

    private void OnDestroy()
    {
        if (stats != null && stats.Health != null) stats.Health.OnDamaged -= ReflectDamage;
        if (fill != null) Destroy(fill.gameObject);
        if (ring != null) Destroy(ring.gameObject);
    }

    protected override void Update()
    {
        base.Update();
        if (stats == null || ring == null) return;

        float r = Radius;
        if (!Mathf.Approximately(r, shownRadius))
        {
            shownRadius = r;
            fill.transform.localScale = Vector3.one * r * 2f;
            AttackVFX.SetCirclePositions(ring, r);
        }
    }

    protected override void Perform()
    {
        var damaged = new HashSet<Health>();
        foreach (Collider2D col in Physics2D.OverlapCircleAll(transform.position, Radius, enemyMask))
        {
            Health h = col.GetComponentInParent<Health>();
            if (h == null || !damaged.Add(h)) continue;
            h.TakeDamage(stats.Damage, DamageType.Magical, gameObject);
        }
    }

    private void ReflectDamage(float rawAmount, DamageType type, GameObject source)
    {
        // Отражаем только урон от врагов (не от союзников, например, от взрыва KSAS)
        if (source == null || source == gameObject) return;
        if (source.GetComponent<Enemy>() == null) return;

        Health h = source.GetComponent<Health>();
        if (h == null || h.IsDead) return;

        h.TakeDamage(rawAmount * ReflectMultiplier, type, gameObject);
    }
}
