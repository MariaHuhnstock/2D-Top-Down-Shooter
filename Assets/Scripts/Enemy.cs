using UnityEngine;

public class Enemy : MonoBehaviour, IDamageable
{
    [Header("Movement")]
    //How fast the enemy moves (world units per second)
    [SerializeField] private float speed = 3f;

    //Rotation speed in degrees per second. Higher values make the enemy turn faster.
    [SerializeField] private float rotationSpeed = 720f; // degrees per second (Z-axis)

    //Distance at which the enemy will stop moving toward the player (useful for melee range)
    [SerializeField] private float stoppingDistance = 1.5f;

    //Radius around the player within which the enemy will detect and pursue the player.
    [SerializeField] private float detectionRadius = 8f; // NEW: only chase if player inside this radius

    [Header("Spawn Area (center + size on XY)")]
    //World-space center of the rectangle used for random auto-spawning.
    [SerializeField] private Vector2 spawnAreaCenter = Vector2.zero;

    //Width/height of the rectangle used for random auto-spawning.
    [SerializeField] private Vector2 spawnAreaSize = new Vector2(20f, 20f);

    //Z coordinate to use when assigning spawn positions so enemies sit on the intended layer.
    [SerializeField] private float spawnZ = 0f;

    //Minimum allowed distance to the player when auto-spawning (prevents enemies spawning on top of the player)
    [SerializeField] private float minSpawnDistanceToPlayer = 5f;

    //How many random attempts are made to find a valid spawn location before falling back to the center.
    [SerializeField] private int maxSpawnAttempts = 30;

    [Header("Spawn Safety")]
    //Layer mask used to avoid spawning inside obstacles (leave 0 to skip the check).
    [SerializeField] private LayerMask spawnObstacleMask = 0;

    //Radius used for the overlap check when validating spawn locations (world units).
    [SerializeField] private float spawnClearRadius = 0.5f;

    [Header("Health")]
    //Maximum hit points for this enemy.
    [SerializeField] private float maxHealth = 50f;

    //If true, the GameObject is destroyed on death. If false, it is only deactivated (useful for pooling).
    [SerializeField] private bool destroyOnDeath = true;

    [Header("Spawn Behavior")]
    //If true, this enemy picks a random spawn position in Start(). A spawner/pool can disable this.
    [SerializeField] private bool allowAutoSpawnOnStart = true;

    // Public property to allow external systems (spawner, pool, tests) to set the player reference.
    public Transform Player { get => player; set => player = value; }

    // Allows external code (Spawner) to enable/disable auto-spawn behaviour.
    public bool AllowAutoSpawnOnStart { get => allowAutoSpawnOnStart; set => allowAutoSpawnOnStart = value; }

    private Transform player;     // Cached reference to the player's transform (target).
    private Rigidbody2D rb;       // Cached Rigidbody2D if present (null if not).
    private bool useRigidbody;    // True when rb != null and we should use physics-driven movement.
    private float currentHealth;  // Current health, starts at maxHealth.

    void Awake()
    {
        // Cache the Rigidbody2D component (if the GameObject has one).
        // Using GetComponent in Awake() once is cheaper than calling it repeatedly.
        rb = GetComponent<Rigidbody2D>();

        // Record whether to use the physics path. If rb is present we use FixedUpdate movement.
        useRigidbody = rb != null;

        // Initialize health to the maximum value.
        currentHealth = maxHealth;
    }

    void Start()
    {
        // If an external system hasn't set the Player property, try to find the player automatically.
        // We first attempt to find by tag (fast and common), then fall back to finding the PlayerMovement type.
        if (player == null)
        {
            var playerObj = GameObject.FindWithTag("Player");
            if (playerObj != null)
            {
                player = playerObj.transform;
            }
            else
            {
                // FindFirstObjectByType is useful in projects without standardized tags.
                var pm = Object.FindFirstObjectByType<PlayerMovement>();
                if (pm != null)
                    player = pm.transform;
            }
        }

        // If this enemy is allowed to auto-choose its spawn position, pick a random one now.
        // Spawners can set AllowAutoSpawnOnStart = false and position the enemy themselves.
        if (allowAutoSpawnOnStart)
            transform.position = GetRandomSpawnPosition();

        // Immediately face the player on spawn to avoid an unnatural rotation "snap" on the first frame.
        if (player != null)
            FacePlayerInstant();
    }

