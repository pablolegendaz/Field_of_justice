using System;
using UnityEngine;

public enum DamageType { Physical, Magical, True }

/// <summary>
/// Здоровье и защита. Используется и игроками, и врагами.
/// </summary>
public class Health : MonoBehaviour
{
    public float Max { get; private set; }
    public float Current { get; private set; }
    public float PhysicalResist { get; set; }   // 0..1
    public float MagicalResist { get; set; }    // 0..1
    public bool IsDead { get; private set; }

    public event Action<float, float> OnHealthChanged; // текущее, максимум
    public event Action<float, DamageType, GameObject> OnDamaged; // "сырой" урон до брони, тип, источник
    public event Action OnDied;

    public void Init(float max, float physResist, float magResist)
    {
        Max = max;
        Current = max;
        PhysicalResist = physResist;
        MagicalResist = magResist;
        IsDead = false;
        OnHealthChanged?.Invoke(Current, Max);
    }

    public void TakeDamage(float amount, DamageType type, GameObject source = null)
    {
        if (IsDead || amount <= 0f) return;

        float multiplier = type switch
        {
            DamageType.Physical => 1f - PhysicalResist,
            DamageType.Magical => 1f - MagicalResist,
            _ => 1f // истинный урон игнорирует броню
        };

        Current = Mathf.Max(0f, Current - amount * multiplier);
        OnHealthChanged?.Invoke(Current, Max);
        OnDamaged?.Invoke(amount, type, source);

        if (Current <= 0f)
        {
            IsDead = true;
            OnDied?.Invoke();
        }
    }

    public void Heal(float amount)
    {
        if (IsDead) return;
        Current = Mathf.Min(Max, Current + amount);
        OnHealthChanged?.Invoke(Current, Max);
    }

    public void HealPercentOfMax(float percent)
    {
        Heal(Max * percent);
    }

    /// <summary> Для казино: меняем максимум, текущее подрезаем. </summary>
    public void SetMax(float newMax)
    {
        Max = Mathf.Max(1f, newMax);
        Current = Mathf.Min(Current, Max);
        OnHealthChanged?.Invoke(Current, Max);
    }

    /// <summary> Изменить максимум на delta (казино). При росте текущее здоровье тоже растёт. </summary>
    public void ChangeMax(float delta)
    {
        if (IsDead) return;
        Max = Mathf.Max(1f, Max + delta);
        if (delta > 0f) Current += delta;
        Current = Mathf.Clamp(Current, 1f, Max);
        OnHealthChanged?.Invoke(Current, Max);
    }

    /// <summary> Мгновенная смерть (рак 5 уровня). Воскрешения в игре нет. </summary>
    public void Kill()
    {
        if (IsDead) return;
        Current = 0f;
        IsDead = true;
        OnHealthChanged?.Invoke(Current, Max);
        OnDied?.Invoke();
    }
}
