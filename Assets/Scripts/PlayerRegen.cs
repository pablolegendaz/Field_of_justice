using UnityEngine;

/// <summary>
/// Регенерация по таймеру (Кактус: 2% / 15 с, KSAS: 5% / 10 с).
/// Значения берутся из CharacterData. Рак у KSAS: +50% к регену за уровень.
/// </summary>
public class PlayerRegen : MonoBehaviour
{
    private PlayerStats stats;
    private float timer;

    private void Awake()
    {
        stats = GetComponent<PlayerStats>();
    }

    private void Update()
    {
        if (stats == null || stats.Data == null || stats.Health.IsDead) return;

        CharacterData d = stats.Data;
        if (d.regenIntervalSeconds <= 0f) return;

        timer += Time.deltaTime;
        if (timer < d.regenIntervalSeconds) return;
        timer = 0f;

        float multiplier = 1f;
        if (d.attackType == AttackType.Bomber) multiplier += 0.5f * stats.CancerLevel;

        stats.Health.HealPercentOfMax(d.regenPercentOfMax * multiplier);
    }
}