    // FixedUpdate is used for Rigidbody2D movement because physics updates run at fixed timesteps.
    void FixedUpdate()
    {
        // Early-out: only the physics path should run here, and we need a valid player reference.
        if (!useRigidbody || player == null) return;

        // Current and target positions as 2D vectors (Rigidbody2D works in 2D space).
        Vector2 current = rb.position;
        Vector2 target = new Vector2(player.position.x, player.position.y);
        Vector2 toTarget = target - current;

        // Use squared distances for comparisons to avoid computing square roots.
        float sqrDist = toTarget.sqrMagnitude;
        float sqrDetect = detectionRadius * detectionRadius;
        float sqrStop = stoppingDistance * stoppingDistance;

        // Only pursue the player if they are inside the detection radius (squared comparison).
        // Also check if the enemy is already within stopping distance to avoid jittery movement.
        if (sqrDist <= sqrDetect && sqrDist > sqrStop)
        {
            // MoveTowards computes a position along the line toward the target.
            // Multiply by Time.fixedDeltaTime so movement is frame-rate independent relative to physics steps.
            Vector2 newPos = Vector2.MoveTowards(current, target, speed * Time.fixedDeltaTime);

            // MovePosition is the recommended way to move kinematic-like rigidbodies smoothly.
            // It cooperates with the physics engine (interpolation, collision detection).
            rb.MovePosition(newPos);

            // Compute the desired angle using Atan2 (returns radians) and convert to degrees.
            // We use MoveTowardsAngle to smoothly rotate while handling the 360-degree wrap-around correctly.
            float desiredAngle = Mathf.Atan2(toTarget.y, toTarget.x) * Mathf.Rad2Deg;
            float newAngle = Mathf.MoveTowardsAngle(rb.rotation, desiredAngle, rotationSpeed * Time.fixedDeltaTime);

            // MoveRotation tells the physics engine to rotate the rigidbody to the target angle.
            rb.MoveRotation(newAngle);
        }
        // If the player is outside detection radius (sqrDist > sqrDetect) or inside stopping distance,
        // this branch does nothing — the enemy will remain where it is.
    }

    // Update is used when moving the transform directly because it runs every frame.
    void Update()
    {
        // Early-out: only run this path when we don't use a Rigidbody2D.
        if (useRigidbody || player == null) return;

        // Convert current position to Vector2 for calculations, keep spawnZ to write back correct depth.
        Vector3 current3 = transform.position;
        Vector2 current = new Vector2(current3.x, current3.y);
        Vector2 target = new Vector2(player.position.x, player.position.y);
        Vector2 toTarget = target - current;
        float sqrDist = toTarget.sqrMagnitude;
        float sqrDetect = detectionRadius * detectionRadius;
        float sqrStop = stoppingDistance * stoppingDistance;

        // Pursue only if player inside detection radius and further than stoppingDistance.
        if (sqrDist <= sqrDetect && sqrDist > sqrStop)
        {
            // Move the transform toward the player; use Time.deltaTime for frame-rate independent motion.
            Vector2 newPos2 = Vector2.MoveTowards(current, target, speed * Time.deltaTime);
            transform.position = new Vector3(newPos2.x, newPos2.y, spawnZ);

            // Smoothly rotate to face the movement direction using MoveTowardsAngle to avoid 360-degree snaps.
            float desiredAngle = Mathf.Atan2(toTarget.y, toTarget.x) * Mathf.Rad2Deg;
            float currentZ = transform.eulerAngles.z;
            float newZ = Mathf.MoveTowardsAngle(currentZ, desiredAngle, rotationSpeed * Time.deltaTime);
            transform.rotation = Quaternion.Euler(0f, 0f, newZ);
        }
        // Outside detection radius => the enemy stays put (no movement or rotation change from this script).
        // If you want different idle behavior (patrol, return-to-origin, look-around), implement it here.
    }

