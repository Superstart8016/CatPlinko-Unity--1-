using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
public sealed class PlinkoWellTrigger : MonoBehaviour
{
    internal int Number { get; set; }

    void OnTriggerEnter2D(Collider2D other)
    {
        var body = other.attachedRigidbody;
        if (body && body.TryGetComponent<KittenFall>(out var kitten))
            kitten.EnterWell(Number);
    }
}
