using UnityEngine;

public class PlayerMovement : MonoBehaviour
{
    // Movement speed in world units per second.
    public float moveSpeed = 5f;

    // Reference to the Rigidbody2D used for physics movement/rotation.
    // Assign in the inspector for best results.
    public Rigidbody2D rb;

    // Reference to the Camera used to convert mouse screen coordinates to world coordinates.
    public Camera cam;

    [Header("Shooting")]
    // Prefab for the bullet/projectile that will be instantiated when firing.
    public GameObject bulletPrefab;

    // The transform that represents the firing point (position + rotation) of the bullet.
    // Usually an empty child placed at the front of the player sprite.
    public Transform firePoint;

    // Minimum time (seconds) between shots — controls the fire rate.
    public float fireRate = 0.2f;

    // Time when the player is next allowed to fire. Managed by Update().
    private float nextFireTime = 0f;

    // Cached values for movement input and mouse world position.
    Vector2 movement;
    Vector2 mousePos;

    void Update()
    {
        // Read raw axis input for immediate, non-smoothed values (recommended for snappy 2D movement).
        // "Horizontal" returns -1/0/1 for left/no input/right and "Vertical" returns -1/0/1 for down/no input/up.
        movement.x = Input.GetAxisRaw("Horizontal");
        movement.y = Input.GetAxisRaw("Vertical");

        // Convert the current mouse screen position to world coordinates using the provided camera.
        // This is used to determine where the player should face.
        mousePos = cam.ScreenToWorldPoint(Input.mousePosition);

        // Fire when left mouse button (or configured "Fire1" input) is held and the cooldown has passed.
        // Time.time is the time since the game started in seconds.
        if (Input.GetButton("Fire1") && Time.time >= nextFireTime)
        {
            Shoot(); // instantiate a bullet at the firePoint
            nextFireTime = Time.time + fireRate; // schedule the next allowed fire time
        }
    }

    void FixedUpdate()
    {
        // Move the player's Rigidbody2D using MovePosition for smooth, interpolation-friendly movement.
        // We normalize the movement vector so diagonal movement isn't faster than axial movement.
        rb.MovePosition(rb.position + movement.normalized * moveSpeed * Time.fixedDeltaTime);

        // Calculate direction from the player to the mouse in world space.
        Vector2 lookDir = mousePos - rb.position;

        // Convert the direction to an angle in degrees (Atan2 returns radians).
        // Subtract 90 degrees if your sprite's forward axis points up (common for top-down sprites).
        float angle = Mathf.Atan2(lookDir.y, lookDir.x) * Mathf.Rad2Deg - 90f;

        // Set the Rigidbody2D rotation directly. This is appropriate for kinematic-style rotation.
        rb.rotation = angle;
    }

    void Shoot()
    {
        // Instantiate the bullet prefab at the fire point's position and rotation.
        // The bullet's script (if present) should handle its own lifetime, velocity, and collision damage.
        Instantiate(bulletPrefab, firePoint.position, firePoint.rotation);
    }
}
