using UnityEngine;

public enum CasinoStat { Health, Damage, Speed, AttackSpeed, PhysicalDefense, MagicalDefense }
public enum CasinoOutcome { Win, Lose, Cancer }

/// <summary>
/// Правила казино из описания игры. Все числа для баланса - здесь.
/// </summary>
public static class CasinoRules
{
    // ---- Цены (в золоте). Не сбрасываются между казино, только при новой игре ----
    public const int MachineBaseCost = 150;
    public const float MachineCostGrowth = 1.25f;   // каждое использование автомата дороже на 25%

    public const int WheelBaseCost = 1500;
    public const float WheelCostGrowth = 2f;        // каждый оборот колеса в 2 раза дороже

    public const float HealCostFraction = 0.25f;    // лечение стоит четверть текущего золота

    // ---- Колесо гоблина ----
    public const float WheelWinChance = 0.75f;      // 75%: удача +5, иначе гоблин забирает половину характеристики
    public const int WheelLuckReward = 5;

    // ---- Шаги автоматов ----
    public const float HealthStep = 30f;
    public const float DamagePercentStep = 0.10f;   // 10% от БАЗОВОГО урона героя
    public const float SpeedStep = 1f;
    public const float AttackSpeedStep = 0.10f;
    public const float DefenseStep = 0.20f;         // +-20% брони (отдельные автоматы на физ. и маг.)

    /// <summary> Предел брони любого игрока, чтобы не получить неуязвимого героя. </summary>
    public const float MaxPlayerResist = 0.80f;

    public static int Cost(int baseCost, float growth, int uses)
    {
        float cost = baseCost * Mathf.Pow(growth, uses);
        return (int)Mathf.Min(cost, 1_000_000_000f);
    }

    public static int MachineCost(CasinoStat stat) =>
        Cost(MachineBaseCost, MachineCostGrowth, GameState.GetMachineUses(stat));

    public static int WheelCost() =>
        Cost(WheelBaseCost, WheelCostGrowth, GameState.WheelUses);

    /// <summary> Лечение: четверть золота (минимум 1). 0 = золота нет. </summary>
    public static int HealCost()
    {
        if (GameState.Gold <= 0) return 0;
        return Mathf.Max(1, Mathf.CeilToInt(GameState.Gold * HealCostFraction));
    }

    /// <summary> Шанс выигрыша в автомате, % = 40 + удача. </summary>
    public static float WinChance(float luck) => Mathf.Clamp(40f + luck, 0f, 95f);

    /// <summary> Шанс выбить рак, % = 10 - удача/5. </summary>
    public static float CancerChance(float luck) => Mathf.Max(0f, 10f - luck / 5f);

    public static CasinoOutcome Roll(float luck)
    {
        float r = Random.value * 100f;
        float win = WinChance(luck);
        float cancer = CancerChance(luck);

        if (r < win) return CasinoOutcome.Win;
        if (r < win + cancer) return CasinoOutcome.Cancer;
        return CasinoOutcome.Lose;
    }

    public static string StatName(CasinoStat s)
    {
        switch (s)
        {
            case CasinoStat.Health: return "HEALTH";
            case CasinoStat.Damage: return "DAMAGE";
            case CasinoStat.Speed: return "SPEED";
            case CasinoStat.AttackSpeed: return "ATTACK SPEED";
            case CasinoStat.PhysicalDefense: return "PHYSICAL DEFENSE";
            default: return "MAGIC DEFENSE";
        }
    }

    /// <summary> Подпись на автомате: название и размер шага. </summary>
    public static string StatLabel(CasinoStat s)
    {
        switch (s)
        {
            case CasinoStat.Health: return $"HEALTH +-{HealthStep:0}";
            case CasinoStat.Damage: return $"DAMAGE +-{DamagePercentStep * 100f:0}%";
            case CasinoStat.Speed: return $"SPEED +-{SpeedStep:0}";
            case CasinoStat.AttackSpeed: return $"ATTACK SPEED +-{AttackSpeedStep * 100f:0}%";
            case CasinoStat.PhysicalDefense: return $"PHYS. DEFENSE +-{DefenseStep * 100f:0}%";
            default: return $"MAGIC DEFENSE +-{DefenseStep * 100f:0}%";
        }
    }

