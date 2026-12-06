using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// KSAS: взрыв вокруг себя. Истинный урон.
/// Враги получают 100%, союзники и сам KSAS - 10%.
/// Зона взрыва постоянно показана кругом: яркий, когда взрыв готов, тусклый на перезарядке.
/// </summary>
public class BomberAttack : PlayerAttack
{
    private const float Radius = BigAreaRadius;
    private const float SelfAndAllyMultiplier = 0.1f;

    private static readonly Color ReadyFill = new Color(1f, 0.5f, 0.1f, 0.14f);
    private static readonly Color ReadyLine = new Color(1f, 0.55f, 0.15f, 0.85f);
    private static readonly Color CooldownFill = new Color(0.6f, 0.6f, 0.6f, 0.05f);
    private static readonly Color CooldownLine = new Color(0.7f, 0.7f, 0.7f, 0.25f);

    private SpriteRenderer fill;
    private LineRenderer ring;
    private bool lastReady = true;

    protected override void OnInitialized()
    {
        fill = AttackVFX.CreateFilledCircle(transform, ReadyFill);
        fill.transform.localScale = Vector3.one * Radius * 2f;

        ring = AttackVFX.CreateCircleRenderer(transform, ReadyLine, 0.06f);
        AttackVFX.SetCirclePositions(ring, Radius);

        lastReady = true;
    }

    private void OnDestroy()
    {
        if (fill != null) Destroy(fill.gameObject);
        if (ring != null) Destroy(ring.gameObject);
    }

    private void LateUpdate()
    {
        if (ring == null) return;

        bool ready = CooldownRemaining <= 0f;
        if (ready == lastReady) return;
        lastReady = ready;

        fill.color = ready ? ReadyFill : CooldownFill;
        ring.startColor = ring.endColor = ready ? ReadyLine : CooldownLine;
    }

    protected override void Perform()
    {
        Vector2 origin = transform.position;

        AttackVFX.Circle(origin, Radius, new Color(1f, 0.5f, 0.1f, 0.95f), 0.35f);

        var damaged = new HashSet<Health>();
        foreach (Collider2D col in Physics2D.OverlapCircleAll(origin, Radius, enemyMask))
        {
            Health h = col.GetComponentInParent<Health>();
            if (h == null || !damaged.Add(h)) continue;
            h.TakeDamage(stats.Damage, DamageType.True, gameObject);
        }

        // Союзники и сам взрывающийся (он тоже в списке игроков)
        foreach (Player p in Player.All)
        {
            if (Vector2.Distance(origin, p.transform.position) > Radius) continue;
            p.Health.TakeDamage(stats.Damage * SelfAndAllyMultiplier, DamageType.True, gameObject);
        }
    }
}
