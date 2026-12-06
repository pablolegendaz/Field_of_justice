using UnityEngine;

/// <summary>
/// Простые визуальные эффекты, созданные кодом (без префабов и спрайтов).
/// Потом можно заменить нормальной графикой.
/// </summary>
public static class AttackVFX
{
    private static Material lineMaterial;
    private static Sprite circleSprite;
    private static Sprite squareSprite;
    private static Sprite hexSprite;
    private static Sprite starSprite;
    private const int CircleSegments = 48;

    public static Material LineMaterial
    {
        get
        {
            if (lineMaterial == null)
            {
                Shader sh = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
                if (sh == null) sh = Shader.Find("Sprites/Default");
                if (sh == null) sh = Shader.Find("Hidden/Internal-Colored");
                lineMaterial = new Material(sh);
            }
            return lineMaterial;
        }
    }

    /// <summary> Белый круг диаметром 1 юнит. </summary>
    public static Sprite CircleSprite
    {
        get
        {
            if (circleSprite == null)
            {
                int size = 64;
                var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
                tex.filterMode = FilterMode.Bilinear;
                float r = size / 2f;
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r));
                        tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(r - d)));
                    }
                }
                tex.Apply();
                circleSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            }
            return circleSprite;
        }
    }

    /// <summary> Белый квадрат 1x1 юнит (для комнат и стен). </summary>
    public static Sprite SquareSprite
    {
        get
        {
            if (squareSprite == null)
            {
                var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
                tex.filterMode = FilterMode.Point;
                var pixels = new Color[16];
                for (int i = 0; i < pixels.Length; i++) pixels[i] = Color.white;
                tex.SetPixels(pixels);
                tex.Apply();
                squareSprite = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4);
            }
            return squareSprite;
        }
    }

    /// <summary> Шестиугольник (автоматы казино). </summary>
    public static Sprite HexagonSprite
    {
        get
        {
            if (hexSprite == null)
            {
                var poly = new Vector2[6];
                for (int i = 0; i < 6; i++)
                {
                    float a = i * 60f * Mathf.Deg2Rad;
                    poly[i] = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 0.5f;
                }
                hexSprite = MakePolygonSprite(poly);
            }
            return hexSprite;
        }
    }

    /// <summary> Четырёхконечная звезда (автомат лечения). </summary>
    public static Sprite StarSprite
    {
        get
        {
            if (starSprite == null)
            {
                var poly = new Vector2[8];
                for (int i = 0; i < 8; i++)
                {
                    float a = (90f + i * 45f) * Mathf.Deg2Rad;
                    float r = (i % 2 == 0) ? 0.5f : 0.17f;
                    poly[i] = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                }
                starSprite = MakePolygonSprite(poly);
            }
            return starSprite;
        }
    }

    private static Sprite MakePolygonSprite(Vector2[] poly)
    {
        int size = 128;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float cover = 0f;
                for (int sy = 0; sy < 2; sy++)
                {
                    for (int sx = 0; sx < 2; sx++)
                    {
                        var p = new Vector2((x + 0.25f + 0.5f * sx) / size - 0.5f, (y + 0.25f + 0.5f * sy) / size - 0.5f);
                        if (PointInPolygon(poly, p)) cover += 0.25f;
                    }
                }
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, cover));
            }
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
    }

    private static bool PointInPolygon(Vector2[] poly, Vector2 p)
    {
        bool inside = false;
        for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
        {
            if ((poly[i].y > p.y) != (poly[j].y > p.y) &&
                p.x < (poly[j].x - poly[i].x) * (p.y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x)
                inside = !inside;
        }
        return inside;
    }

    private static LineRenderer CreateLine(Color color, float width, bool loop, bool worldSpace)
    {
        var go = new GameObject("VFX_Line");
        var lr = go.AddComponent<LineRenderer>();
        lr.sharedMaterial = LineMaterial;
        lr.startColor = lr.endColor = color;
        lr.startWidth = lr.endWidth = width;
        lr.useWorldSpace = worldSpace;
        lr.loop = loop;
        lr.sortingOrder = 5;
        lr.numCapVertices = 2;
        return lr;
    }

    /// <summary> Линия-предупреждение (рывок босса). </summary>
    public static void Line(Vector2 from, Vector2 to, Color color, float duration)
    {
        var lr = CreateLine(color, 0.18f, false, true);
        lr.positionCount = 2;
        lr.SetPosition(0, from);
        lr.SetPosition(1, to);
        Object.Destroy(lr.gameObject, duration);
    }

    /// <summary> Вспышка сектора (дуга Максима). </summary>
    public static void Arc(Vector2 origin, float centerAngleDeg, float arcDeg, float radius, Color color, float duration)
    {
        var lr = CreateLine(color, 0.06f, false, true);
        int seg = 16;
        lr.positionCount = seg + 3;
        lr.SetPosition(0, origin);
        for (int i = 0; i <= seg; i++)
        {
            float a = (centerAngleDeg - arcDeg / 2f + arcDeg * i / seg) * Mathf.Deg2Rad;
            lr.SetPosition(i + 1, origin + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius);
        }
        lr.SetPosition(seg + 2, origin);
        Object.Destroy(lr.gameObject, duration);
    }

    /// <summary> Вспышка круга (взрыв KSAS). </summary>
    public static void Circle(Vector2 center, float radius, Color color, float duration)
    {
        var lr = CreateLine(color, 0.08f, true, true);
        lr.positionCount = CircleSegments;
        for (int i = 0; i < CircleSegments; i++)
        {
            float a = i * Mathf.PI * 2f / CircleSegments;
            lr.SetPosition(i, center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius);
        }
        Object.Destroy(lr.gameObject, duration);
    }

    /// <summary> Постоянное кольцо, дочернее к объекту (аура кактуса). </summary>
    public static LineRenderer CreateCircleRenderer(Transform parent, Color color, float width)
    {
        var lr = CreateLine(color, width, true, false);
        lr.transform.SetParent(parent, false);
        lr.positionCount = CircleSegments;
        SetCirclePositions(lr, 1f);
        return lr;
    }

    public static void SetCirclePositions(LineRenderer lr, float radius)
    {
        for (int i = 0; i < CircleSegments; i++)
        {
            float a = i * Mathf.PI * 2f / CircleSegments;
            lr.SetPosition(i, new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * radius);
        }
    }

    /// <summary> Полупрозрачная заливка круга, дочерняя к объекту. </summary>
    public static SpriteRenderer CreateFilledCircle(Transform parent, Color color)
    {
        var go = new GameObject("VFX_Fill");
        go.transform.SetParent(parent, false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = CircleSprite;
        sr.color = color;
        sr.sortingOrder = -1;
        return sr;
    }
}
