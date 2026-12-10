using System;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(CircleCollider2D))]
public sealed class KittenFall : MonoBehaviour
{
    Rigidbody2D body;
    RectTransform portrait;
    Action<int> landed;
    float restingTime;

    internal CircleCollider2D Shape { get; private set; }

    internal void Launch(RectTransform view, Vector2 start, float diameter, float gravity,
        PhysicsMaterial2D material, Action<int> onLanded)
    {
        portrait = view;
        landed = onLanded;
        body = GetComponent<Rigidbody2D>();
        Shape = GetComponent<CircleCollider2D>();
        Shape.radius = diameter * .5f;
        Shape.sharedMaterial = material;
        body.position = start;
        body.gravityScale = gravity;
        body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;
        body.velocity = new Vector2(RandomSide() * .12f, 0);
        SyncPortrait();
    }

    static int RandomSide() => UnityEngine.Random.value < .5f ? -1 : 1;

    void FixedUpdate()
    {
        // A kitten can balance on a peg or a divider. A small sideways push
        // breaks that equilibrium while leaving the landing to the simulation.
        if (body.velocity.sqrMagnitude > .025f)
        {
            restingTime = 0;
            return;
        }
        restingTime += Time.fixedDeltaTime;
        if (restingTime < .6f) return;
        body.AddForce(Vector2.right * RandomSide() * body.mass * .35f, ForceMode2D.Impulse);
        restingTime = 0;
    }

    void LateUpdate() => SyncPortrait();

    void SyncPortrait()
    {
        portrait.anchoredPosition = (Vector2)transform.position / PlinkoPhysicsBoard.UnitsPerPixel;
        portrait.localRotation = transform.rotation;
    }

    internal void EnterWell(int number)
    {
        if (landed == null) return;
        var report = landed;
        landed = null;
        body.simulated = false;
        Destroy(portrait.gameObject);
        Destroy(gameObject);
        report(number);
    }

    void OnDestroy()
    {
        if (portrait) Destroy(portrait.gameObject);
    }
}
