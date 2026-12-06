using UnityEngine;

/// <summary>
/// Правила роста сложности по аренам (по описанию игры).
/// </summary>
public static class EnemyScaling
{
    public const float PerArena = 0.15f;   // +15% здоровья и урона от нынешних за арену
    public const int TotalEnemyTypes = 8;
    public const int StartingPool = 3;

    /// <summary> Множитель здоровья и урона. Арена 1 = x1, арена 2 = x1.15, арена 3 = x1.3225 ... </summary>
    public static float StatMultiplier(int arenaIndex)
    {
        return Mathf.Pow(1f + PerArena, Mathf.Max(0, arenaIndex - 1));
    }

    /// <summary> Сколько типов врагов доступно на арене: 1-я = 3, 2-я = 4 ... 6-я = все 8. </summary>
    public static int PoolSize(int arenaIndex)
    {
        return Mathf.Min(TotalEnemyTypes, StartingPool + Mathf.Max(0, arenaIndex - 1));
    }
}
