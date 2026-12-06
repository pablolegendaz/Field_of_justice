using UnityEngine;

/// <summary>
/// Текущие (изменяемые) статы игрока. Копируются из CharacterData на старте,
/// потом их меняют казино, рак и т.д.
/// </summary>
[RequireComponent(typeof(Health))]
public class PlayerStats : MonoBehaviour
{
    public const int MaxCancerLevel = 5;
    public const int BaseLuck = 10;


    [SerializeField] private CharacterData data;

    public CharacterData Data => data;

    public float Damage { get; set; }
    public float AttackCooldown { get; set; }
    public float MoveSpeed { get; set; }

    /// <summary> 1 = базовая скорость атаки, +0.1 = +10%. Кулдаун делится на это число. </summary>
    public float AttackSpeedMultiplier { get; set; } = 1f;

    public int Luck { get; set; } = BaseLuck;
    public int CancerLevel { get; set; } = 0; // 0..5, на 5 игрок умирает

    public Health Health { get; private set; }

    private void Awake()
    {
        Health = GetComponent<Health>();
        ApplyData();
    }

    public void ApplyData()
    {
        if (data == null)
        {
            Debug.LogError("PlayerStats: не назначен Character Data на объекте " + name +
                           ". Перетащи ассет персонажа в поле Data.", this);
            return;
        }

        Damage = data.damage;
        AttackCooldown = data.attackCooldown;
        MoveSpeed = data.moveSpeed;
        AttackSpeedMultiplier = 1f;
        Luck = BaseLuck;
        CancerLevel = 0;
        Health.Init(data.maxHealth,
                    Mathf.Min(data.physicalResist, CasinoRules.MaxPlayerResist),
                    Mathf.Min(data.magicalResist, CasinoRules.MaxPlayerResist));
    }

    /// <summary> Подставить другого персонажа (понадобится для меню выбора). </summary>
    public void SetCharacter(CharacterData newData)
    {
        data = newData;
        ApplyData();
    }

    /// <summary> +1 уровень рака. На 5 уровне игрок сразу умирает. </summary>
    public void AddCancer()
    {
        if (Health.IsDead) return;

        CancerLevel = Mathf.Min(MaxCancerLevel, CancerLevel + 1);
        if (CancerLevel >= MaxCancerLevel) Health.Kill();
    }
}
