using System;
using System.Collections.Generic;
using UnityEngine;

// The Canvas can resize independently of the 2D world. Both use the same
// board-local coordinates, converted to metres for the physics bodies.
public sealed class PlinkoPhysicsBoard : MonoBehaviour
{
    internal const float UnitsPerPixel = .01f;

    [SerializeField] PlinkoBoard board;
    [SerializeField] KittenFall bodyPrefab;
    [SerializeField, Range(0, 1)] float spawnSpread = .95f;
    [SerializeField, Min(.1f)] float gravityScale = .85f;
    [SerializeField, Range(0, .85f)] float bounciness = .4f;
    [SerializeField] PhysicsMaterial2D bounceMaterial;

    readonly HashSet<KittenFall> active = new HashSet<KittenFall>();
    Transform world;
    PhysicsMaterial2D material;
    int builtSize;
    internal float KittenSize
    {
        get
        {
            float leftPeg = board.GetWellCenter(1) - board.PegSpacing;
            float rightPeg = board.GetWellCenter(board.WellCount) + board.PegSpacing;
            float edgeGap = Mathf.Min(leftPeg, board.BoardWidth - rightPeg) - board.PegRadius;
            // Leave room to pass between the outermost peg and the side rail.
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
        float lastRight = board.GetWellCenter(board.WellCount) + board.PegSpacing * .5f;
        float margin = board.PegSpacing * .5f + KittenSize + board.PegRadius + 5;
        float left = Mathf.Max(0, firstLeft - margin);
        float right = Mathf.Min(board.BoardWidth, lastRight + margin);
        // Start narrowing below the last peg row, leaving room for a
        // kitten to pass under the two outer pegs before it reaches a rail.
        float guideStartY = entryY + KittenSize * .5f + 2;
        float guideEndY = entryY + 44;
        float floorY = entryY + 48;
        Rail("Левый ограничитель", new Vector2(left, -100), new Vector2(left, guideStartY),
            new Vector2(firstLeft, guideEndY), new Vector2(firstLeft, floorY));
        Rail("Правый ограничитель", new Vector2(right, -100), new Vector2(right, guideStartY),
            new Vector2(lastRight, guideEndY), new Vector2(lastRight, floorY));
        Rail("Дно", new Vector2(firstLeft, floorY), new Vector2(lastRight, floorY));

        for (int number = 1; number <= board.WellCount; number++)
        {
            float x = board.GetWellCenter(number);
            if (number > 1)
            {
                float divider = x - board.PegSpacing * .5f;
                Rail("Перегородка " + (number - 1), new Vector2(divider, entryY), new Vector2(divider, floorY));
            }
            var trigger = Child("Триггер лунки " + number, new Vector2(x, -entryY - 37) * UnitsPerPixel);
            var box = trigger.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = new Vector2(board.PegSpacing - KittenSize + 1, 22) * UnitsPerPixel;
            trigger.AddComponent<PlinkoWellTrigger>().Number = number;
        }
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
        world = null;
        material = null;
    }
}
