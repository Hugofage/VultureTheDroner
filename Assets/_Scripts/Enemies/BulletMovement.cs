using UnityEngine;

public class BulletMovement : MonoBehaviour
{
    [Header("Motion")]
    public float speed = 30f;

    [Header("Hit Settings")]
    [Tooltip("Damage dealt to the player per bullet.")]
    public int damage = 1;

    [Tooltip("Destroy the bullet as soon as it damages the player.")]
    public bool destroyOnHit = true;

    // Move forward every frame
    void Update()
    {
        transform.position += transform.forward * speed * Time.deltaTime;
    }

    // --- Collision handling ---
    // Works whether your bullet collider is a Trigger or not.
    private void OnTriggerEnter(Collider other) => TryHit(other);
    private void OnCollisionEnter(Collision c) { if (c != null) TryHit(c.collider); }

    private void TryHit(Collider col)
    {
        if (col == null) return;

        // Only count as a hit if the thing we touched (or its parent) actually
        // has the DroneHealth component. This prevents “instant hits” from
        // overlapping the shooter or random triggers.
        var droneHealth = col.GetComponentInParent<DRONER.Gameplay.DroneHealth>();
        if (droneHealth == null) return;

        droneHealth.TakeDamage(damage);

        if (destroyOnHit)
            Destroy(gameObject);
    }
}
