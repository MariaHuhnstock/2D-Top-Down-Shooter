using UnityEngine;

public class Enemy : MonoBehaviour, IDamageable
{
    [Header("Movement")]
    [SerializeField] private float speed = 3f;
    [SerializeField] private float rotationSpeed = 720f;
    [SerializeField] private float stoppingDistance = 1.5f;
    [SerializeField] private float detectionRadius = 8f;

    [Header("Spawn Area")]
    [SerializeField] private Vector2 spawnAreaCenter = Vector2.zero;
    [SerializeField] private Vector2 spawnAreaSize = new Vector2(20f, 20f);
    [SerializeField] private float spawnZ = 0f;
    [SerializeField] private float minSpawnDistanceToPlayer = 5f;
    [SerializeField] private int maxSpawnAttempts = 30;
    [SerializeField] private LayerMask spawnObstacleMask = 0;
    [SerializeField] private float spawnClearRadius = 0.5f;
    [SerializeField] private bool allowAutoSpawnOnStart = true;

    [Header("Health")]
    [SerializeField] private float maxHealth = 50f;
    [SerializeField] private bool destroyOnDeath = true;

    [Header("Attack Settings")]
    [SerializeField] private float damagePerHit = 10f;
    [SerializeField] private float attackInterval = 1f;
    [SerializeField] private float attackRangeOffset = 0.5f; // Schaden beginnt 0.5 vor stoppingDistance
    private float lastAttackTime = 0f;

    [Header("Drop")]
    [SerializeField] private GameObject coinPrefab;
    [SerializeField] private float coinDropChance = 1.0f;

    private Transform player;
    private Rigidbody2D rb;
    private bool useRigidbody;
    private float currentHealth;

    public Transform Player { get => player; set => player = value; }
    public bool AllowAutoSpawnOnStart { get => allowAutoSpawnOnStart; set => allowAutoSpawnOnStart = value; }

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        useRigidbody = rb != null;
        currentHealth = maxHealth;
    }

    void Start()
    {
        if (player == null)
        {
            var playerObj = GameObject.FindWithTag("Player");
            if (playerObj != null)
                player = playerObj.transform;
        }

        if (allowAutoSpawnOnStart)
            transform.position = GetRandomSpawnPosition();

        if (player != null)
            FacePlayerInstant();
    }

    void FixedUpdate()
    {
        if (!useRigidbody || player == null) return;

        Vector2 current = rb.position;
        Vector2 target = new Vector2(player.position.x, player.position.y);
        Vector2 toTarget = target - current;

        float sqrDist = toTarget.sqrMagnitude;
        float sqrDetect = detectionRadius * detectionRadius;
        float sqrStop = stoppingDistance * stoppingDistance;

        if (sqrDist <= sqrDetect && sqrDist > sqrStop)
        {
            Vector2 newPos = Vector2.MoveTowards(current, target, speed * Time.fixedDeltaTime);
            rb.MovePosition(newPos);

            float desiredAngle = Mathf.Atan2(toTarget.y, toTarget.x) * Mathf.Rad2Deg;
            float newAngle = Mathf.MoveTowardsAngle(rb.rotation, desiredAngle, rotationSpeed * Time.fixedDeltaTime);
            rb.MoveRotation(newAngle);
        }

        TryDealDamage();
    }

    void Update()
    {
        if (useRigidbody || player == null) return;

        Vector3 current3 = transform.position;
        Vector2 current = new Vector2(current3.x, current3.y);
        Vector2 target = new Vector2(player.position.x, player.position.y);
        Vector2 toTarget = target - current;

        float sqrDist = toTarget.sqrMagnitude;
        float sqrDetect = detectionRadius * detectionRadius;
        float sqrStop = stoppingDistance * stoppingDistance;

        if (sqrDist <= sqrDetect && sqrDist > sqrStop)
        {
            Vector2 newPos2 = Vector2.MoveTowards(current, target, speed * Time.deltaTime);
            transform.position = new Vector3(newPos2.x, newPos2.y, spawnZ);

            float desiredAngle = Mathf.Atan2(toTarget.y, toTarget.x) * Mathf.Rad2Deg;
            float currentZ = transform.eulerAngles.z;
            float newZ = Mathf.MoveTowardsAngle(currentZ, desiredAngle, rotationSpeed * Time.deltaTime);
            transform.rotation = Quaternion.Euler(0f, 0f, newZ);
        }

        TryDealDamage();
    }

    private void TryDealDamage()
    {
        if (player == null) return;

        float distanceToPlayer = Vector2.Distance(transform.position, player.position);

        if (distanceToPlayer <= stoppingDistance + attackRangeOffset)
        {
            if (Time.time - lastAttackTime >= attackInterval)
            {
                lastAttackTime = Time.time;
                PlayerDamage playerDamage = player.GetComponent<PlayerDamage>();
                if (playerDamage != null)
                {
                    playerDamage.TakeDamage(damagePerHit);
                    Debug.Log($"{name} fügt dem Spieler {damagePerHit} Schaden zu!");
                }
            }
        }
    }

    private Vector3 GetRandomSpawnPosition()
    {
        float halfX = spawnAreaSize.x * 0.5f;
        float halfY = spawnAreaSize.y * 0.5f;
        Vector3 fallback = new Vector3(spawnAreaCenter.x, spawnAreaCenter.y, spawnZ);
        int attempts = 0;
        float minSqr = player != null ? minSpawnDistanceToPlayer * minSpawnDistanceToPlayer : 0f;

        while (attempts < Mathf.Max(1, maxSpawnAttempts))
        {
            attempts++;
            float x = Random.Range(spawnAreaCenter.x - halfX, spawnAreaCenter.x + halfX);
            float y = Random.Range(spawnAreaCenter.y - halfY, spawnAreaCenter.y + halfY);
            Vector2 candidate2 = new Vector2(x, y);

            if (player != null)
            {
                float dx = player.position.x - x;
                float dy = player.position.y - y;
                if (dx * dx + dy * dy < minSqr) continue;
            }

            if (spawnObstacleMask != 0 && spawnClearRadius > 0f)
            {
                if (Physics2D.OverlapCircle(candidate2, spawnClearRadius, spawnObstacleMask) != null)
                    continue;
            }

            return new Vector3(x, y, spawnZ);
        }

        return fallback;
    }

    private void FacePlayerInstant()
    {
        if (player == null) return;
        Vector2 toPlayer = (Vector2)(player.position - transform.position);
        if (toPlayer.sqrMagnitude < 0.0001f) return;

        float desiredAngle = Mathf.Atan2(toPlayer.y, toPlayer.x) * Mathf.Rad2Deg;

        if (useRigidbody && rb != null)
            rb.rotation = desiredAngle;
        else
            transform.rotation = Quaternion.Euler(0f, 0f, desiredAngle);
    }

    public void TakeDamage(float amount)
    {
        if (amount <= 0f) return;

        currentHealth -= amount;
        Debug.Log($"{name} took {amount} damage. HP: {currentHealth}/{maxHealth}");

        if (currentHealth <= 0f)
            Die();
    }

    private void Die()
    {
        Debug.Log($"{name} gestorben.");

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
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectionRadius);
    }
}
