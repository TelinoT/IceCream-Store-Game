using UnityEngine;
using System.Collections.Generic;
using System.Linq;

public class IceCreamStack : MonoBehaviour
{
    public List<IceCreamIngredient> addedIngredients = new();
    public List<GameObject> addedObjects = new();
    
    [Header("Teleportation Anchors")]
    public Transform visualParent;
    public Transform frontCounterAnchor; 

    [Tooltip("Lets the whole ice cream wobble when something lands on it")]
    public StackWobble wobble;

    public static bool hasCone;
    
    private float currentHeight = 0f;
    
    private Vector3 originalBackPos;
    private Quaternion originalBackRot;
    
    public static IceCreamStack Instance;

    void Awake()
    {
        Instance = this;
        hasCone = false;
    }

    void Start()
    {
        // Memorize the exact spot the workstation parent starts at
        if (visualParent != null)
        {
            originalBackPos = visualParent.position;
            originalBackRot = visualParent.rotation;
        }
    }

    // --- NEW: Teleportation Logic ---
    public void MoveToCounter(bool toFront)
    {
        Settle();
        
        if (visualParent != null)
        {
            if (toFront && frontCounterAnchor != null)
            {
                visualParent.position = frontCounterAnchor.position;
                visualParent.rotation = frontCounterAnchor.rotation;
            }
            else
            {
                // Snap exactly back to where it was initially built
                visualParent.position = originalBackPos;
                visualParent.rotation = originalBackRot;
            }
        }
    }

    public void Land(float strength)
    {
        if (wobble != null) wobble.Land(strength);
    }

    public void Settle()
    {
        if (wobble != null) wobble.Settle();
    }

    public bool HasBase() => addedIngredients.Any(i => i.type == IngredientType.Base);

    //old placing logic for just one scoop
    /*public void AddIngredient(IceCreamIngredient ingredient, GameObject visualObj)
    {
        if (ingredient.type == IngredientType.Base && HasBase()) return;
        if (ingredient.type != IngredientType.Base && !HasBase()) return;

        addedIngredients.Add(ingredient);
        addedObjects.Add(visualObj);
        
        if (Buttons.Instance != null) Buttons.Instance.UpdateServeUI();
    }*/
    
    public void AddIngredient(IceCreamIngredient ingredient, GameObject visualObj)
    {
        if (ingredient.type == IngredientType.Base && HasBase()) return;
        if (ingredient.type != IngredientType.Base && !HasBase()) return;

        addedIngredients.Add(ingredient);
        addedObjects.Add(visualObj);
        
        if (Buttons.Instance != null) Buttons.Instance.UpdateServeUI();
    }

    // For things the player picks up again
    public void RemoveIngredient(GameObject visualObj)
    {
        int index = addedObjects.IndexOf(visualObj);
        if (index < 0) return;

        addedIngredients.RemoveAt(index);
        addedObjects.RemoveAt(index);
        
        if (Buttons.Instance != null) Buttons.Instance.UpdateServeUI();
    }

    public int CountOf(IceCreamIngredient ingredient) => addedIngredients.Count(i => i == ingredient);

    // --- NEW: Helper method for DraggableBase to check the stack ---
    public int GetFlavorCount()
    {
        int count = 0;
        foreach (var item in addedIngredients)
        {
            if (item.type == IngredientType.Flavor) count++;
        }
        return count;
    }

    public void AddIngredient(IceCreamIngredient ingredient)
    {
        if (ingredient.type != IngredientType.Base && !HasBase()) return;

        // --- NEW: Count how many scoops we already have before adding this one ---
        int currentFlavorCount = addedIngredients.Count(i => i.type == IngredientType.Flavor);

        addedIngredients.Add(ingredient);

        if (ingredient.prefab != null && visualParent != null)
        {
            float offsetX = 0f;
            float offsetZ = 0f;

            if (ingredient.type == IngredientType.Flavor)
            {
                if (currentFlavorCount == 0)
                {
                    // 1st Scoop: Normal height increase
                    currentHeight += ingredient.stackHeight;
                }
                else if (currentFlavorCount == 1)
                {
                    // 2nd Scoop: OVERLAPS with the 1st! 
                    // We barely increase height (0.05f) just to prevent graphical Z-fighting.
                    currentHeight += 0.05f; 
                    
                    // Nudge it slightly to the side so the two scoops look nestled together
                    offsetX = Random.Range(-0.12f, 0.12f);
                    offsetZ = Random.Range(-0.12f, 0.12f);
                }
                else if (currentFlavorCount >= 2)
                {
                    // 3rd Scoop (or more): Pushed up perfectly on top of the first two
                    currentHeight += ingredient.stackHeight;
                }
            }
            else
            {
                // Bases and Toppings stack normally
                currentHeight += ingredient.stackHeight;
            }

            GameObject obj = Instantiate(ingredient.prefab, visualParent);
            
            // Apply the height and the new offset
            obj.transform.localPosition = new Vector3(offsetX, currentHeight, offsetZ);
            
            obj.transform.localRotation = Quaternion.Euler(
                Random.Range(-8f, 8f),   
                Random.Range(0f, 360f),  
                Random.Range(-8f, 8f)    
            );
        }
        
        if (Buttons.Instance != null) Buttons.Instance.UpdateServeUI();
    }