    public static Color StatColor(CasinoStat s)
    {
        switch (s)
        {
            case CasinoStat.Health: return new Color(0.85f, 0.25f, 0.3f);
            case CasinoStat.Damage: return new Color(0.95f, 0.55f, 0.2f);
            case CasinoStat.Speed: return new Color(0.25f, 0.8f, 0.9f);
            case CasinoStat.AttackSpeed: return new Color(0.95f, 0.85f, 0.25f);
            case CasinoStat.PhysicalDefense: return new Color(0.6f, 0.65f, 0.75f);
            default: return new Color(0.65f, 0.4f, 0.9f);
        }
    }

    /// <summary> Изменить характеристику на один шаг (sign = +1 или -1). Возвращает "до -> после". </summary>
    public static string Apply(PlayerStats ps, CasinoStat stat, int sign)
    {
        string before = Describe(ps, stat);

        switch (stat)
        {
            case CasinoStat.Health:
                ps.Health.ChangeMax(HealthStep * sign);
                break;

            case CasinoStat.Damage:
                float baseDamage = ps.Data != null ? ps.Data.damage : ps.Damage;
                ps.Damage = Mathf.Max(1f, ps.Damage + baseDamage * DamagePercentStep * sign);
                break;

            case CasinoStat.Speed:
                ps.MoveSpeed = Mathf.Max(0.5f, ps.MoveSpeed + SpeedStep * sign);
                break;

            case CasinoStat.AttackSpeed:
                ps.AttackSpeedMultiplier = Mathf.Max(0.3f, ps.AttackSpeedMultiplier + AttackSpeedStep * sign);
                break;

            case CasinoStat.PhysicalDefense:
                ps.Health.PhysicalResist = Mathf.Clamp(ps.Health.PhysicalResist + DefenseStep * sign, 0f, MaxPlayerResist);
                break;

            case CasinoStat.MagicalDefense:
                ps.Health.MagicalResist = Mathf.Clamp(ps.Health.MagicalResist + DefenseStep * sign, 0f, MaxPlayerResist);
                break;
        }

        return before + " -> " + Describe(ps, stat);
    }

    /// <summary> Гоблин забирает половину характеристики. </summary>
    public static string Halve(PlayerStats ps, CasinoStat stat)
    {
        string before = Describe(ps, stat);

        switch (stat)
        {
            case CasinoStat.Health:
                ps.Health.ChangeMax(-ps.Health.Max * 0.5f);
                break;
            case CasinoStat.Damage:
                ps.Damage = Mathf.Max(1f, ps.Damage * 0.5f);
                break;
            case CasinoStat.Speed:
                ps.MoveSpeed = Mathf.Max(0.5f, ps.MoveSpeed * 0.5f);
                break;
            case CasinoStat.AttackSpeed:
                ps.AttackSpeedMultiplier = Mathf.Max(0.3f, ps.AttackSpeedMultiplier * 0.5f);
                break;
            case CasinoStat.PhysicalDefense:
                ps.Health.PhysicalResist *= 0.5f;
                break;
            case CasinoStat.MagicalDefense:
                ps.Health.MagicalResist *= 0.5f;
                break;
        }

        return before + " -> " + Describe(ps, stat);
    }

    public static string Describe(PlayerStats ps, CasinoStat stat)
    {
        switch (stat)
        {
            case CasinoStat.Health: return $"{ps.Health.Max:0}";
            case CasinoStat.Damage: return $"{ps.Damage:0.#}";
            case CasinoStat.Speed: return $"{ps.MoveSpeed:0.#}";
            case CasinoStat.AttackSpeed: return $"x{ps.AttackSpeedMultiplier:0.00}";
            case CasinoStat.PhysicalDefense: return $"{ps.Health.PhysicalResist * 100f:0}%";
            default: return $"{ps.Health.MagicalResist * 100f:0}%";
        }
    }
}
