using UnityEngine;

public enum EnemyAttackKind
{
    MeleeSingle,   // бьёт одну цель вплотную
    MeleeArc,      // удар по четверти окружности (Танк)
    MeleeCircle,   // удар по окружности вокруг себя (Мистер Мог)
    RangedSingle,  // один снаряд (Стреляющий)
    RangedTriple,  // три снаряда сразу (Стрелок маг)
    Summoner,      // призывает врагов (Маг Саммон)
    AuraDeath      // постоянная аура урона (Аура смерти)
}

/// <summary>
/// Характеристики врага. Create -> Field of Justice -> Enemy Data
/// (или меню Field of Justice -> Generate Hero + Enemy Data создаст все 8 сразу)
/// </summary>
[CreateAssetMenu(fileName = "NewEnemy", menuName = "Field of Justice/Enemy Data")]
public class EnemyData : ScriptableObject
{
    [Header("Внешность")]
    public string displayName = "Обычный";
    public Sprite sprite;                 // пусто = берётся спрайт префаба
    public Color color = Color.white;
    public float scale = 1f;

    [Header("Характеристики")]
    public float maxHealth = 100f;
    public float damage = 20f;
    public float moveSpeed = 3f;
    public float attackCooldown = 2f;

    [Header("Защита (0..1)")]
    [Range(0f, 1f)] public float physicalResist = 0.1f;
    [Range(0f, 1f)] public float magicalResist = 0f;

    [Header("Атака")]
    public EnemyAttackKind attackKind = EnemyAttackKind.MeleeSingle;
    public DamageType damageType = DamageType.Physical;
    public float attackRange = 1f;        // с какой дистанции начинает атаковать
    public float areaRadius = 2f;         // радиус зоны (дуга, круг, аура)
    public float arcAngle = 90f;          // угол сектора (для MeleeArc)
    public float projectileSpeed = 9f;    // для стрелков

    [Header("Поведение (0 = просто бежать вплотную)")]
    public float preferredDistance = 0f;  // держать такую дистанцию до игрока
    public float retreatDistance = 0f;    // отступать, если игрок ближе

    [Header("Призыв (только для Summoner)")]
    public EnemyData summonData;
    public int summonCount = 4;
    public int maxAliveSummons = 8;

    [Header("Система арен")]
    public int pointCost = 1;             // "Требует очков"
    public int quotaReward = 50;          // "Выдаёт квоту"
}
