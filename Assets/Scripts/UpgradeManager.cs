using UnityEngine;
using System.Collections.Generic;

public class UpgradeManager : MonoBehaviour
{
    public static UpgradeManager Instance;

    [Header("All Available Upgrades")]
    public List<UpgradeData> allUpgrades;

    void Awake()
    {
        if (Instance == null) Instance = this;
        ReplaceSweetTalker();
    }

    // Older saves: whoever bought Sweet Talker gets the perk that took its place
    private void ReplaceSweetTalker()
    {
        const string OldKey = "Upgrade_wrong_order_chance", NewID = "favorite_tip";
        if (!PlayerPrefs.HasKey(OldKey)) return;

        int maxLevel = allUpgrades.Find(u => u.upgradeID == NewID).maxLevel;
        PlayerPrefs.SetInt("Upgrade_" + NewID, Mathf.Min(PlayerPrefs.GetInt(OldKey), maxLevel));
        PlayerPrefs.DeleteKey(OldKey);
        PlayerPrefs.Save();
    }

    public int GetUpgradeLevel(string upgradeID)
    {
        UpgradeData data = allUpgrades.Find(u => u.upgradeID == upgradeID);
        return PlayerPrefs.GetInt("Upgrade_" + upgradeID, data != null && data.isOwnedFromStart ? 1 : 0); 
    }

    public int GetNextLevelCost(UpgradeData upgrade)
    {
        int currentLevel = GetUpgradeLevel(upgrade.upgradeID);
        if (currentLevel >= upgrade.maxLevel) return 999999; 

        // Calculates exponential cost: Base * (Multiplier ^ Level)
        float calculatedCost = upgrade.baseCost * Mathf.Pow(upgrade.costMultiplier, currentLevel);
        return Mathf.RoundToInt(calculatedCost);
    }

    public float GetCurrentStatValueByID(string upgradeID)
    {
        UpgradeData data = allUpgrades.Find(u => u.upgradeID == upgradeID);
        if (data != null)
        {
            int currentLevel = GetUpgradeLevel(data.upgradeID); 
            return data.baseStatValue + (data.statIncreasePerLevel * currentLevel);
        }
        
        Debug.LogWarning("Upgrade ID not found: " + upgradeID);
        return 0f;
    }

    public bool TryBuyUpgrade(UpgradeData upgrade)
    {
        int currentLevel = GetUpgradeLevel(upgrade.upgradeID);
        if (currentLevel >= upgrade.maxLevel) return false;

        int cost = GetNextLevelCost(upgrade);

        if (EconomyManager.Instance.TrySpendCoins(cost))
        {
            PlayerPrefs.SetInt("Upgrade_" + upgrade.upgradeID, currentLevel + 1);
            PlayerPrefs.Save();
            AudioManager.Instance.Play("BuyButton");
            TaskManager.Instance.ReportProgress(TaskGoalType.BuyUpgrades, 1);
            
            IngredientDispenser[] allDispensers = FindObjectsOfType<IngredientDispenser>(true);
            foreach (IngredientDispenser dispenser in allDispensers)
            {
                // New flavors go on the counter right away if there is a place left
                if (dispenser.ingredient != null && dispenser.ingredient.unlockID == upgrade.upgradeID && dispenser.ingredient.type == IngredientType.Flavor) FlavorShelf.Instance.PutOut(dispenser);
                dispenser.CheckUnlockState();
            }
            
            return true;
        }

        return false; 
    }
}