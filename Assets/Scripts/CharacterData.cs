using UnityEngine;

public enum AttackType
{
    PhysicalMageArc,   // Максим - удар по четверти круга
    HeavyArcher,       // Молокосос - одиночные пули
    CactusAura,        // Кактус - постоянная аура
    Bomber             // KSAS - взрыв вокруг себя
}

/// <summary>
/// Базовые характеристики персонажа. Создаётся через
/// ПКМ в Project -> Create -> Field of Justice -> Character Data
/// </summary>
[CreateAssetMenu(fileName = "NewCharacter", menuName = "Field of Justice/Character Data")]
public class CharacterData : ScriptableObject
{
    [Header("Общее")]
    public string displayName = "Персонаж";
    public Sprite portrait;
    public AttackType attackType;

    [Header("Карточка выбора героя (пусто = текст по умолчанию для этого типа атаки)")]
    public string role;
    [TextArea(2, 6)] public string description;

    [Header("Характеристики")]
    public float maxHealth = 100f;
    public float damage = 10f;
    public float attackCooldown = 1f;   // секунд между атаками
    public float moveSpeed = 6f;        // единиц в секунду

    [Header("Защита (0..1, например 0.5 = 50%)")]
    [Range(0f, 1f)] public float physicalResist = 0f;
    [Range(0f, 1f)] public float magicalResist = 0f;

    [Header("Регенерация (0 = нет)")]
    public float regenIntervalSeconds = 0f;
    [Range(0f, 1f)] public float regenPercentOfMax = 0f;

    // ---------- Тексты для меню выбора героя ----------

    public string NameForCard =>
        (string.IsNullOrWhiteSpace(displayName) || displayName == "Персонаж")
            ? DefaultName(attackType) : displayName;

    public string RoleForCard => string.IsNullOrWhiteSpace(role) ? DefaultRole(attackType) : role;

    public string DescriptionForCard =>
        string.IsNullOrWhiteSpace(description) ? DefaultDescription(attackType) : description;

    public Color AccentColor => DefaultAccent(attackType);

    public static string DefaultName(AttackType t)
    {
        switch (t)
        {
            case AttackType.PhysicalMageArc: return "Максим";
            case AttackType.HeavyArcher: return "Молокосос";
            case AttackType.CactusAura: return "Кактус Аурафармер";
            default: return "KSAS";
        }
    }

    public static string DefaultRole(AttackType t)
    {
        switch (t)
        {
            case AttackType.PhysicalMageArc: return "Маг физического пути";
            case AttackType.HeavyArcher: return "Лучник в слишком тяжёлой броне";
            case AttackType.CactusAura: return "Живая аура с шипами";
            default: return "Человек в тротиловом эквиваленте";
        }
    }

    public static string DefaultDescription(AttackType t)
    {
        switch (t)
        {
            case AttackType.PhysicalMageArc:
                return "Рубит по четверти круга перед собой, туда, куда смотрит курсор. " +
                       "Когда здоровья меньше 40%, впадает в берсерк: бьёт вдвое чаще. " +
                       "Рак добавляет лишние удары в серию.";
            case AttackType.HeavyArcher:
                return "Строчит пулями в точку курсора, каждая бьёт одну цель. " +
                       "Двигается медленно, но физический урон по нему режется на 67%. " +
                       "Рак добавляет снаряды в залп.";
            case AttackType.CactusAura:
                return "Постоянно жжёт магией всех врагов в большой ауре. " +
                       "Тот, кто ударит кактуса, получит в ответ урон в 10 раз сильнее. " +
                       "Лечит 2% здоровья каждые 15 секунд. Рак расширяет ауру.";
            default:
                return "Раз в 50 секунд взрывается: враги получают весь истинный урон, " +
                       "а он сам и союзники лишь 10%. Быстро бегает и лечит 5% здоровья " +
                       "каждые 10 секунд. Рак усиливает лечение.";
        }
    }

    public static Color DefaultAccent(AttackType t)
    {
        switch (t)
        {
            case AttackType.PhysicalMageArc: return new Color(0.95f, 0.55f, 0.2f);
            case AttackType.HeavyArcher: return new Color(0.95f, 0.85f, 0.3f);
            case AttackType.CactusAura: return new Color(0.35f, 0.85f, 0.4f);
            default: return new Color(0.9f, 0.3f, 0.3f);
        }
    }
}
