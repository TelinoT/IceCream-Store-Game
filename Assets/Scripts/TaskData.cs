using UnityEngine;

public enum TaskType { Daily, Lifetime }
public enum TaskGoalType 
{ 
    ServeCustomers, 
    EarnMoney, 
    SellPerfectIceCream, 
    AddSprinkles, 
    ServeCones, 
    BuyUpgrades,
    ServeCups,
    ServeScoops,
    ServeTripleScoops,
    ServeToppings,
    ServeIngredient,    // Needs an ingredient below
    ServeFast,          // With more than half of the patience left
    ServeInARow,        // Starts over after a mistake
    EarnTips,
    PetCat
}
[CreateAssetMenu(fileName = "NewTask", menuName = "Shop/TaskData")]
public class TaskData : ScriptableObject
{
    public string taskID;
    
    [Header("Settings")]
    public TaskType taskType;
    public TaskGoalType goalType;
    
    [Tooltip("How many times does the action need to be done?")]
    public int targetAmount = 10;
    [Tooltip("Only for ServeIngredient")]
    public IceCreamIngredient ingredient;

    [Header("Daily Tasks Only")]
    [Tooltip("Shows up from this player level on")]
    public int minLevel = 1;
    [Tooltip("Last player level that gets this task, 0 = no limit")]
    public int maxLevel = 0;

    [Header("Rewards")]
    public int coinReward = 50;
    public int xpReward = 10; 

    public string Title
    {
        get
        {
            switch (goalType)
            {
                case TaskGoalType.ServeCustomers: return "Serve Customers";
                case TaskGoalType.EarnMoney: return "Earn Money";
                case TaskGoalType.SellPerfectIceCream: return "Perfect Ice Creams";
                case TaskGoalType.AddSprinkles: return "Add Sprinkles";
                case TaskGoalType.ServeCones: return "Serve Cones";
                case TaskGoalType.BuyUpgrades: return "Buy Upgrades";
                case TaskGoalType.ServeCups: return "Serve Cups";
                case TaskGoalType.ServeScoops: return "Serve Scoops";
                case TaskGoalType.ServeTripleScoops: return "Serve Triple Scoops";
                case TaskGoalType.ServeToppings: return "Serve Toppings";
                case TaskGoalType.ServeIngredient: return ingredient.type == IngredientType.Flavor ? $"Scoops of {ingredient.ingredientName}" : $"Serve {ingredient.ingredientName}";
                case TaskGoalType.ServeFast: return "Serve Someone Quickly";
                case TaskGoalType.ServeInARow: return "Right Orders in a Row";
                case TaskGoalType.EarnTips: return "Earn Tips";
                case TaskGoalType.PetCat: return "Get Hearts from the Cat";
                default: return goalType.ToString();
            }
        }
    }

    // The whole thing in one line, like it's written on the notes: "3 perfect ice creams"
    public string Goal
    {
        get
        {
            switch (goalType)
            {
                case TaskGoalType.ServeCustomers: return $"Serve {targetAmount} customers";
                case TaskGoalType.EarnMoney: return $"Earn {targetAmount} coins";
                case TaskGoalType.SellPerfectIceCream: return $"{targetAmount} perfect ice creams";
                case TaskGoalType.AddSprinkles: return $"Sprinkles on {targetAmount} ice creams";
                case TaskGoalType.ServeCones: return $"{targetAmount} ice creams in a cone";
                case TaskGoalType.BuyUpgrades: return $"Buy {targetAmount} upgrades";
                case TaskGoalType.ServeCups: return $"{targetAmount} ice creams in a cup";
                case TaskGoalType.ServeScoops: return $"Serve {targetAmount} scoops";
                case TaskGoalType.ServeTripleScoops: return $"{targetAmount} triple scoops";
                case TaskGoalType.ServeToppings: return $"Serve {targetAmount} toppings";
                case TaskGoalType.ServeIngredient:
                    if (ingredient.type == IngredientType.Flavor) return $"{targetAmount} scoops of {ingredient.ingredientName}";
                    if (ingredient.interactionType == ToppingInteraction.DipBase) return $"{targetAmount} chocolate dipped cones";
                    return $"{targetAmount} ice creams with {ingredient.ingredientName.ToLower()}";
                case TaskGoalType.ServeFast: return $"Serve {targetAmount} people quickly";
                case TaskGoalType.ServeInARow: return $"{targetAmount} right orders in a row";
                case TaskGoalType.EarnTips: return $"Earn {targetAmount} coins in tips";
                case TaskGoalType.PetCat: return $"Get {targetAmount} hearts from the cat";
                default: return Title;
            }
        }
    }
}