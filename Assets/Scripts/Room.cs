using UnityEngine;

public enum RoomType { Start, Arena, Shop, Boss }

/// <summary>
/// Комната: пол, стены, проход слева с дверью, точка входа справа, углы для спавна.
/// Строится кодом (Build), префабы и спрайты не нужны.
/// </summary>
public class Room : MonoBehaviour
{
    private const float WallThickness = 1f;
    private const float GapHeight = 3.5f;

    public RoomType Type { get; private set; }
    public int ArenaIndex { get; private set; }
    public Vector2 Size { get; private set; }
    public Transform EntryPoint { get; private set; }

    private GameObject door;
    private GameObject exitTrigger;

    public void Build(RoomType type, int arenaIndex, Vector2 size, Color floorColor, bool hasExit)
    {
        Type = type;
        ArenaIndex = arenaIndex;
        Size = size;

        float w = size.x, h = size.y, t = WallThickness;
        Color wallColor = new Color(0.08f, 0.08f, 0.1f);

        // Пол
        Box("Floor", Vector2.zero, size, floorColor, -10, false);

        // Верх, низ, правая стена (вход только телепортом)
        Box("WallTop", new Vector2(0f, h / 2f + t / 2f), new Vector2(w + 2f * t, t), wallColor, -5, true);
        Box("WallBottom", new Vector2(0f, -(h / 2f + t / 2f)), new Vector2(w + 2f * t, t), wallColor, -5, true);
        Box("WallRight", new Vector2(w / 2f + t / 2f, 0f), new Vector2(t, h + 2f * t), wallColor, -5, true);

        // Левая стена с проходом
        float leftX = -(w / 2f + t / 2f);
        float fullH = h + 2f * t;
        if (hasExit)
        {
            float segH = (fullH - GapHeight) / 2f;
            float segY = GapHeight / 2f + segH / 2f;
            Box("WallLeftUp", new Vector2(leftX, segY), new Vector2(t, segH), wallColor, -5, true);
            Box("WallLeftDown", new Vector2(leftX, -segY), new Vector2(t, segH), wallColor, -5, true);

            door = Box("Door", new Vector2(leftX, 0f), new Vector2(t, GapHeight), new Color(0.8f, 0.15f, 0.15f), -4, true);

            exitTrigger = new GameObject("ExitTrigger");
            exitTrigger.transform.SetParent(transform, false);
            exitTrigger.transform.localPosition = new Vector2(leftX, 0f);
            var col = exitTrigger.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(t + 1f, GapHeight);
            exitTrigger.AddComponent<RoomExit>();
            exitTrigger.SetActive(false);
        }
        else
        {
            Box("WallLeft", new Vector2(leftX, 0f), new Vector2(t, fullH), wallColor, -5, true);
        }

        // Точка входа: правая сторона
        var entry = new GameObject("EntryPoint");
        entry.transform.SetParent(transform, false);
        entry.transform.localPosition = new Vector2(w / 2f - 3f, 0f);
        EntryPoint = entry.transform;
    }

    public void SetOpen(bool open)
    {
        if (door != null) door.SetActive(!open);
        if (exitTrigger != null) exitTrigger.SetActive(open);
    }

    /// <summary> Четыре угла комнаты (мировые координаты) для появления врагов. </summary>
    public Vector2[] GetSpawnPoints()
    {
        float ix = Size.x / 2f - 2f;
        float iy = Size.y / 2f - 2f;
        Vector2 c = transform.position;
        return new[]
        {
            c + new Vector2(-ix, -iy),
            c + new Vector2(-ix,  iy),
            c + new Vector2( ix, -iy),
            c + new Vector2( ix,  iy)
        };
    }

    private GameObject Box(string objName, Vector2 localPos, Vector2 size, Color color, int order, bool solid)
    {
        var go = new GameObject(objName);
        go.transform.SetParent(transform, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = new Vector3(size.x, size.y, 1f);

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = AttackVFX.SquareSprite;
        sr.color = color;
        sr.sortingOrder = order;

        if (solid)
        {
            go.AddComponent<BoxCollider2D>(); // размер 1x1, масштаб делает его нужным
            int wallLayer = LayerMask.NameToLayer("Wall");
            if (wallLayer >= 0) go.layer = wallLayer;
        }
        return go;
    }
}