    // The sprinkles fall down from the jar at "from"
    public void RevealSprinkles(float progress, Vector3 from)
    {
        bool hasSpilled = false;
        for (int i = 0; i < addedObjects.Count; i++)
        {
            if (addedIngredients[i].type != IngredientType.Flavor) continue; // Only scoops carry sprinkles

            GameObject element = addedObjects[i];
            // Used-up toppings (like the sprinkle jar) destroy themselves but stay in this list
            if (element == null) continue;

            if (element.transform.childCount > 0)
            {
                Transform firstChild = element.transform.GetChild(0);
                firstChild.gameObject.SetActive(true); // Ensure the parent is on

                SprinkleGroup group = firstChild.GetComponent<SprinkleGroup>();
                if (group != null)
                {
                    group.RevealRandom(progress, from);
                    if (!hasSpilled) group.SpillStrays(2, from, visualParent);
                    hasSpilled = true;
                }
            }
        }
    }

    public const string FoodName = "Food";

    // Hands the finished ice cream over to the customer. The cone or cup stands exactly in the middle of the new
    // object, everything else is inside of a child, so it can be eaten.
    public GameObject TakeAway()
    {
        Settle();
        if (addedObjects.Count == 0 || addedObjects[0] == null) return null;

        Transform baseObject = addedObjects[0].transform;
        Transform treat = new GameObject("BoughtIceCream").transform;
        treat.SetPositionAndRotation(baseObject.position, visualParent.rotation);
        Transform food = new GameObject(FoodName).transform;
        food.SetParent(treat, false);
        food.localPosition = Vector3.up * 0.1f;

        List<Transform> parts = new List<Transform>();
        foreach (Transform child in visualParent) parts.Add(child);
        foreach (Transform part in parts)
        {
            if (!part.gameObject.activeSelf) continue; // An empty syrup bottle

            part.SetParent(part == baseObject ? treat : food, true);
            foreach (Collider col in part.GetComponentsInChildren<Collider>()) col.enabled = false;
        }
        return treat.gameObject;
    }

    public void ResetStack()
    {
        Settle();
        addedIngredients.Clear();
        addedObjects.Clear();
        currentHeight = 0f;

        foreach (Transform child in visualParent)
        {
            Destroy(child.gameObject);
        }
        
        hasCone = false;
    }

    public bool MatchesRecipe(IceCreamRecipe recipe)
    {
        if (!addedIngredients.Contains(recipe.baseCone)) return false;

        List<IceCreamIngredient> flavorCopy = new(recipe.flavors);
        List<IceCreamIngredient> stackFlavors = addedIngredients
            .Where(i => i.type == IngredientType.Flavor).ToList();

        int chosenByPlayer = 0;
        foreach (var flavor in stackFlavors)
        {
            if (!flavorCopy.Remove(flavor)) chosenByPlayer++;
        }

        if (flavorCopy.Count > 0 || chosenByPlayer != recipe.freeScoops) return false;

        List<IceCreamIngredient> toppingCopy = new(recipe.toppings);
        List<IceCreamIngredient> stackToppings = addedIngredients
            .Where(i => i.type == IngredientType.Topping).ToList();

        foreach (var topping in stackToppings)
        {
            if (!toppingCopy.Remove(topping)) return false;
        }

        return toppingCopy.Count == 0;
    } 
    
    // The flavors the player picked for the customer
    public List<IceCreamIngredient> GetChosenFlavors(IceCreamRecipe recipe)
    {
        List<IceCreamIngredient> ordered = new(recipe.flavors);
        return addedIngredients.Where(i => i.type == IngredientType.Flavor && !ordered.Remove(i)).Take(recipe.freeScoops).ToList();
    }

    public float GetCurrentHeight()
    {
        return currentHeight;
    }
}