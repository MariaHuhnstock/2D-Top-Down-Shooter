using UnityEngine;

public class EnemySpawner : MonoBehaviour
{
    // Reference to the enemy prefab to instantiate.
    // Make sure the prefab has the Enemy component (or compatible script) attached.
    public GameObject enemyPrefab;

    // How many enemies to spawn when SpawnEnemies() is called (here invoked in Start()).
    public int enemyCount = 10;

    // Size of the rectangular spawn area (width, height) in world units.
    // The spawn rectangle is centered on (transform.position + spawnAreaCenter).
    public Vector2 spawnAreaSize = new Vector2(20, 20);

    // Optional offset relative to the spawner's transform to move the spawn area's center.
    public Vector2 spawnAreaCenter = Vector2.zero;

    // If true, newly spawned enemies will become children of this spawner in the hierarchy.
    // Keep in mind parenting affects local positions and can be useful for organizing objects.
    public bool parentToSpawner = false;

    // Called by Unity when the scene starts. We spawn enemies once here.
    void Start()
    {
        SpawnEnemies();
    }

    // Spawns 'enemyCount' instances of the provided prefab within the spawn rectangle.
    void SpawnEnemies()
    {
        // Safety check: ensure a prefab is assigned. If not, warn and abort.
        if (enemyPrefab == null)
        {
            Debug.LogWarning("EnemySpawner: No enemyPrefab assigned.");
            return;
        }

        // Warn if one of the spawn area dimensions is (approximately) zero.
        // This helps catch inspector mistakes where the spawn region was accidentally left collapsed.
        if (Mathf.Approximately(spawnAreaSize.x, 0f) || Mathf.Approximately(spawnAreaSize.y, 0f))
        {
            Debug.LogWarning($"EnemySpawner: spawnAreaSize contains 0 ({spawnAreaSize}). Check inspector values.");
        }

        // Compute the world-space center of the spawn rectangle by combining the spawner's position and the optional offset.
        Vector2 worldCenter = (Vector2)transform.position + spawnAreaCenter;

        // Keep the Z coordinate from the spawner so spawned objects share the same depth in the scene.
        float z = transform.position.z;

        // Loop 'enemyCount' times and instantiate enemies at random positions inside the spawn rectangle.
        for (int i = 0; i < enemyCount; i++)
        {
            // Pick a random X and Y inside the spawn rectangle.
            float x = Random.Range(worldCenter.x - spawnAreaSize.x * 0.5f, worldCenter.x + spawnAreaSize.x * 0.5f);
            float y = Random.Range(worldCenter.y - spawnAreaSize.y * 0.5f, worldCenter.y + spawnAreaSize.y * 0.5f);
            Vector3 spawnPos = new Vector3(x, y, z);

            // Instantiate the prefab at the chosen position with no rotation.
            GameObject go = Instantiate(enemyPrefab, spawnPos, Quaternion.identity);

            // If the spawned GameObject has an Enemy component, tell it NOT to auto-select its own random spawn.
            // This prevents the enemy from overwriting the position we just set here.
            var enemyComp = go.GetComponent<Enemy>();
            if (enemyComp != null)
            {
                enemyComp.AllowAutoSpawnOnStart = false;
            }

            // Optionally parent the spawned enemy under this spawner object in the hierarchy.
            // Passing 'true' keeps the world-space transform unchanged when re-parenting.
            if (parentToSpawner)
                go.transform.SetParent(transform, true);
        }
    }

    // Draw a red wireframe box in the editor when this object is selected,
    // showing the spawn area. Helpful for level design and debugging.
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Vector3 center = transform.position + (Vector3)spawnAreaCenter;
        Gizmos.DrawWireCube(center, new Vector3(spawnAreaSize.x, spawnAreaSize.y, 1f));
    }
}
