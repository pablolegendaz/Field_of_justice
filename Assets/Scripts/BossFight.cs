using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Финальный босс. 15000 HP, цикл из 7 атак, новая атака каждые 8 секунд:
/// 1) 20 обычных  2) круг из 15 снарядов  3) рывок  4) 5 залпов по 5 пробивающих снарядов
/// 5) круг из 15  6) рывок  7) 10 стрелков  -> цикл повторяется.
/// Висит на комнате типа Boss, запускается через Begin().
/// </summary>
public class BossFight : MonoBehaviour
{
    private const float BossMaxHealth = 15000f;
    private const float Damage = 100f;
    private const float MoveSpeed = 3f;
    private const float AttackInterval = 8f;
    private const float BodyScale = 3.5f;
    private const float ProjectileDamageMultiplier = 1f; // снаряды = 100% урона босса (по описанию)

    private const float DashSpeed = 22f;
    private const float RadialSpeed = 7f;
    private const float PierceSpeed = 12f;

    private Room room;
    private GameObject enemyPrefab;
    private EnemyData commonData;
    private EnemyData shooterData;
    private float statMultiplier = 1f;

    private GameObject body;
    private Rigidbody2D rb;
    private Health health;
    private SpriteRenderer sr;
    private Color baseColor = new Color(0.55f, 0.1f, 0.15f);
    private float flashTimer;

    private Rect roomRect;   // вся комната внутри стен
    private Rect dashRect;   // куда может доехать центр босса
    private LayerMask playerMask;
    private bool busy;
    private GUIStyle labelStyle;

    public void Begin(Room bossRoom, GameObject prefab, EnemyData common, EnemyData shooter, float multiplier)
    {
        room = bossRoom;
        enemyPrefab = prefab;
        commonData = common;
        shooterData = shooter;
        statMultiplier = multiplier;
        playerMask = LayerMask.GetMask("Player");

        Vector2 c = room.transform.position;
        Vector2 half = room.Size / 2f;
        roomRect = new Rect(c.x - half.x, c.y - half.y, room.Size.x, room.Size.y);
        float inset = BodyScale / 2f + 0.3f;
        dashRect = new Rect(roomRect.xMin + inset, roomRect.yMin + inset,
                            roomRect.width - inset * 2f, roomRect.height - inset * 2f);

        CreateBody(c + new Vector2(-6f, 0f));
        StartCoroutine(Cycle());
    }

    private void CreateBody(Vector2 pos)
    {
        body = new GameObject("BOSS");
        body.transform.SetParent(room.transform);
        body.transform.position = pos;
        body.transform.localScale = Vector3.one * BodyScale;

        int layer = LayerMask.NameToLayer("Enemy");
        if (layer >= 0) body.layer = layer;

        sr = body.AddComponent<SpriteRenderer>();
        sr.sprite = AttackVFX.CircleSprite;
        sr.color = baseColor;
        sr.sortingOrder = 2;

        body.AddComponent<CircleCollider2D>();

        rb = body.AddComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.freezeRotation = true;
        rb.mass = 200f;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;

        health = body.AddComponent<Health>();
        health.Init(BossMaxHealth, 0f, 0f);
        health.OnDied += HandleDeath;
        health.OnDamaged += (amount, type, source) => { sr.color = Color.white; flashTimer = 0.05f; };
    }

    private void Update()
    {
        if (flashTimer > 0f)
        {
            flashTimer -= Time.deltaTime;
            if (flashTimer <= 0f && sr != null) sr.color = baseColor;
        }
    }

    private void FixedUpdate()
    {
        if (body == null || health.IsDead || busy) return;

        Player target = NearestPlayer();
        if (target == null)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        Vector2 to = (Vector2)target.transform.position - rb.position;
        rb.linearVelocity = to.magnitude > 3.5f ? to.normalized * MoveSpeed : Vector2.zero;
    }

    // ---------- Цикл атак ----------

    private IEnumerator Cycle()
    {
        yield return new WaitForSeconds(2f);

        int step = 0;
        while (!health.IsDead)
        {
            if (NearestPlayer() == null)
            {
                yield return new WaitForSeconds(0.5f);
                continue;
            }

            float started = Time.time;
            busy = true;
            rb.linearVelocity = Vector2.zero;

            yield return RunAttack(step % 7);

            busy = false;
            step++;

            float wait = AttackInterval - (Time.time - started);
            if (wait > 0f) yield return new WaitForSeconds(wait);
        }
    }

    private IEnumerator RunAttack(int index)
    {
        switch (index)
        {
            case 0: yield return SummonEnemies(commonData, 20); break;
            case 1: yield return RadialBurst(15); break;
            case 2: yield return Dash(); break;
            case 3: yield return PierceVolleys(5, 5); break;
            case 4: yield return RadialBurst(15); break;
            case 5: yield return Dash(); break;
            case 6: yield return SummonEnemies(shooterData, 10); break;
        }
    }

    private IEnumerator Windup(float seconds)
    {
        sr.color = new Color(1f, 0.9f, 0.3f);
        yield return new WaitForSeconds(seconds);
        if (sr != null) sr.color = baseColor;
    }

    // 1 и 7: призыв
    private IEnumerator SummonEnemies(EnemyData data, int count)
    {
        yield return Windup(0.6f);
        if (data == null) yield break;

        for (int i = 0; i < count; i++)
        {
            Vector2 pos = new Vector2(
                Random.Range(dashRect.xMin, dashRect.xMax),
                Random.Range(dashRect.yMin, dashRect.yMax));

            AttackVFX.Circle(pos, 0.7f, new Color(1f, 0.3f, 0.3f, 0.9f), 0.3f);
            Enemy.Spawn(enemyPrefab, data, pos, statMultiplier, false); // без квоты
        }
    }

