using UnityEngine;

/// <summary>
/// Считает направление на курсор и поворачивает объект AimPivot.
/// Оружие/зона атаки будет дочерним объектом AimPivot.
/// </summary>
public class PlayerAim : MonoBehaviour
{
    [SerializeField] private Transform aimPivot;

    public Vector2 AimDirection { get; private set; } = Vector2.right;
    public float AimAngle { get; private set; }

    private void Update()
    {
        if (GameInput.Instance == null) return; // ошибку уже выводит Player

        Vector2 toMouse = GameInput.Instance.GetMouseWorldPosition() - (Vector2)transform.position;
        if (toMouse.sqrMagnitude < 0.0001f) return;

        AimDirection = toMouse.normalized;
        AimAngle = Mathf.Atan2(AimDirection.y, AimDirection.x) * Mathf.Rad2Deg;

        if (aimPivot != null)
            aimPivot.rotation = Quaternion.Euler(0f, 0f, AimAngle);
    }
}
