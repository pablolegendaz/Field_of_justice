using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(PlayerStats))]
public class Player : MonoBehaviour
{
    /// <summary> Все активные игроки (врагам нужно искать цели). </summary>
    public static readonly List<Player> All = new List<Player>();

    public Health Health => stats.Health;
    public PlayerStats Stats => stats;

    private Rigidbody2D rb;
    private PlayerStats stats;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        stats = GetComponent<PlayerStats>();

        // Атаки, HUD, рак, регенерация живут в PlayerCombat: добавляем автоматически
        if (!TryGetComponent<PlayerCombat>(out _)) gameObject.AddComponent<PlayerCombat>();
    }

    private void OnEnable() => All.Add(this);
    private void OnDisable() => All.Remove(this);

    private void FixedUpdate()
    {
        if (stats.Health.IsDead)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        if (GameInput.Instance == null)
        {
            Debug.LogError("Player: в сцене нет активного объекта со скриптом GameInput.", this);
            return;
        }

        Vector2 input = GameInput.Instance.GetMovementVector();
        rb.linearVelocity = input.normalized * stats.MoveSpeed;
    }
}
