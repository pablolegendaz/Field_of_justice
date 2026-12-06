using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Меню Field of Justice -> Generate Hero + Enemy Data
/// Создаёт 4 героя и 8 врагов по описанию игры в Assets/Data/...
/// Уже существующие ассеты НЕ перезаписывает.
/// </summary>
public static class DataGenerator
{
    [MenuItem("Field of Justice/Generate Hero + Enemy Data")]
    public static void Generate()
    {
        EnsureFolder("Assets/Data");
        EnsureFolder("Assets/Data/Heroes");
        EnsureFolder("Assets/Data/Enemies");

        // ---------- Герои ----------
        Make<CharacterData>("Assets/Data/Heroes/Hero_Maxim.asset", c =>
        {
            c.displayName = "Максим"; c.attackType = AttackType.PhysicalMageArc;
            c.maxHealth = 300; c.damage = 50; c.attackCooldown = 6; c.moveSpeed = 6;
            c.physicalResist = 0f; c.magicalResist = 0.5f;
        });
        Make<CharacterData>("Assets/Data/Heroes/Hero_Archer.asset", c =>
        {
            c.displayName = "Молокосос"; c.attackType = AttackType.HeavyArcher;
            c.maxHealth = 42; c.damage = 5; c.attackCooldown = 0.5f; c.moveSpeed = 1;
            c.physicalResist = 0.67f; c.magicalResist = 0f;
        });
        Make<CharacterData>("Assets/Data/Heroes/Hero_Cactus.asset", c =>
        {
            c.displayName = "Кактус Аурафармер"; c.attackType = AttackType.CactusAura;
            c.maxHealth = 200; c.damage = 5; c.attackCooldown = 1.5f; c.moveSpeed = 6;
            c.physicalResist = 0f; c.magicalResist = 0f;
            c.regenIntervalSeconds = 15; c.regenPercentOfMax = 0.02f;
        });
        Make<CharacterData>("Assets/Data/Heroes/Hero_KSAS.asset", c =>
        {
            c.displayName = "KSAS"; c.attackType = AttackType.Bomber;
            c.maxHealth = 150; c.damage = 500; c.attackCooldown = 50; c.moveSpeed = 8;
            c.physicalResist = 0.2f; c.magicalResist = 0f;
            c.regenIntervalSeconds = 10; c.regenPercentOfMax = 0.05f;
        });

        // ---------- Враги ----------
        EnemyData common = Make<EnemyData>("Assets/Data/Enemies/01_Common.asset", e =>
        {
            e.displayName = "Обычный"; e.color = new Color(0.85f, 0.3f, 0.3f); e.scale = 1f;
            e.maxHealth = 100; e.damage = 20; e.moveSpeed = 3; e.attackCooldown = 2;
            e.physicalResist = 0.1f;
            e.attackKind = EnemyAttackKind.MeleeSingle; e.attackRange = 1f;
            e.pointCost = 1; e.quotaReward = 50;
        });

        Make<EnemyData>("Assets/Data/Enemies/02_Fast.asset", e =>
        {
            e.displayName = "Быстрый"; e.color = new Color(1f, 0.75f, 0.2f); e.scale = 0.8f;
            e.maxHealth = 150; e.damage = 10; e.moveSpeed = 5; e.attackCooldown = 1;
            e.attackKind = EnemyAttackKind.MeleeSingle; e.attackRange = 1f;
            e.pointCost = 2; e.quotaReward = 75;
        });

        Make<EnemyData>("Assets/Data/Enemies/03_Shooter.asset", e =>
        {
            e.displayName = "Стреляющий"; e.color = new Color(0.3f, 0.6f, 1f); e.scale = 1f;
            e.maxHealth = 200; e.damage = 50; e.moveSpeed = 3; e.attackCooldown = 2;
            e.physicalResist = 0.3f;
            e.attackKind = EnemyAttackKind.RangedSingle; e.damageType = DamageType.Physical;
            e.attackRange = 8f; e.preferredDistance = 6f; e.retreatDistance = 3f; e.projectileSpeed = 9f;
            e.pointCost = 3; e.quotaReward = 125;
        });

        Make<EnemyData>("Assets/Data/Enemies/04_Tank.asset", e =>
        {
            e.displayName = "Танк"; e.color = new Color(0.45f, 0.4f, 0.35f); e.scale = 1.4f;
            e.maxHealth = 350; e.damage = 35; e.moveSpeed = 4; e.attackCooldown = 2;
            e.physicalResist = 0.6f;
            e.attackKind = EnemyAttackKind.MeleeArc; e.attackRange = 1.6f; e.areaRadius = 2.2f; e.arcAngle = 90f;
            e.pointCost = 4; e.quotaReward = 150;
        });

        Make<EnemyData>("Assets/Data/Enemies/05_MageShooter.asset", e =>
        {
            e.displayName = "Стрелок маг"; e.color = new Color(0.65f, 0.3f, 0.95f); e.scale = 1f;
            e.maxHealth = 300; e.damage = 50; e.moveSpeed = 3; e.attackCooldown = 4;
            e.magicalResist = 0.7f;
            e.attackKind = EnemyAttackKind.RangedTriple; e.damageType = DamageType.Magical;
            e.attackRange = 9f; e.preferredDistance = 7f; e.retreatDistance = 4f; e.projectileSpeed = 8f;
            e.pointCost = 6; e.quotaReward = 200;
        });

        Make<EnemyData>("Assets/Data/Enemies/06_Summoner.asset", e =>
        {
            e.displayName = "Маг Саммон"; e.color = new Color(0.2f, 0.85f, 0.8f); e.scale = 1.5f;
            e.maxHealth = 650; e.damage = 0; e.moveSpeed = 3; e.attackCooldown = 10;
            e.magicalResist = 0.8f;
            e.attackKind = EnemyAttackKind.Summoner;
            e.attackRange = 12f; e.preferredDistance = 7f; e.retreatDistance = 4f;
            e.summonData = common; e.summonCount = 4; e.maxAliveSummons = 8;
            e.pointCost = 8; e.quotaReward = 250;
        });

        Make<EnemyData>("Assets/Data/Enemies/07_DeathAura.asset", e =>
        {
            e.displayName = "Аура смерти"; e.color = new Color(0.15f, 0.5f, 0.2f); e.scale = 1.5f;
            e.maxHealth = 600; e.damage = 20; e.moveSpeed = 2; e.attackCooldown = 2;
            e.physicalResist = 0.9f;
            e.attackKind = EnemyAttackKind.AuraDeath; e.damageType = DamageType.Magical;
            e.areaRadius = 4.5f; e.attackRange = 1f;
            e.pointCost = 10; e.quotaReward = 350;
        });

        Make<EnemyData>("Assets/Data/Enemies/08_MisterMog.asset", e =>
        {
            e.displayName = "Мистер Мог"; e.color = new Color(1f, 0.85f, 0.1f); e.scale = 1.6f;
            e.maxHealth = 1000; e.damage = 150; e.moveSpeed = 8; e.attackCooldown = 5;
            e.physicalResist = 0.5f;
            e.attackKind = EnemyAttackKind.MeleeCircle; e.attackRange = 2.2f; e.areaRadius = 2.8f;
            e.pointCost = 12; /* в описании не указано, поставил 12 */ e.quotaReward = 500;
        });

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("Field of Justice: данные героев и врагов созданы в Assets/Data/");
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace("\\", "/");
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }

    private static T Make<T>(string path, System.Action<T> fill) where T : ScriptableObject
    {
        var existing = AssetDatabase.LoadAssetAtPath<T>(path);
        if (existing != null) return existing;

        T obj = ScriptableObject.CreateInstance<T>();
        fill(obj);
        AssetDatabase.CreateAsset(obj, path);
        return obj;
    }
}
