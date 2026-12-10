using System;
using System.Collections.Generic;
using UnityEngine;

// The Canvas can resize independently of the 2D world. Both use the same
// board-local coordinates, converted to metres for the physics bodies.
public sealed class PlinkoPhysicsBoard : MonoBehaviour
{
    internal const float UnitsPerPixel = .01f;
    const float SideWidth = 2;

    [SerializeField] PlinkoBoard board;
    [SerializeField] PlinkoNeonTheme theme;
    [SerializeField] KittenFall bodyPrefab;
    [SerializeField, Range(0, 1)] float spawnSpread = .95f;
    [SerializeField, Min(.1f)] float gravityScale = .85f;
    [SerializeField, Range(0, .85f)] float bounciness = .4f;
    [SerializeField] PhysicsMaterial2D bounceMaterial;

    readonly HashSet<KittenFall> active = new HashSet<KittenFall>();
    Transform world;
    RectTransform sideViews;
    PhysicsMaterial2D material;
    int builtSize;
    float SideSlope => board.PegSpacing * .5f / board.PegRowSpacing;
    float SideNormalScale => Mathf.Sqrt(1 + SideSlope * SideSlope);
    float LeftPeg => board.GetWellCenter(1) - board.PegSpacing;

    internal float KittenSize
    {
        get
        {
            float edgeGap = (LeftPeg - SideWidth) / SideNormalScale - board.PegRadius;
            // Clearance is measured perpendicular to the diagonal.
            return Mathf.Min(Mathf.Min(board.KittenSize, board.PegRowSpacing * .65f), edgeGap - 2);
        }
    }

    internal void Spawn(RectTransform portrait, Action<int> landed)
    {
        if (!world || builtSize != board.Bottom) Build();

        float offset = UnityEngine.Random.Range(-.5f, .5f) * board.PegSpacing * spawnSpread;
        Vector2 start = (board.SpawnPosition + Vector2.right * offset) * UnitsPerPixel;
        var kitten = Instantiate(bodyPrefab, start, Quaternion.identity, world);
        kitten.Launch(portrait, start, KittenSize * UnitsPerPixel, gravityScale, material, number =>
        {
            active.Remove(kitten);
            landed(number);
        });
        // At five spawns per second, cats should interact with the board
        // independently and leave narrow passages available to one another.
        foreach (var other in active)
            Physics2D.IgnoreCollision(kitten.Shape, other.Shape);
        active.Add(kitten);
    }

    internal void SetGuidesVisible(bool visible)
    {
        if (visible && (!world || builtSize != board.Bottom)) Build();
        if (sideViews && sideViews.gameObject.activeSelf != visible)
            sideViews.gameObject.SetActive(visible);
    }

    void Build()
    {
        Clear();
        builtSize = board.Bottom;
        world = new GameObject("Plinko · Physics 2D").transform;
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(world.gameObject, gameObject.scene);
        material = bounceMaterial ? Instantiate(bounceMaterial) : new PhysicsMaterial2D();
        material.bounciness = bounciness;

        foreach (RectTransform peg in board.Obstacles)
        {
            var circle = Child(peg.name, peg.anchoredPosition * UnitsPerPixel).AddComponent<CircleCollider2D>();
            circle.radius = peg.rect.width * .5f * UnitsPerPixel;
            circle.sharedMaterial = material;
        }

        float entryY = board.WellTop;
        float firstLeft = board.GetWellCenter(1) - board.PegSpacing * .5f;
        float floorY = entryY + 60;
        float lastPegY = entryY - 22;
        var lowerPeg = new Vector2(
            Mathf.Max(SideWidth, LeftPeg - (board.PegRadius + KittenSize + 2) * SideNormalScale), lastPegY);
        // Leave the entire spawn interval open above the narrow end of the field.
        float topLimit = board.SpawnPosition.x - board.PegSpacing * .5f - KittenSize * .5f - 2;
        float topY = Mathf.Max(0, lastPegY - (topLimit - lowerPeg.x) / SideSlope);
        var upper = new Vector2(lowerPeg.x + (lastPegY - topY) * SideSlope, topY);
        float guideY = entryY + KittenSize * .5f + 2;
        // Keep the passage beside the widest peg row clear before turning inward.
        var guideStart = new Vector2(Mathf.Max(SideWidth, lowerPeg.x - (guideY - lastPegY) * SideSlope), guideY);
        var guideEnd = new Vector2(firstLeft, entryY + 54);
        AddSides(upper, lowerPeg, guideStart, guideEnd, floorY);

        for (int divider = 1; divider < board.WellCount; divider++)
        {
            float x = firstLeft + divider * board.PegSpacing;
            Rail("Стенка лунки " + divider, new Vector2(x, entryY), new Vector2(x, floorY));
        }

        for (int number = 1; number <= board.WellCount; number++)
        {
            float x = board.GetWellCenter(number);
            Catch("Триггер лунки " + number, x - board.PegSpacing * .5f, x + board.PegSpacing * .5f,
                entryY, number);
        }
    }

