using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Универсальный враг. Один префаб + разные EnemyData = любой из 8 типов.
/// </summary>
[RequireComponent(typeof(Rigidbody2D), typeof(Health))]
public class Enemy : MonoBehaviour
{
    [SerializeField] private EnemyData data;

    /// <summary> Все враги на сцене (включая умирающего в момент события). </summary>
    public static readonly List<Enemy> Alive = new List<Enemy>();

    /// <summary> Срабатывает при смерти любого врага (для очков/квоты). </summary>
    public static event Action<Enemy> OnAnyEnemyDied;

    public EnemyData Data => data;
    public Health Health { get; private set; }
    public float Damage { get; private set; }
    public bool GivesQuota { get; private set; } = true;
    public int QuotaReward => (GivesQuota && data != null) ? data.quotaReward : 0;

    private Rigidbody2D rb;
    private SpriteRenderer sr;
    private Color baseColor = Color.white;
    private Player target;
    private LayerMask playerMask;
    private float nextAttackTime;
    private float retargetTime;
    private float flashTimer;
    private float statMultiplier = 1f;
    private bool initialized;

    private SpriteRenderer auraFill;
    private LineRenderer auraRing;
    private readonly List<Enemy> summoned = new List<Enemy>();

    /// <summary> Сколько врагов реально живы (не считая умирающих). </summary>
    public static int AliveCount()
    {
        int n = 0;
        foreach (Enemy e in Alive)
            if (e != null && !e.Health.IsDead) n++;
        return n;
    }

    /// <summary> Собирает выключенный шаблон врага кодом (префаб не нужен). </summary>
    public static GameObject CreateTemplate(Transform parent)
    {
        var go = new GameObject("EnemyTemplate");
        go.SetActive(false);
        if (parent != null) go.transform.SetParent(parent);

        int layer = LayerMask.NameToLayer("Enemy");
        if (layer >= 0) go.layer = layer;
        else Debug.LogWarning("Enemy: слой 'Enemy' не найден. Создай его в Project Settings -> Tags and Layers, иначе атаки героев не заденут врагов.");

        var sprite = go.AddComponent<SpriteRenderer>();
        sprite.sprite = AttackVFX.CircleSprite;
        sprite.sortingOrder = 1;

        var col = go.AddComponent<CircleCollider2D>();
        col.radius = 0.5f;

        go.AddComponent<Enemy>(); // сам добавит Rigidbody2D и Health
        var body = go.GetComponent<Rigidbody2D>();
        body.gravityScale = 0f;
        body.freezeRotation = true;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;

        return go;
    }

    /// <summary> Создать врага из шаблона (префаба) с нужными данными и множителем арены. </summary>
    public static Enemy Spawn(GameObject template, EnemyData enemyData, Vector2 position,
        float statMultiplier = 1f, bool givesQuota = true)
    {
        if (template == null || enemyData == null)
        {
            Debug.LogError("Enemy.Spawn: не задан префаб или Enemy Data.");
            return null;
        }

        GameObject go = Instantiate(template, position, Quaternion.identity);
        go.SetActive(true); // шаблон может быть выключен, чтобы не жить в сцене
        Enemy e = go.GetComponent<Enemy>();
        e.GivesQuota = givesQuota;
        e.Init(enemyData, statMultiplier);
        return e;
    }

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        Health = GetComponent<Health>();
        sr = GetComponentInChildren<SpriteRenderer>();
        playerMask = LayerMask.GetMask("Player");

