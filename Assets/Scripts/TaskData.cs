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
}