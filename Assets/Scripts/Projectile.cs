using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Универсальный снаряд (создаётся кодом, префаб не нужен).
/// Пригодится и для врагов, и для босса: просто передай другую маску.
/// </summary>
public class Projectile : MonoBehaviour
{
    private Vector2 direction;
    private float speed;
    private float damage;
    private float radius;
    private float lifeLeft;
    private DamageType damageType;
    private LayerMask hitMask;
    private GameObject owner;
    private bool pierce;
    private Rect bounds;
    private bool hasBounds;
    private static int wallMask = -1;
    private static int WallMask
    {
        get
        {
            if (wallMask == -1) wallMask = LayerMask.GetMask("Wall");
            return wallMask;
        }
    }

    private readonly HashSet<Health> alreadyHit = new HashSet<Health>();

    public static Projectile Spawn(Vector2 position, Vector2 direction, float speed, float damage,
        DamageType type, LayerMask hitMask, GameObject owner, Color color,
        float lifetime = 1.5f, float radius = 0.12f, bool pierce = false)
    {
        var go = new GameObject("Projectile");
        go.transform.position = position;
        go.transform.localScale = Vector3.one * radius * 2f;

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = AttackVFX.CircleSprite;
        sr.color = color;
        sr.sortingOrder = 4;

        var p = go.AddComponent<Projectile>();
        p.direction = direction.normalized;
        p.speed = speed;
        p.damage = damage;
        p.damageType = type;
        p.hitMask = hitMask;
        p.owner = owner;
        p.lifeLeft = lifetime;
        p.radius = radius;
        p.pierce = pierce;
        return p;
    }

    /// <summary> Снаряд исчезает, когда вылетает за этот прямоугольник (границы комнаты). </summary>
    public Projectile SetBounds(Rect r)
    {
        bounds = r;
        hasBounds = true;
        return this;
    }

    private void Update()
    {
        float step = speed * Time.deltaTime;

        if (WallMask != 0)
        {
            RaycastHit2D wall = Physics2D.CircleCast(transform.position, radius, direction, step, WallMask);
            if (wall.collider != null)
            {
                Destroy(gameObject);
                return;
            }
        }

        RaycastHit2D[] hits = Physics2D.CircleCastAll(transform.position, radius, direction, step, hitMask);
        foreach (var hit in hits)
        {
            Health h = hit.collider.GetComponentInParent<Health>();
            if (h == null || h.IsDead || !alreadyHit.Add(h)) continue;

            h.TakeDamage(damage, damageType, owner);
            if (!pierce)
            {
                Destroy(gameObject);
                return;
            }
        }

        transform.position += (Vector3)(direction * step);

        if (hasBounds && !bounds.Contains(transform.position))
        {
            Destroy(gameObject);
            return;
        }

        lifeLeft -= Time.deltaTime;
        if (lifeLeft <= 0f) Destroy(gameObject);
    }
}
