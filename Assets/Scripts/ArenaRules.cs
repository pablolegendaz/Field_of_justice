using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Числа арен из описания игры. Меняй здесь для баланса.
/// </summary>
public static class ArenaRules
{
    public const float WaveDuration = 15f;        // секунд на зачистку волны
    public const int FirstArenaQuota = 2000;      // квота 1-й арены
    public const float QuotaGrowth = 1.5f;        // квота x1.5 за арену
    public const int FirstWaveBudgetArena1 = 10;  // очков на 1-ю волну 1-й арены
    public const int FirstWaveBudgetPerArena = 20;// +20 к 1-й волне за арену
    public const float WaveGrowth = 0.2f;         // каждая волна +20% от очков 1-й волны

    public static int Quota(int arena)
    {
        return Mathf.RoundToInt(FirstArenaQuota * Mathf.Pow(QuotaGrowth, arena - 1));
    }

    public static int FirstWaveBudget(int arena)
    {
        return FirstWaveBudgetArena1 + FirstWaveBudgetPerArena * (arena - 1);
    }

    public static int WaveBudget(int arena, int wave)
    {
        return Mathf.RoundToInt(FirstWaveBudget(arena) * (1f + WaveGrowth * (wave - 1)));
    }
}

/// <summary>
/// Тратит очки волны на врагов. Первая половина бюджета идёт на самых сильных
/// (максимум по 2 одного типа), остаток - случайно.
/// </summary>
public static class WaveBuilder
{
    private const int MaxCopiesInStrongPhase = 2;
    private const int MaxEnemiesPerWave = 40;

    public static List<EnemyData> Build(int budget, List<EnemyData> pool)
    {
        var result = new List<EnemyData>();
        var counts = new Dictionary<EnemyData, int>();

        int remaining = budget;
        int spent = 0;
        int strongPhaseLimit = Mathf.CeilToInt(budget * 0.5f);

        while (result.Count < MaxEnemiesPerWave)
        {
            var affordable = new List<EnemyData>();
            foreach (EnemyData e in pool)
                if (e != null && e.pointCost > 0 && e.pointCost <= remaining) affordable.Add(e);

            if (affordable.Count == 0) break;

            EnemyData pick = null;

            if (spent < strongPhaseLimit)
            {
                affordable.Sort((a, b) => b.pointCost.CompareTo(a.pointCost));
                foreach (EnemyData e in affordable)
                {
                    counts.TryGetValue(e, out int c);
                    if (c < MaxCopiesInStrongPhase) { pick = e; break; }
                }
            }

            if (pick == null) pick = affordable[Random.Range(0, affordable.Count)];

            result.Add(pick);
            counts.TryGetValue(pick, out int have);
            counts[pick] = have + 1;
            remaining -= pick.pointCost;
            spent += pick.pointCost;
        }

        return result;
    }
}
