using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(fileName = "NewRecipe", menuName = "IceCream/Recipe")]
public class IceCreamRecipe : ScriptableObject
{
    public string recipeName;
    public IceCreamIngredient baseCone;
    public List<IceCreamIngredient> flavors;
    public List<IceCreamIngredient> toppings;
    public int price;
    
    // Scoops the customer lets the player choose. They should come from this group, but any flavor is accepted.
    [HideInInspector] public int freeScoops = 0;
    [HideInInspector] public FlavorGroup freeGroup;
    [HideInInspector] public IceCreamIngredient missingFlavor; // What they wanted, but it's not on the counter
    
    public int ScoopCount => flavors.Count + freeScoops;

    [Header("Customer Dialogue")]
    public string[] orderLines;       // E.g. "I’d like strawberry and chocolate please!"
    public string[] correctResponseLines; // E.g. "Yum! Thanks!"
    public string[] wrongResponseLines;
}