using UnityEngine;
using TMPro;

public class EconomyManager : MonoBehaviour
{
    public static EconomyManager Instance;

    public int coins = 0;
    public int xp = 0;

    public TextMeshProUGUI coinText;

    private const string CoinsKey = "Coins";
    private const string XPKey = "XP";
    
    [Header("Juice Settings")]
    public GameObject floatingTextPrefab; // Drag your FloatingHeartPrefab here!
    

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            LoadEconomy();
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        UpdateCoinText();
    }

    void Update()
    {
        /*if (coinText != null)
            coinText.text = PlayerPrefs.GetInt("Coins", 0) + " $$";
            */

        if (Input.GetKey(KeyCode.M))
        {
            coins += 1;
            SaveEconomy();
            UpdateCoinText();
        }
    }
    
    private int displayedCoins = 0;
    
    private void UpdateCoinText()
    {
        // Start the animation routine
        StopAllCoroutines();
        StartCoroutine(AnimateCoinCount());
    }

    // Add this new Coroutine
    private System.Collections.IEnumerator AnimateCoinCount()
    {
        float duration = 0.5f; // Faster is usually better for UI
        float elapsed = 0f;
    
        // Ensure we start from the current visual value
        // (This fixes the "jumping" issue if you click buy rapidly)
        float startValue = displayedCoins; 

        while (elapsed < duration)
        {
            // FIX: Use unscaledDeltaTime so it works while Paused (Time.timeScale = 0)
            elapsed += Time.unscaledDeltaTime; 
        
            // Calculate progress (0 to 1)
            float t = elapsed / duration;
        
            // Optional: Add 'SmoothStep' for a nicer curve
            // t = t * t * (3f - 2f * t); 

            displayedCoins = (int)Mathf.Lerp(startValue, coins, t);
    
            if (coinText != null) 
                coinText.text = Money.Text(displayedCoins);
        
            // FIX: Wait for the next "Real Time" frame, not "Game Time" frame
            yield return null; 
        }

        // Force exact value at the end
        displayedCoins = coins;
        if (coinText != null) coinText.text = Money.Text(displayedCoins);
    }

    public void AddReward(int coinAmount, int xpAmount)
    {
        coins = PlayerPrefs.GetInt("Coins", 0) ;
        
        coins += coinAmount;
        xp += xpAmount;
        
        TaskManager.Instance.ReportProgress(TaskGoalType.EarnMoney, coinAmount);
        
        if (LevelManager.Instance != null) LevelManager.Instance.CalculateLevel();

        SaveEconomy();

        //Debug.Log($"💰 +{coinAmount} coins | ⭐ +{xpAmount} XP");
        UpdateCoinText();
    }
    
    // A small number that pops up where the money lands
    public void ShowAmount(int dollars, Vector3 position)
    {
        FloatingText popup = Instantiate(floatingTextPrefab, position, Quaternion.identity).GetComponent<FloatingText>();
        popup.MakeSmall(0.8f, 0.14f, 1.5f);
        popup.SetText("+" + Money.Text(dollars));
    }
    
    public bool TrySpendCoins(int price)
    {
        if (coins >= price)
        {
            coins -= price;
            SaveEconomy(); // Auto-saves and updates the text animation!
            return true; // Purchase success
        }
        return false; // Not enough money
    }

    private void SaveEconomy()
    {
        PlayerPrefs.SetInt(CoinsKey, coins);
        PlayerPrefs.SetInt(XPKey, xp);
        PlayerPrefs.Save();
        UpdateCoinText();
    }

    public void LoadEconomy()
    {
        coins = PlayerPrefs.GetInt(CoinsKey, 0); // 0 as default
        xp = PlayerPrefs.GetInt(XPKey, 0);
        UpdateCoinText();
    }
}