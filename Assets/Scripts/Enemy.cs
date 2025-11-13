using System.Xml.Linq;
using UnityEngine;

public class Enemy : MonoBehaviour, IDamageable
{
    [Header("Movement")]
    // Movement speed in world units per second.
    [SerializeField] private float speed = 3f;

    // Rotation speed in degrees per second (applies to Z axis in 2D).
    [SerializeField] private float rotationSpeed = 720f;

    // How close the enemy gets to the player before it stops moving.
    [SerializeField] private float stoppingDistance = 1.5f;

    [Header("Spawn Area (center + size on XY)")]
    // Center of the rectangular spawn area (world coordinates).
    [SerializeField] private Vector2 spawnAreaCenter = Vector2.zero;

    // Size (width, height) of the rectangular spawn area in world units.
    [SerializeField] private Vector2 spawnAreaSize = new Vector2(20f, 20f);

    // Z coordinate used when placing the enemy in the scene (useful to keep it on correct layer).
    [SerializeField] private float spawnZ = 0f;

    // Minimum distance the spawn position must have from the player (to avoid spawning on top of them).
    [SerializeField] private float minSpawnDistanceToPlayer = 5f;

    // Number of attempts the auto-spawn logic will try before giving up and using a fallback.
    [SerializeField] private int maxSpawnAttempts = 30;

    [Header("Spawn Safety")]
    [Tooltip("Layer mask used to avoid spawning inside obstacles (leave 0 to ignore).")]
    // Mask used for overlap checks to ensure we don't spawn inside colliders (obstacles).
    [SerializeField] private LayerMask spawnObstacleMask = 0;

    // Radius used for the overlap check when testing spawn clearance (world units).
    [SerializeField] private float spawnClearRadius = 0.5f;

    [Header("Health")]
    // Maximum health of the enemy.
    [SerializeField] private float maxHealth = 50f;

    // If true the enemy GameObject is destroyed on death; otherwise it's just deactivated.
    [SerializeField] private bool destroyOnDeath = true;

    [Header("Spawn Behavior")]
    [Tooltip("If true, the Enemy will choose a random spawn position in Start(). " +
             "Set false if a spawner is providing the position.")]
    // When true the enemy sets its own random spawn position in Start().
    [SerializeField] private bool allowAutoSpawnOnStart = true;

    // Public property to set/get the player transform externally (useful for spawners or pooling).
    public Transform Player
    {
        get => player;
        set => player = value;
    }

    // Allows an external spawner to override whether the enemy should auto-spawn on Start.
    public bool AllowAutoSpawnOnStart
    {
        get => allowAutoSpawnOnStart;
        set => allowAutoSpawnOnStart = value;
    }

    // Private fields
    private Transform player;         // Reference to the player transform
    private Rigidbody2D rb;           // Optional Rigidbody2D for physics movement
    private bool useRigidbody;        // True when a Rigidbody2D exists and should be used
    private float currentHealth;      // Tracks current health

    void Awake()
    {
        // Cache Rigidbody2D (if present) and remember whether we'll use physics-based movement.
        rb = GetComponent<Rigidbody2D>();
        useRigidbody = rb != null;

        // Initialize current health to the configured max.
        currentHealth = maxHealth;
    }

    void Start()
    {
        // If the player reference wasn't set externally, try to find the player by tag or by PlayerMovement type.
        if (player == null)
        {
            var playerObj = GameObject.FindWithTag("Player");
            if (playerObj != null)
                player = playerObj.transform;
            else
            {
                // Fallback: find the first object of type PlayerMovement in the scene (useful in projects without Player tag).
                var pm = Object.FindFirstObjectByType<PlayerMovement>();
                if (pm != null)
                    player = pm.transform;
            }
        }

        // Only choose a random spawn position if this enemy is allowed to auto-spawn.
        // A spawner script should set AllowAutoSpawnOnStart = false and position the enemy itself.
        if (allowAutoSpawnOnStart)
            transform.position = GetRandomSpawnPosition();

        // If we have a player reference, instantly rotate the enemy to face them (prevents visual pop).
        if (player != null)
            FacePlayerInstant();
    }

    // Physics-driven movement happens in FixedUpdate when using Rigidbody2D.
    void FixedUpdate()
    {
        if (!useRigidbody) return; // Skip physics movement when no Rigidbody2D is present.
        if (player == null) return; // Need a target to move toward.

        // Current position and target position as 2D vectors (Rigidbody2D uses 2D coordinates).
        Vector2 current = rb.position;
        Vector2 target = new Vector2(player.position.x, player.position.y);
        Vector2 toTarget = target - current;

        // Square of stopping distance for efficient magnitude checks (avoids costly sqrt).
        float sqrStop = stoppingDistance * stoppingDistance;

        // Move toward the player if we are further than stoppingDistance.
        if (toTarget.sqrMagnitude > sqrStop)
        {
            // MoveTowards ensures frame-rate independent movement when multiplied by Time.fixedDeltaTime.
            Vector2 newPos = Vector2.MoveTowards(current, target, speed * Time.fixedDeltaTime);
            rb.MovePosition(newPos); // Use MovePosition for kinematic-like smooth movement with Rigidbody2D.
        }

        // If the target vector is not negligible, rotate the rigidbody toward the desired angle.
        if (toTarget.sqrMagnitude > 0.0001f)
        {
            // Compute desired angle in degrees (Atan2 returns radians, convert to degrees).
            float desiredAngle = Mathf.Atan2(toTarget.y, toTarget.x) * Mathf.Rad2Deg;

            // Smoothly rotate toward the desired angle using MoveTowardsAngle to handle wrap-around.
            float newAngle = Mathf.MoveTowardsAngle(rb.rotation, desiredAngle, rotationSpeed * Time.fixedDeltaTime);
            rb.MoveRotation(newAngle); // Use MoveRotation so physics system handles the rotation smoothly.
        }
    }

