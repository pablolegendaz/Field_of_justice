using System;
using System.Collections.Generic;

/// <summary>
/// Общее состояние забега: золото команды и счётчики использований казино.
/// Счётчики не сбрасываются при заходе в другое казино - только при новой игре.
/// </summary>
public static class GameState
{
    public static int Gold { get; private set; }
    public static event Action<int> OnGoldChanged;

    private static readonly Dictionary<CasinoStat, int> machineUses = new Dictionary<CasinoStat, int>();
    public static int WheelUses { get; private set; }

    public static void Reset()
    {
        Gold = 0;
        machineUses.Clear();
        WheelUses = 0;
        OnGoldChanged?.Invoke(Gold);
    }

    public static void AddGold(int amount)
    {
        Gold += amount;
        OnGoldChanged?.Invoke(Gold);
    }

    public static bool TrySpend(int amount)
    {
        if (amount > Gold) return false;
        Gold -= amount;
        OnGoldChanged?.Invoke(Gold);
        return true;
    }

    public static int GetMachineUses(CasinoStat stat)
    {
        machineUses.TryGetValue(stat, out int n);
        return n;
    }

    public static void AddMachineUse(CasinoStat stat)
    {
        machineUses[stat] = GetMachineUses(stat) + 1;
    }

    public static void AddWheelUse()
    {
        WheelUses++;
    }
}
