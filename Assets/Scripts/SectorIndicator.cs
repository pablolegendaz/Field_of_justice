using UnityEngine;

/// <summary>
/// Постоянный показ зоны удара в виде сектора (заливка + контур).
/// Строится для направления "вправо" и поворачивается через SetRotation.
/// Дочерний объект игрока, графика создаётся кодом.
/// </summary>
public class SectorIndicator
{
    private const int Segments = 28;

    private readonly GameObject root;
    private readonly Mesh mesh;
    private readonly LineRenderer outline;
    private Color currentFill;

    public SectorIndicator(Transform parent, float radius, float arcDegrees)
    {
        root = new GameObject("VFX_Sector");
        root.transform.SetParent(parent, false);

        // Заливка: веер треугольников от центра
        var verts = new Vector3[Segments + 2];
        var tris = new int[Segments * 3];
        verts[0] = Vector3.zero;
        for (int i = 0; i <= Segments; i++)
        {
            float a = (-arcDegrees / 2f + arcDegrees * i / Segments) * Mathf.Deg2Rad;
            verts[i + 1] = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * radius;
        }
        for (int i = 0; i < Segments; i++)
        {
            tris[i * 3] = 0;
            tris[i * 3 + 1] = i + 2;
            tris[i * 3 + 2] = i + 1;
        }

        mesh = new Mesh { name = "SectorIndicatorMesh" };
        mesh.vertices = verts;
        mesh.triangles = tris;
        mesh.RecalculateBounds();

        root.AddComponent<MeshFilter>().sharedMesh = mesh;
        var mr = root.AddComponent<MeshRenderer>();
        mr.sharedMaterial = AttackVFX.LineMaterial;
        mr.sortingOrder = -1;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;

        // Контур: центр -> дуга -> центр
        var lineGo = new GameObject("VFX_SectorOutline");
        lineGo.transform.SetParent(root.transform, false);
        outline = lineGo.AddComponent<LineRenderer>();
        outline.sharedMaterial = AttackVFX.LineMaterial;
        outline.useWorldSpace = false;
        outline.startWidth = outline.endWidth = 0.06f;
        outline.sortingOrder = 0;
        outline.numCapVertices = 2;
        outline.positionCount = Segments + 3;
        outline.SetPosition(0, Vector3.zero);
        for (int i = 0; i <= Segments; i++) outline.SetPosition(i + 1, verts[i + 1]);
        outline.SetPosition(Segments + 2, Vector3.zero);

        SetColors(new Color(1f, 1f, 1f, 0.15f), new Color(1f, 1f, 1f, 0.8f));
    }

    public void SetRotation(float angleDegrees)
    {
        if (root != null) root.transform.localRotation = Quaternion.Euler(0f, 0f, angleDegrees);
    }

    public void SetColors(Color fill, Color line)
    {
        if (root == null) return;

        if (fill != currentFill)
        {
            currentFill = fill;
            var colors = new Color[mesh.vertexCount];
            for (int i = 0; i < colors.Length; i++) colors[i] = fill;
            mesh.colors = colors;
        }
        outline.startColor = outline.endColor = line;
    }

    public void Destroy()
    {
        if (mesh != null) Object.Destroy(mesh);
        if (root != null) Object.Destroy(root);
    }
}