    // Non-physics movement path executed in Update when no Rigidbody2D is present.
    void Update()
    {
        if (useRigidbody) return; // Skip non-physics movement when Rigidbody2D is used.
        if (player == null) return;

        // Convert positions to 2D for movement calculations, but write back with the configured spawnZ.
        Vector3 current3 = transform.position;
        Vector2 current = new Vector2(current3.x, current3.y);
        Vector2 target = new Vector2(player.position.x, player.position.y);
        Vector2 toTarget = target - current;
        float sqrStop = stoppingDistance * stoppingDistance;

        // Move transform directly if beyond stopping distance.
        if (toTarget.sqrMagnitude > sqrStop)
        {
            Vector2 newPos2 = Vector2.MoveTowards(current, target, speed * Time.deltaTime);
            transform.position = new Vector3(newPos2.x, newPos2.y, spawnZ); // Keep correct Z plane.
        }

        // Rotate transform directly to face the player when the vector is significant.
        if (toTarget.sqrMagnitude > 0.0001f)
        {
            float desiredAngle = Mathf.Atan2(toTarget.y, toTarget.x) * Mathf.Rad2Deg;
            float currentZ = transform.eulerAngles.z;
            // Smooth rotation using MoveTowardsAngle to avoid snapping over 360-degree boundary.
            float newZ = Mathf.MoveTowardsAngle(currentZ, desiredAngle, rotationSpeed * Time.deltaTime);
            transform.rotation = Quaternion.Euler(0f, 0f, newZ);
        }
    }

    private Vector3 GetRandomSpawnPosition()
    {
        float halfX = Mathf.Abs(spawnAreaSize.x) * 0.5f;
        float halfY = Mathf.Abs(spawnAreaSize.y) * 0.5f;

        // Fallback position (center) in case randomization fails.
        Vector3 fallback = new Vector3(spawnAreaCenter.x, spawnAreaCenter.y, spawnZ);

        int attempts = 0;

        // Precompute squared minimum distance to the player for fast checks.
        float minSqr = player != null ? (minSpawnDistanceToPlayer * minSpawnDistanceToPlayer) : 0f;

        // Try up to maxSpawnAttempts times to find a valid spawn location.
        while (attempts < Mathf.Max(1, maxSpawnAttempts))
        {
            attempts++;

            // Random point inside the spawn rectangle.
            float x = Random.Range(spawnAreaCenter.x - halfX, spawnAreaCenter.x + halfX);
            float y = Random.Range(spawnAreaCenter.y - halfY, spawnAreaCenter.y + halfY);
            Vector2 candidate2 = new Vector2(x, y);

            // If player exists, ensure candidate is sufficiently far away.
            if (player != null)
            {
                float dx = player.position.x - x;
                float dy = player.position.y - y;
                if (dx * dx + dy * dy < minSqr)
                    continue; // Too close to player, try again.
            }

            // If a spawn obstacle mask is provided and a positive clear radius,
            // ensure no colliders overlap the spawn point (prevents spawning inside walls/obstacles).
            if (spawnObstacleMask != 0 && spawnClearRadius > 0f)
            {
                Collider2D hit = Physics2D.OverlapCircle(candidate2, spawnClearRadius, spawnObstacleMask);
                if (hit != null)
                    continue; // Overlaps an obstacle, try again.
            }

            // Candidate passed all checks: return it with configured Z.
            return new Vector3(x, y, spawnZ);
        }

        // If no valid spot found within attempts, return fallback (center).
        return fallback;
    }

    private void FacePlayerInstant()
    {
        if (player == null) return;

        Vector2 toPlayer = new Vector2(player.position.x - transform.position.x, player.position.y - transform.position.y);
        if (toPlayer.sqrMagnitude < 0.0001f) return; // Too close / zero vector: nothing to do.

        float desiredAngle = Mathf.Atan2(toPlayer.y, toPlayer.x) * Mathf.Rad2Deg;

        if (useRigidbody && rb != null)
            rb.rotation = desiredAngle; // Immediately set rigidbody rotation.
        else
            transform.rotation = Quaternion.Euler(0f, 0f, desiredAngle); // Directly set transform rotation.
    }

    // IDamageable implementation
    public void TakeDamage(float amount)
    {
        if (amount <= 0f) return;

        currentHealth -= amount;
        Debug.Log($"{name} received {amount} damage. HP: {currentHealth}/{maxHealth}");

        if (currentHealth <= 0f)
            Die();
    }

    private void Die()
    {
        Debug.Log($"{name} died.");

        if (destroyOnDeath)
            Destroy(gameObject);
        else
            gameObject.SetActive(false);
    }
}