        rb.gravityScale = 0f;
        rb.freezeRotation = true;
    }

    private void OnEnable() => Alive.Add(this);
    private void OnDisable() => Alive.Remove(this);

    private void Start()
    {
        if (!initialized) Init(data, 1f);
    }

    public void Init(EnemyData enemyData, float multiplier)
    {
        data = enemyData;
        if (data == null)
        {
            Debug.LogError("Enemy: не назначен Enemy Data на " + name, this);
            return;
        }

        statMultiplier = multiplier;

        if (!initialized)
        {
            Health.OnDamaged += OnDamaged;
            Health.OnDied += OnDied;
        }
        initialized = true;

        if (sr != null)
        {
            if (data.sprite != null) sr.sprite = data.sprite;
            sr.color = data.color;
        }
        baseColor = data.color;
        transform.localScale = Vector3.one * data.scale;

        Health.Init(data.maxHealth * multiplier, data.physicalResist, data.magicalResist);
        Damage = data.damage * multiplier;
        nextAttackTime = Time.time + (data.attackKind == EnemyAttackKind.Summoner ? 1f : 0.5f);

        if (data.attackKind == EnemyAttackKind.RangedSingle || data.attackKind == EnemyAttackKind.RangedTriple)
        {
            if (playerMask.value == 0)
                Debug.LogWarning("Enemy: не найден слой 'Player'. Создай слой Player и назначь его игроку, иначе снаряды не попадут.", this);
        }

        BuildAuraVisual();
    }

    // ---------- Update ----------

    private void Update()
    {
        if (flashTimer > 0f)
        {
            flashTimer -= Time.deltaTime;
            if (flashTimer <= 0f && sr != null) sr.color = baseColor;
        }

        if (!initialized || Health.IsDead) return;
        if (Time.time < nextAttackTime) return;

        if (data.attackKind == EnemyAttackKind.AuraDeath)
        {
            nextAttackTime = Time.time + data.attackCooldown;
            DamagePlayersInArea(transform.position, data.areaRadius, 360f, Vector2.right);
            return;
        }

        if (target == null) return;

        float dist = Vector2.Distance(transform.position, target.transform.position);
        if (dist > data.attackRange) return;

        nextAttackTime = Time.time + data.attackCooldown;
        Vector2 toTarget = ((Vector2)target.transform.position - (Vector2)transform.position).normalized;

        switch (data.attackKind)
        {
            case EnemyAttackKind.MeleeSingle:
                target.Health.TakeDamage(Damage, data.damageType, gameObject);
                break;

            case EnemyAttackKind.MeleeArc:
                DoArcAttack(toTarget);
                break;

            case EnemyAttackKind.MeleeCircle:
                DoCircleAttack();
                break;

            case EnemyAttackKind.RangedSingle:
                Shoot(toTarget);
                break;

            case EnemyAttackKind.RangedTriple:
                Shoot(Rotate(toTarget, -12f));
                Shoot(toTarget);
                Shoot(Rotate(toTarget, 12f));
                break;

            case EnemyAttackKind.Summoner:
                DoSummon();
                break;
        }
    }

    private void FixedUpdate()
    {
        if (!initialized || Health.IsDead)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        AcquireTarget();
        if (target == null)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        Vector2 to = (Vector2)target.transform.position - rb.position;
        float dist = to.magnitude;
        float holdDistance = data.preferredDistance > 0f ? data.preferredDistance : data.attackRange * 0.9f;

        if (data.retreatDistance > 0f && dist < data.retreatDistance)
            rb.linearVelocity = -to.normalized * data.moveSpeed;          // отступаем
        else if (dist > holdDistance)
            rb.linearVelocity = to.normalized * data.moveSpeed;           // сближаемся
        else
            rb.linearVelocity = Vector2.zero;
    }

    private void AcquireTarget()
    {
        if (Time.time < retargetTime && target != null && !target.Health.IsDead) return;
        retargetTime = Time.time + 0.25f;

        target = null;
        float best = float.MaxValue;
        foreach (Player p in Player.All)
        {
            if (p.Health == null || p.Health.IsDead) continue;
            float d = ((Vector2)p.transform.position - rb.position).sqrMagnitude;
            if (d < best) { best = d; target = p; }
        }
    }

    // ---------- Атаки ----------

    private void DoArcAttack(Vector2 dir)
    {
        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        AttackVFX.Arc(transform.position, angle, data.arcAngle, data.areaRadius,
            new Color(1f, 0.2f, 0.2f, 0.9f), 0.15f);
        DamagePlayersInArea(transform.position, data.areaRadius, data.arcAngle, dir);
    }

    private void DoCircleAttack()
    {
        AttackVFX.Circle(transform.position, data.areaRadius, new Color(1f, 0.8f, 0.2f, 0.9f), 0.25f);
        DamagePlayersInArea(transform.position, data.areaRadius, 360f, Vector2.right);
    }

    private void DamagePlayersInArea(Vector2 origin, float radius, float arcAngle, Vector2 dir)
    {
        foreach (Player p in Player.All)
        {
            if (p.Health == null || p.Health.IsDead) continue;

            Vector2 to = (Vector2)p.transform.position - origin;
            if (to.magnitude > radius) continue;
            if (arcAngle < 360f && Vector2.Angle(dir, to) > arcAngle * 0.5f) continue;

            p.Health.TakeDamage(Damage, data.damageType, gameObject);
        }
    }

    private void Shoot(Vector2 dir)
    {
        Color c = data.damageType == DamageType.Magical
            ? new Color(0.75f, 0.35f, 1f)
            : new Color(1f, 0.35f, 0.25f);

        Projectile.Spawn((Vector2)transform.position + dir * 0.6f, dir, data.projectileSpeed,
            Damage, data.damageType, playerMask, gameObject, c, 3f, 0.15f);
    }

    private void DoSummon()
    {
        if (data.summonData == null)
        {
            Debug.LogError("Enemy: у призывателя не назначен Summon Data.", this);
            return;
        }

        summoned.RemoveAll(e => e == null || e.Health.IsDead);
        if (summoned.Count + data.summonCount > data.maxAliveSummons) return;

        float startAngle = UnityEngine.Random.Range(0f, 360f);
        for (int i = 0; i < data.summonCount; i++)
        {
            float a = (startAngle + i * 360f / data.summonCount) * Mathf.Deg2Rad;
            Vector2 pos = (Vector2)transform.position + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 1.5f;

            // Призванные НЕ дают квоту (чтобы нельзя было фармить очки)
            Enemy e = Spawn(gameObject, data.summonData, pos, statMultiplier, false);
            summoned.Add(e);
        }
    }

    private static Vector2 Rotate(Vector2 v, float degrees)
    {
        return Quaternion.Euler(0f, 0f, degrees) * v;
    }

    // ---------- Визуал / события ----------

    private void BuildAuraVisual()
    {
        if (auraFill != null) Destroy(auraFill.gameObject);
        if (auraRing != null) Destroy(auraRing.gameObject);
        if (data.attackKind != EnemyAttackKind.AuraDeath) return;

        // Дочерние объекты наследуют масштаб врага, поэтому делим радиус на него
        float local = data.areaRadius / Mathf.Max(0.0001f, transform.lossyScale.x);

        auraFill = AttackVFX.CreateFilledCircle(transform, new Color(0.8f, 0.1f, 0.2f, 0.12f));
        auraFill.transform.localScale = Vector3.one * local * 2f;

        auraRing = AttackVFX.CreateCircleRenderer(transform, new Color(0.9f, 0.15f, 0.25f, 0.6f), 0.05f);
        AttackVFX.SetCirclePositions(auraRing, local);
    }

    private void OnDamaged(float amount, DamageType type, GameObject source)
    {
        if (sr == null) return;
        sr.color = Color.white;
        flashTimer = 0.08f;
    }

    private void OnDied()
    {
        OnAnyEnemyDied?.Invoke(this);
        Destroy(gameObject);
    }
}
