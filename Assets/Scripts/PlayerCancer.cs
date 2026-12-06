using UnityEngine;

/// <summary>
/// Штрафы рака: на 3 уровне -5% макс. HP каждые 15 с, на 4 уровне -5% каждые 10 с.
/// На 5 уровне смерть происходит сразу (PlayerStats.AddCancer).
/// Бонусы рака для каждого героя уже реализованы в самих атаках.
/// </summary>
public class PlayerCancer : MonoBehaviour
{
    private const float DamagePercentOfMax = 0.05f;

    private PlayerStats stats;
    private float timer;

    private void Awake()
    {
        stats = GetComponent<PlayerStats>();
    }

    private void Update()
    {
        if (stats == null || stats.Health == null || stats.Health.IsDead) return;

        int level = stats.CancerLevel;
        if (level < 3)
        {
            timer = 0f;
            return;
        }

        float interval = level == 3 ? 15f : 10f;
        timer += Time.deltaTime;
        if (timer < interval) return;
        timer = 0f;

        // Истинный урон: броня от рака не спасает
        stats.Health.TakeDamage(stats.Health.Max * DamagePercentOfMax, DamageType.True);
    }
}
