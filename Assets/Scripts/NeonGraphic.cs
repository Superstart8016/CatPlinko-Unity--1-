using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasRenderer))]
public sealed class NeonGraphic : MaskableGraphic
{
    public enum Shape { Panel, Dot, OpenWell }

    [SerializeField] Shape shape;
    [SerializeField, Min(0)] float radius = 10;
    [SerializeField, Min(0)] float rimWidth = 1.5f;
    [SerializeField, Min(0)] float glowRadius = 7;
    [SerializeField, Range(0, 1)] float glow = .3f;
    [SerializeField] Color fill = Color.clear;
    [SerializeField] Color gradientEnd = Color.clear;
    [SerializeField] Color rim = new Color32(168, 106, 255, 255);

    const int CornerSteps = 5;
    const int Perimeter = CornerSteps * 4;
    static readonly Vector2[] Directions = MakeDirections();

    public void SetAppearance(Color start, Color end, Color border, float intensity)
    {
        if (fill == start && gradientEnd == end && rim == border && glow == intensity) return;
        fill = start;
        gradientEnd = end;
        rim = border;
        glow = intensity;
        SetVerticesDirty();
    }

    public void SetGeometry(Shape value, float rounding, float outline, float spread)
    {
        shape = value;
        radius = rounding;
        rimWidth = outline;
        glowRadius = spread;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Rect rect = GetPixelAdjustedRect();
        if (rect.width <= 0 || rect.height <= 0) return;

        if (shape == Shape.OpenWell)
        {
            FilledRect(mesh, rect, 0, fill, gradientEnd);
            float line = Mathf.Min(rimWidth, rect.width * .25f);
            float length = rect.height - line;
            Stroke(mesh, new Rect(rect.xMin, rect.yMin + line, line, length));
            Stroke(mesh, new Rect(rect.xMax - line, rect.yMin + line, line, length));
            Stroke(mesh, new Rect(rect.xMin, rect.yMin, rect.width, line));
            return;
        }

        float rounding = shape == Shape.Dot ? Mathf.Min(rect.width, rect.height) * .5f : radius;
        if (rim.a > 0 && glow > 0 && glowRadius > 0) AddGlow(mesh, rect, rounding);
        if (rimWidth > 0 && rim.a > 0)
        {
            FilledRect(mesh, rect, rounding, rim, rim);
            rect = Expand(rect, -rimWidth);
            rounding = Mathf.Max(0, rounding - rimWidth);
        }
        if (rect.width > 0 && rect.height > 0) FilledRect(mesh, rect, rounding, fill, gradientEnd);
    }

    void Stroke(VertexHelper mesh, Rect line)
    {
        if (glow > 0 && glowRadius > 0) AddGlow(mesh, line, 0);
        FilledRect(mesh, line, 0, rim, rim);
    }

    void AddGlow(VertexHelper mesh, Rect rect, float rounding)
    {
        int start = mesh.currentVertCount;
        AddRing(mesh, rect, rounding, 0, glow);
        AddRing(mesh, rect, rounding, glowRadius * .45f, glow * .33f);
        AddRing(mesh, rect, rounding, glowRadius, 0);
        for (int ring = 0; ring < 2; ring++)
        for (int i = 0; i < Perimeter; i++)
        {
            int a = start + ring * Perimeter + i;
            int b = start + ring * Perimeter + (i + 1) % Perimeter;
            mesh.AddTriangle(a, b, a + Perimeter);
            mesh.AddTriangle(b, b + Perimeter, a + Perimeter);
        }
    }

    void AddRing(VertexHelper mesh, Rect rect, float rounding, float expand, float opacity)
    {
        Rect bounds = Expand(rect, expand);
        Color tint = rim;
        tint.a *= opacity;
        for (int i = 0; i < Perimeter; i++)
            mesh.AddVert(Point(bounds, rounding + expand, i), tint * color, Vector2.zero);
    }

    void FilledRect(VertexHelper mesh, Rect rect, float rounding, Color left, Color right)
    {
        if (left.a <= 0 && right.a <= 0) return;
        int center = mesh.currentVertCount;
        mesh.AddVert(rect.center, Color.Lerp(left, right, .5f) * color, Vector2.zero);
        for (int i = 0; i < Perimeter; i++)
        {
            Vector2 point = Point(rect, rounding, i);
            float u = (point.x - rect.xMin) / rect.width;
            mesh.AddVert(point, Color.Lerp(left, right, u) * color, Vector2.zero);
            mesh.AddTriangle(center, center + 1 + i, center + 1 + (i + 1) % Perimeter);
        }
    }

    static Vector2 Point(Rect rect, float rounding, int index)
    {
        rounding = Mathf.Min(rounding, Mathf.Min(rect.width, rect.height) * .5f);
        int corner = index / CornerSteps;
        float x = corner == 0 || corner == 3 ? rect.xMax - rounding : rect.xMin + rounding;
        float y = corner < 2 ? rect.yMax - rounding : rect.yMin + rounding;
        return new Vector2(x, y) + Directions[index] * rounding;
    }

    static Rect Expand(Rect r, float d) => Rect.MinMaxRect(r.xMin - d, r.yMin - d, r.xMax + d, r.yMax + d);

    static Vector2[] MakeDirections()
    {
        var directions = new Vector2[Perimeter];
        for (int i = 0; i < directions.Length; i++)
        {
            float angle = (i / CornerSteps + (i % CornerSteps) / (float)(CornerSteps - 1)) * Mathf.PI * .5f;
            directions[i] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
        }
        return directions;
    }
}