    void Catch(string name, float left, float right, float entryY, int number)
    {
        var trigger = Child(name, new Vector2((left + right) * .5f, -entryY - 47) * UnitsPerPixel);
        var box = trigger.AddComponent<BoxCollider2D>();
        box.isTrigger = true;
        box.size = new Vector2(right - left - KittenSize + 1, 26) * UnitsPerPixel;
        trigger.AddComponent<PlinkoWellTrigger>().Number = number;
    }

    Vector2 Mirror(Vector2 point) => new Vector2(board.BoardWidth - point.x, point.y);

    void AddSides(Vector2 upper, Vector2 lowerPeg, Vector2 guideStart, Vector2 guideEnd, float floorY)
    {
        var roof = new Vector2(upper.x, -100);
        var floor = new Vector2(guideEnd.x, floorY);
        Rail("Граница поля", floor, guideEnd, guideStart, lowerPeg, upper, roof, Mirror(roof),
            Mirror(upper), Mirror(lowerPeg), Mirror(guideStart), Mirror(guideEnd), Mirror(floor), floor);

        sideViews = (RectTransform)new GameObject("Ограничители поля", typeof(RectTransform)).transform;
        sideViews.SetParent(board.transform, false);
        sideViews.SetAsLastSibling();
        sideViews.anchorMin = sideViews.anchorMax = sideViews.pivot = new Vector2(0, 1);
        sideViews.anchoredPosition = Vector2.zero;
        sideViews.sizeDelta = new Vector2(board.BoardWidth, floorY);
        DrawSide("Левый ограничитель", upper, lowerPeg);
        DrawSide("Правый ограничитель", Mirror(upper), Mirror(lowerPeg));
        DrawSide("Низ левого ограничителя", lowerPeg, guideStart);
        DrawSide("Низ правого ограничителя", Mirror(lowerPeg), Mirror(guideStart));
        DrawSide("Левая направляющая к лунке", guideStart, guideEnd);
        DrawSide("Правая направляющая к лунке", Mirror(guideStart), Mirror(guideEnd));
    }

    void DrawSide(string name, Vector2 from, Vector2 to)
    {
        var line = new GameObject(name, typeof(RectTransform), typeof(NeonGraphic)).GetComponent<NeonGraphic>();
        var rect = line.rectTransform;
        rect.SetParent(sideViews, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0, 1);
        Vector2 start = new Vector2(from.x, -from.y);
        Vector2 end = new Vector2(to.x, -to.y);
        Vector2 segment = end - start;
        rect.anchoredPosition = (start + end) * .5f;
        rect.sizeDelta = new Vector2(segment.magnitude, SideWidth);
        rect.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(segment.y, segment.x) * Mathf.Rad2Deg);
        line.SetGeometry(NeonGraphic.Shape.Panel, .5f, 0, 7);
        line.SetAppearance(theme.Neon, theme.Neon, theme.Neon, theme.Glow * .65f);
        line.raycastTarget = false;
    }

    GameObject Child(string name, Vector2 position)
    {
        var item = new GameObject(name);
        item.transform.SetParent(world, false);
        item.transform.localPosition = position;
        return item;
    }

    void Rail(string name, params Vector2[] points)
    {
        for (int i = 0; i < points.Length; i++)
            points[i] = new Vector2(points[i].x, -points[i].y) * UnitsPerPixel;
        var edge = Child(name, Vector2.zero).AddComponent<EdgeCollider2D>();
        edge.points = points;
        edge.sharedMaterial = bounceMaterial;
    }

    void OnDisable() => Clear();

    internal void Clear()
    {
        active.Clear();
        if (world)
        {
            world.gameObject.SetActive(false);
            Destroy(world.gameObject);
        }
        if (material) Destroy(material);
        if (sideViews)
        {
            sideViews.gameObject.SetActive(false);
            Destroy(sideViews.gameObject);
        }
        world = null;
        material = null;
        sideViews = null;
    }
}
