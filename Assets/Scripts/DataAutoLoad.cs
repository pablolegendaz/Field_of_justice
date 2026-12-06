using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Только в редакторе: подгружает ассеты героев и врагов из Assets/Data,
/// если списки в Инспекторе остались пустыми. В готовой сборке списки нужно заполнить руками.
/// </summary>
public static class DataAutoLoad
{
    private static readonly string[] HeroFiles = { "Hero_Maxim", "Hero_Archer", "Hero_Cactus", "Hero_KSAS" };
    private static readonly string[] EnemyFiles =
    {
        "01_Common", "02_Fast", "03_Shooter", "04_Tank",
        "05_MageShooter", "06_Summoner", "07_DeathAura", "08_MisterMog"
    };

    public static List<CharacterData> LoadHeroes()
    {
        var list = new List<CharacterData>();
#if UNITY_EDITOR
        foreach (string n in HeroFiles)
        {
            var a = UnityEditor.AssetDatabase.LoadAssetAtPath<CharacterData>($"Assets/Data/Heroes/{n}.asset");
            if (a != null) list.Add(a);
        }
        if (list.Count == 0)
            Debug.LogWarning("DataAutoLoad: не найдены герои в Assets/Data/Heroes. Запусти меню Field of Justice -> Generate Hero + Enemy Data.");
#endif
        return list;
    }

    public static List<EnemyData> LoadEnemies()
    {
        var list = new List<EnemyData>();
#if UNITY_EDITOR
        foreach (string n in EnemyFiles)
        {
            var a = UnityEditor.AssetDatabase.LoadAssetAtPath<EnemyData>($"Assets/Data/Enemies/{n}.asset");
            if (a != null) list.Add(a);
        }
        if (list.Count == 0)
            Debug.LogWarning("DataAutoLoad: не найдены враги в Assets/Data/Enemies. Запусти меню Field of Justice -> Generate Hero + Enemy Data.");
#endif
        return list;
    }
}
