using UnityEngine;
using TMPro;

public class PlayerDamage : MonoBehaviour
{
    [Header("Player Health")]
    [SerializeField] private float maxHealth = 100f;
    private float currentHealth;

    [Header("UI References")]
    [SerializeField] private TMP_Text healthText;   // TMP Text für HP
    [SerializeField] private GameObject deathUI;    // Game Over UI

    [Header("Death Settings")]
    [SerializeField] private GameObject deathEffect;

    private bool isDead = false;

    void Start()
    {
        currentHealth = maxHealth;

        // 💡 Failsafe: Stelle sicher, dass der Text aktiv ist
        if (healthText != null)
            healthText.gameObject.SetActive(true);

        if (deathUI != null)
            deathUI.SetActive(false);

        UpdateHealthUI();
    }

    public void TakeDamage(float amount)
    {
        if (isDead || amount <= 0f) return;

        currentHealth -= amount;
        currentHealth = Mathf.Clamp(currentHealth, 0f, maxHealth);
        UpdateHealthUI();

        if (currentHealth <= 0f)
            Die();
    }

    private void Die()
    {
        if (isDead) return;
        isDead = true;

        Debug.Log("Player died!");

        if (deathEffect != null)
            Instantiate(deathEffect, transform.position, Quaternion.identity);

        if (deathUI != null)
            deathUI.SetActive(true);

        Time.timeScale = 0f; // Spiel einfrieren
    }

    private void UpdateHealthUI()
    {
        if (healthText != null)
        {
            healthText.text = $"HP: {currentHealth}";

            // Optional: Farbe je nach HP ändern
            if (currentHealth > maxHealth * 0.5f)
                healthText.color = Color.white;
            else if (currentHealth > maxHealth * 0.25f)
                healthText.color = Color.yellow;
            else
                healthText.color = Color.red;
        }
    }

    public void Heal(float amount)
    {
        if (isDead) return;
        currentHealth = Mathf.Min(currentHealth + amount, maxHealth);
        UpdateHealthUI();
    }

    public float GetCurrentHealth() => currentHealth;
}
