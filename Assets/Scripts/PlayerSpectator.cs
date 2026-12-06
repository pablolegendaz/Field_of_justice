using UnityEngine;

/// <summary>
/// Режим наблюдателя: погибший игрок исчезает из мира и ничего не может делать,
/// а игра для остальных продолжается. Камера и так привязана к комнате.
/// </summary>
public class PlayerSpectator : MonoBehaviour
{
    public bool IsSpectating { get; private set; }

    private Health health;

    private void Awake()
    {
        health = GetComponent<Health>();
        health.OnDied += EnterSpectatorMode;
    }

    private void OnDestroy()
    {
        if (health != null) health.OnDied -= EnterSpectatorMode;
    }

    private void EnterSpectatorMode()
    {
        IsSpectating = true;

        foreach (Renderer r in GetComponentsInChildren<Renderer>(true)) r.enabled = false;
        foreach (Collider2D c in GetComponentsInChildren<Collider2D>(true)) c.enabled = false;

        var rb = GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.simulated = false;
        }
    }
}
