using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Вешается на игрока. Сам выбирает и добавляет нужную атаку по CharacterData.attackType.
/// </summary>
[RequireComponent(typeof(PlayerStats), typeof(PlayerAim))]
public class PlayerCombat : MonoBehaviour
{
    [Tooltip("Слой(и) врагов, по которым наносится урон")]
    [SerializeField] private LayerMask enemyMask;

    [Header("Отладка (потом выключить)")]
    [SerializeField] private bool showDebugHud = true;
    [SerializeField] private bool debugKeys = true; // R = +1 рак, K = -30 HP, G = +1000 золота

    private PlayerStats stats;
    private PlayerAim aim;
    private PlayerAttack current;

    private void Awake()
    {
        stats = GetComponent<PlayerStats>();
        aim = GetComponent<PlayerAim>();

        if (!TryGetComponent<PlayerRegen>(out _)) gameObject.AddComponent<PlayerRegen>();
        if (!TryGetComponent<PlayerCancer>(out _)) gameObject.AddComponent<PlayerCancer>();
        if (!TryGetComponent<PlayerSpectator>(out _)) gameObject.AddComponent<PlayerSpectator>();
    }

    private void Start()
    {
        if (current == null) Setup();
    }

    /// <summary> Вызывать после смены персонажа. </summary>
    public void Setup()
    {
        if (stats.Data == null) return;

        if (enemyMask.value == 0) enemyMask = LayerMask.GetMask("Enemy");
        if (enemyMask.value == 0)
            Debug.LogWarning("PlayerCombat: слой 'Enemy' не найден. Создай слой Enemy (Project Settings -> Tags and Layers), иначе атаки никого не заденут.", this);

        if (current != null) Destroy(current);

        switch (stats.Data.attackType)
        {
            case AttackType.PhysicalMageArc: current = gameObject.AddComponent<MageArcAttack>(); break;
            case AttackType.HeavyArcher:     current = gameObject.AddComponent<ArcherAttack>(); break;
            case AttackType.CactusAura:      current = gameObject.AddComponent<CactusAuraAttack>(); break;
            case AttackType.Bomber:          current = gameObject.AddComponent<BomberAttack>(); break;
        }

        current.Init(stats, aim, enemyMask);
    }

    private void Update()
    {
        if (!debugKeys || Keyboard.current == null) return;

        if (Keyboard.current.rKey.wasPressedThisFrame) stats.AddCancer();
        if (Keyboard.current.kKey.wasPressedThisFrame) stats.Health.TakeDamage(30f, DamageType.True);
        if (Keyboard.current.gKey.wasPressedThisFrame) GameState.AddGold(1000);
    }

    private void OnGUI()
    {
        if (!showDebugHud || stats == null || current == null) return;
        Health h = stats.Health;

        GUI.Label(new Rect(10, 10, 900, 24),
            $"HP {h.Current:0}/{h.Max:0}   CD {current.CooldownRemaining:0.0}s   Cancer {stats.CancerLevel}/5   Luck {stats.Luck}");
        GUI.Label(new Rect(10, 30, 900, 24),
            $"DMG {stats.Damage:0.#}   SPD {stats.MoveSpeed:0.#}   ATK-SPD x{stats.AttackSpeedMultiplier:0.00}   DEF {h.PhysicalResist * 100f:0}%/{h.MagicalResist * 100f:0}%   [R] cancer  [K] -30HP  [G] +1000 gold  [T] spawn");
    }
}
