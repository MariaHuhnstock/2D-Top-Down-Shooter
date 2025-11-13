using UnityEngine;

public class Coin : MonoBehaviour
{
    public int coinValue = 1;           // Value of this coin
    public float rotationSpeed = 180f;  // Optional rotation for effect

    void Update()
    {
        // Simple rotation animation
        transform.Rotate(0f, 0f, rotationSpeed * Time.deltaTime);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        // Check if the colliding object is the player
        PlayerCoinCollector collector = other.GetComponent<PlayerCoinCollector>();
        if (collector != null)
        {
            // Add the coin value to the player's total
            collector.AddCoins(coinValue);

            // Destroy the coin object
            Destroy(gameObject);
        }
    }
}