    private Vector3 GetRandomSpawnPosition()
    {
        // Compute half extents to sample inside the rectangle easily.
        float halfX = Mathf.Abs(spawnAreaSize.x) * 0.5f;
        float halfY = Mathf.Abs(spawnAreaSize.y) * 0.5f;

        // Fallback position if we can't find a valid random spot.
        Vector3 fallback = new Vector3(spawnAreaCenter.x, spawnAreaCenter.y, spawnZ);

        int attempts = 0;

        // If we have a player, precompute the squared minimum allowed distance to avoid sqrt later.
        float minSqr = player != null ? (minSpawnDistanceToPlayer * minSpawnDistanceToPlayer) : 0f;

        // Try repeatedly up to maxSpawnAttempts. Use Mathf.Max(1, maxSpawnAttempts) to ensure at least one try.
        while (attempts < Mathf.Max(1, maxSpawnAttempts))
        {
            attempts++;

            // Pick a random point inside the rectangle.
            float x = Random.Range(spawnAreaCenter.x - halfX, spawnAreaCenter.x + halfX);
            float y = Random.Range(spawnAreaCenter.y - halfY, spawnAreaCenter.y + halfY);
            Vector2 candidate2 = new Vector2(x, y);

            // If we have a player reference ensure the candidate is not inside the min distance.
            if (player != null)
            {
                float dx = player.position.x - x;
                float dy = player.position.y - y;
                if (dx * dx + dy * dy < minSqr)
                    continue; // Too close to player -> try again.
            }

            // If a spawn obstacle mask is provided and a positive clear radius is set,
            // test whether any colliders would overlap the spawn point; if so, try again.
            if (spawnObstacleMask != 0 && spawnClearRadius > 0f)
            {
                Collider2D hit = Physics2D.OverlapCircle(candidate2, spawnClearRadius, spawnObstacleMask);
                if (hit != null)
                    continue; // Overlaps obstacle -> try another spot.
            }

            // Candidate passed all checks -> return it with configured Z.
            return new Vector3(x, y, spawnZ);
        }

        // If no valid spot found after attempts, return center fallback.
        return fallback;
    }

    private void FacePlayerInstant()
    {
        if (player == null) return;

        Vector2 toPlayer = new Vector2(player.position.x - transform.position.x, player.position.y - transform.position.y);
        if (toPlayer.sqrMagnitude < 0.0001f) return; // Avoid invalid atan2 for near-zero vectors.

        float desiredAngle = Mathf.Atan2(toPlayer.y, toPlayer.x) * Mathf.Rad2Deg;

        // If using Rigidbody2D, set rb.rotation so the physics body is consistent.
        if (useRigidbody && rb != null)
            rb.rotation = desiredAngle;
        else
            transform.rotation = Quaternion.Euler(0f, 0f, desiredAngle);
    }

    public void TakeDamage(float amount)
    {
        if (amount <= 0f) return; // Ignore invalid damage amounts.

        currentHealth -= amount;

        // Helpful runtime log for debugging; consider removing or gating behind a debug flag in production.
        Debug.Log($"{name} took {amount} damage. HP: {currentHealth}/{maxHealth}");

        if (currentHealth <= 0f)
            Die();
    }

    [SerializeField] private GameObject coinPrefab;  // Coin prefab to drop
    [SerializeField] private float coinDropChance = 1.0f; // 1.0 = 100%, 0.5 = 50%

    private void Die()
    {
        Debug.Log($"{name} gestorben.");

        // Drop a coin with a certain probability
        if (coinPrefab != null && Random.value <= coinDropChance)
        {
            Instantiate(coinPrefab, transform.position, Quaternion.identity);
        }

        if (destroyOnDeath)
            Destroy(gameObject);
        else
            gameObject.SetActive(false);
    }

    void OnDrawGizmosSelected()
    {
        // Draw the detection radius as a yellow wire-sphere centered on the enemy's position.
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectionRadius);

        // Optionally you may also want to visualize the spawn area center/size when the object is selected.
        // (Left out to keep the gizmo focused on detection. Add more gizmos if helpful.)
    }
}