    // 2 и 5: круг из снарядов
    private IEnumerator RadialBurst(int count)
    {
        yield return Windup(0.6f);

        float offset = Random.Range(0f, 360f);
        for (int i = 0; i < count; i++)
        {
            float a = (offset + i * 360f / count) * Mathf.Deg2Rad;
            Vector2 dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            Shoot(dir, RadialSpeed, 0.25f, false, new Color(1f, 0.35f, 0.25f));
        }
    }

    // 3 и 6: рывок в сторону игрока до конца комнаты
    private IEnumerator Dash()
    {
        Player target = NearestPlayer();
        if (target == null) yield break;

        Vector2 start = rb.position;
        Vector2 dir = ((Vector2)target.transform.position - start).normalized;
        float distance = DistanceToEdge(start, dir, dashRect);

        // Предупреждение: красная линия + подсветка
        AttackVFX.Line(start, start + dir * distance, new Color(1f, 0.2f, 0.2f, 0.8f), 0.8f);
        yield return Windup(0.8f);

        float duration = distance / DashSpeed;
        float elapsed = 0f;
        var alreadyHit = new HashSet<Player>();

        while (elapsed < duration && !health.IsDead)
        {
            rb.linearVelocity = dir * DashSpeed;

            foreach (Player p in Player.All)
            {
                if (p.Health == null || p.Health.IsDead || alreadyHit.Contains(p)) continue;
                if (Vector2.Distance(p.transform.position, rb.position) <= BodyScale / 2f + 0.5f)
                {
                    alreadyHit.Add(p);
                    p.Health.TakeDamage(Damage, DamageType.Physical, body);
                }
            }

            yield return new WaitForFixedUpdate();
            elapsed += Time.fixedDeltaTime;
        }

        rb.linearVelocity = Vector2.zero;
    }

    // 4: 5 залпов по 5 снарядов в ближайшего игрока, снаряды пробивают всех
    private IEnumerator PierceVolleys(int volleys, int perVolley)
    {
        yield return Windup(0.6f);

        for (int v = 0; v < volleys; v++)
        {
            Player target = NearestPlayer();
            if (target == null) yield break;

            Vector2 dir = ((Vector2)target.transform.position - rb.position).normalized;

            for (int i = 0; i < perVolley; i++)
            {
                float angle = (i - (perVolley - 1) / 2f) * 8f;
                Vector2 d = Quaternion.Euler(0f, 0f, angle) * dir;
                Shoot(d, PierceSpeed, 0.2f, true, new Color(1f, 0.6f, 0.2f));
            }

            yield return new WaitForSeconds(0.5f);
        }
    }

    // ---------- Вспомогательное ----------

    private void Shoot(Vector2 dir, float speed, float radius, bool pierce, Color color)
    {
        Vector2 origin = rb.position + dir * (BodyScale / 2f + 0.3f);
        Projectile.Spawn(origin, dir, speed, Damage * ProjectileDamageMultiplier, DamageType.Physical,
            playerMask, body, color, 8f, radius, pierce).SetBounds(roomRect);
    }

    private Player NearestPlayer()
    {
        Player best = null;
        float bestDist = float.MaxValue;
        foreach (Player p in Player.All)
        {
            if (p.Health == null || p.Health.IsDead) continue;
            float d = ((Vector2)p.transform.position - rb.position).sqrMagnitude;
            if (d < bestDist) { bestDist = d; best = p; }
        }
        return best;
    }

    private static float DistanceToEdge(Vector2 pos, Vector2 dir, Rect r)
    {
        float tx = float.MaxValue, ty = float.MaxValue;
        if (dir.x > 0.0001f) tx = (r.xMax - pos.x) / dir.x;
        else if (dir.x < -0.0001f) tx = (r.xMin - pos.x) / dir.x;
        if (dir.y > 0.0001f) ty = (r.yMax - pos.y) / dir.y;
        else if (dir.y < -0.0001f) ty = (r.yMin - pos.y) / dir.y;
        return Mathf.Max(0f, Mathf.Min(tx, ty));
    }

    private void HandleDeath()
    {
        StopAllCoroutines();
        rb.linearVelocity = Vector2.zero;

        foreach (Projectile pr in FindObjectsByType<Projectile>(FindObjectsSortMode.None))
            Destroy(pr.gameObject);
        foreach (Enemy e in new List<Enemy>(Enemy.Alive))
            if (e != null) Destroy(e.gameObject);

        Destroy(body);
        body = null;

        if (GameFlow.Instance != null) GameFlow.Instance.OnBossDefeated();
    }

    // ---------- Полоса здоровья босса ----------

    private void OnGUI()
    {
        if (body == null || health == null) return;

        if (labelStyle == null)
        {
            labelStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 14,
                fontStyle = FontStyle.Bold
            };
            labelStyle.normal.textColor = Color.white;
        }

        float w = Screen.width * 0.5f;
        float x = (Screen.width - w) / 2f;
        float y = 70f;
        float fill = Mathf.Clamp01(health.Current / health.Max);

        Color old = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, 0.7f);
        GUI.DrawTexture(new Rect(x - 2, y - 2, w + 4, 24), Texture2D.whiteTexture);
        GUI.color = new Color(0.8f, 0.1f, 0.15f);
        GUI.DrawTexture(new Rect(x, y, w * fill, 20), Texture2D.whiteTexture);
        GUI.color = old;

        GUI.Label(new Rect(x, y, w, 20), $"BOSS   {health.Current:0} / {health.Max:0}", labelStyle);
    }
}
