using UnityEngine;

/// <summary>
/// Базовый класс атаки героя: кулдаун + удержание ЛКМ.
/// Конкретные атаки наследуются от него.
/// </summary>
public abstract class PlayerAttack : MonoBehaviour
{
    /// <summary> Радиус большой зоны: общий для ауры Кактуса и взрыва KSAS (было 3.5 и 4, увеличено примерно в 3 раза). </summary>
    public const float BigAreaRadius = 11f;

    protected PlayerStats stats;
    protected PlayerAim aim;
    protected LayerMask enemyMask;

    private float nextAttackTime;

    public float CooldownRemaining => Mathf.Max(0f, nextAttackTime - Time.time);

    /// <summary> true = атака по ЛКМ, false = срабатывает сама (аура). </summary>
    protected virtual bool UsesButton => true;

    protected virtual float GetCooldown() => Mathf.Max(0.05f, stats.AttackCooldown / Mathf.Max(0.1f, stats.AttackSpeedMultiplier));

    public void Init(PlayerStats playerStats, PlayerAim playerAim, LayerMask mask)
    {
        stats = playerStats;
        aim = playerAim;
        enemyMask = mask;
        OnInitialized();
    }

    protected virtual void OnInitialized() { }

    protected virtual void Update()
    {
        if (stats == null || stats.Health.IsDead) return;

        if (UsesButton)
        {
            if (GameInput.Instance == null || !GameInput.Instance.IsAttackHeld()) return;
        }

        if (Time.time < nextAttackTime) return;
        nextAttackTime = Time.time + GetCooldown();
        Perform();
    }

    protected abstract void Perform();
}
