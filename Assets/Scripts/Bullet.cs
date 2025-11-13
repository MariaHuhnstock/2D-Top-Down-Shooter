using UnityEngine;

public class Bullet : MonoBehaviour
{
    public float speed = 10f;       // The movement speed of the bullet.
    public float lifetime = 2f;     // How long (in seconds) the bullet exists before being destroyed.
    public float damage = 10f;      // How much damage this bullet deals when hitting a target.
    public Rigidbody2D rb;          // Reference to the Rigidbody2D component for physics movement.

    void Start()
    {
        // If no Rigidbody2D is manually assigned in the inspector, try to find one on the same GameObject.
        if (rb == null)
            rb = GetComponent<Rigidbody2D>();

        // If a Rigidbody2D was found, apply velocity in the bullet’s facing direction (its local "up" axis).
        if (rb != null)
            rb.linearVelocity = transform.up * speed; // Moves the bullet forward using physics.
        else
            // Fallback: if no Rigidbody2D is found, move the bullet manually (non-physics movement).
            transform.Translate(transform.up * speed * Time.deltaTime, Space.World);

        // Automatically destroy the bullet after its lifetime expires to prevent memory leaks.
        Destroy(gameObject, lifetime);
    }

    void OnTriggerEnter2D(Collider2D hitInfo)
    {
        // Try to get a component that implements the IDamageable interface.
        // This allows the bullet to interact with any object that can take damage (e.g., enemies).
        var damageable = hitInfo.GetComponent<IDamageable>();
        if (damageable != null)
        {
            // Apply damage to the target using the TakeDamage() method from the interface.
            damageable.TakeDamage(damage);
        }

        // Log the name of the object that was hit (for debugging).
        Debug.Log("Hit: " + hitInfo.name);

        // Destroy the bullet immediately after impact to prevent multiple hits.
        Destroy(gameObject);
    }
}
