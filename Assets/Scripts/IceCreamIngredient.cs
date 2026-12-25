using UnityEngine;

public enum IngredientType { Base, Flavor, Topping }

public enum ToppingInteraction { InstantDrop, Shaker, TracePath, HoldToGrow, PlaceFree, DipBase, Grind }

[CreateAssetMenu(fileName = "NewIngredient", menuName = "IceCream/Ingredient")]
public class IceCreamIngredient : ScriptableObject
{
    public string ingredientName;
    public IngredientType type;
    public GameObject prefab; 
    public Sprite icon;       
    
    [Tooltip("The spot of the material's texture that has this ingredient's colour (for the scooping curl and the cream swirl)")]
    public Vector2 paletteUV;
    
    [Tooltip("How much this ingredient should move up from the previous one.")]
    public float stackHeight = 0.5f; 

    // --- NEW: Dynamic Pricing ---
    [Tooltip("How much this specific ingredient adds to the total order price.")]
    public int price; 
    
    public string unlockID;
    
    public string dialoguePrefix = "some";
    
    public ToppingInteraction interactionType = ToppingInteraction.InstantDrop;
    
    [Header("Single Pieces (PlaceFree only)")]
    [Tooltip("Used when only one is ordered, e.g. 'Cherry' for 'Cherries'.")]
    public string singularName;
    public int minPieces = 1;
    public int maxPieces = 1;
    
    [Header("Customer")]
    [Tooltip("Seconds of extra patience for each one ordered, for toppings that take a while.")]
    public float extraPatience = 0f;
    [Header("Mini Tutorial (first time a customer orders it)")]
    [Tooltip("Explains how to get it onto the ice cream. Leave empty for no tutorial.")]
    [TextArea] public string firstTimeHint;
    [Tooltip("Explains what to do once it's there (shake, draw, hold...).")]
    [TextArea] public string firstTimeUseHint;
}