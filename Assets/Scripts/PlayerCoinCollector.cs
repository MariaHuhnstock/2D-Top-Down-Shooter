using UnityEngine;
using TMPro;

public class PlayerCoinCollector : MonoBehaviour
{
    public int coins = 0;                    // Total collected coins
    public TextMeshProUGUI coinText;         // Reference to TMP text element

    void Start()
    {
        UpdateCoinUI();
    }

    public void AddCoins(int amount)
    {
        coins += amount;
        UpdateCoinUI();
    }

    private void UpdateCoinUI()
    {
        if (coinText != null)
            coinText.text = "Coins: " + coins;
        else
            Debug.LogWarning("Coin Text UI not assigned in Inspector!");
    }
}
