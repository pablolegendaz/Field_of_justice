using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Единая точка входа для ввода. Висит на пустом объекте "GameInput" в сцене.
/// </summary>
public class GameInput : MonoBehaviour
{
    public static GameInput Instance { get; private set; }

    private PlayerInputActions inputActions;

    private void Awake()
    {
        Instance = this;

        inputActions = new PlayerInputActions();
        inputActions.Enable();
    }

    private void OnDestroy()
    {
        inputActions?.Disable();
        inputActions?.Dispose();
    }

    // ВАЖНО: действие в Input Actions должно называться "Move"
    // (у тебя было "Moverecrus" - скорее всего опечатка, переименуй в ассете).
    public Vector2 GetMovementVector()
    {
        return inputActions.Player.Move.ReadValue<Vector2>();
    }

    private Camera mainCam;

    /// <summary> Позиция мыши в мировых координатах. </summary>
    public Vector2 GetMouseWorldPosition()
    {
        if (Mouse.current == null) return Vector2.zero;

        if (mainCam == null)
        {
            mainCam = Camera.main;
            if (mainCam == null) mainCam = FindFirstObjectByType<Camera>();
            if (mainCam == null)
            {
                Debug.LogError("GameInput: в сцене нет камеры!");
                return Vector2.zero;
            }
        }

        Vector2 screen = Mouse.current.position.ReadValue();
        // Z = расстояние от камеры до плоскости игры (z = 0). Без этого
        // для перспективной камеры результат всегда равен позиции камеры.
        float depth = -mainCam.transform.position.z;
        Vector3 world = mainCam.ScreenToWorldPoint(new Vector3(screen.x, screen.y, depth));
        return world;
    }

    /// <summary> Кнопка взаимодействия E (автоматы, гоблин). </summary>
    public bool IsInteractPressed()
    {
        return Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
    }

    public bool IsAttackHeld()
    {
        return Mouse.current != null && Mouse.current.leftButton.isPressed;
    }
}
