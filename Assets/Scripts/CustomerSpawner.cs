using UnityEngine;
using System.Collections.Generic;

public class CustomerSpawner : MonoBehaviour
{
    public static CustomerSpawner Instance;

    public GameObject customerPrefab;
    public Transform spawnPoint;
    
    [Header("Available Ingredients")]
    public List<IceCreamIngredient> availableBases;
    public List<IceCreamIngredient> availableFlavors;
    public List<IceCreamIngredient> availableToppings;
    
    [Header("Chocolate-Dipped Cones")]
    public IceCreamIngredient coneDip;
    [Range(0f, 1f)] public float dippedConeChance = 0.4f;

    [Header("Debug & Testing")]
    [Tooltip("Set to 0 for random scoops (1-3). Set to 1, 2, or 3 to force exact scoops for testing.")]
    public int forceScoopCount = 0;

    [Header("Dialogue Templates")]
    public string[] baseAndFlavorTemplates = new string[]
    {
        "Hi! A {0} with {1}, please.",
        "Can I get a {0} with {1}?",
        "Just a {0} with {1}, thanks!",
        "Um, I'll take a {0} with {1}, please.",
        "I thought about it the whole way here. A {0} with {1}, please!"
    };

    [Tooltip("For orders with the same flavor more than once, like \"two scoops of Coffee\"")]
    public string[] scoopTemplates = new string[]
    {
        "Hi! A {0} with {1}, please.",
        "Can I get {1} in a {0}?",
        "Just a {0} with {1}, thanks!",
        "Um, I'll take {1} in a {0}, please.",
        "Could you make me a {0} with {1}?"
    };

    public string[] toppingConnectors = new string[]
    {
        " And could you add ",
        " Oh, and can I have ",
        " Could I also get ",
        " Maybe with ",
        " And can you put on "
    };
    
    private static readonly string[] NumberWords = { "no", "one", "two", "three", "four", "five", "six" };
    
    [Tooltip("How often customers order something that today's tasks ask for")]
    [Range(0f, 1f)] public float taskOrderChance = 0.3f;
    
    [Range(0f, 1f)] public float chanceOneScoop = 0.6f;
    [Range(0f, 1f)] public float chanceTwoScoops = 0.3f;

    [Header("Inventions of Story Characters")]
    [Tooltip("How often other customers order an ice cream that a character invented")]
    [Range(0f, 1f)] public float inventionChance = 0.12f;
    [Tooltip("{0} = its name, {1} = what is in it")]
    public string[] inventionTemplates = new string[]
    {
        "One {0}, please! That's a {1}, right?",
        "Everybody keeps talking about {0}. A {1}, please!",
        "My friend said I have to try {0}. A {1}, please!"
    };

    [Header("Wishes (once the town is interesting)")]
    [Tooltip("How often a scoop is one of today's favorites")]
    [Range(0f, 1f)] public float favoriteChance = 0.6f;
    [Tooltip("How often customers ask for a favorite that is in the freezer")]
    [Range(0f, 1f)] public float missingChance = 0.45f;
    [Tooltip("How often they ask for one the player could buy already")]
    [Range(0f, 1f)] public float notOwnedChance = 0.15f;
    [Tooltip("How often customers let the player pick the flavor")]
    [Range(0f, 1f)] public float pickForMeChance = 0.13f;
    [Tooltip("For customers who let the player pick: {0} = base, {1} = scoops, {2} = toppings, {3} = what kind of flavor")]
    public string[] pickForMeTemplates = new string[]
    {
        "A {0} with {1}{2}, please. You pick the flavor, just something {3}!",
        "I can't decide. A {0} with {1}{2}, and can you pick something {3} for me?",
        "Surprise me! Something {3} in a {0}. I'd like {1}{2}."
    };
    [Tooltip("{0} = base, {1} = scoops, {2} = toppings, {3} = what kind of flavor, {4} = the missing flavor")]
    public string[] missingTemplates = new string[]
    {
        "Oh, no {4} today? Then you pick something. A {0} with {1}{2}, please.",
        "You don't have {4} today? Can you pick something else for me? A {0} with {1}{2}."
    };
    public string[] groupWords = new string[] { "fruity", "chocolatey", "cozy", "fun" };

    [Tooltip("Where someone who comes along stands, seen from the spawn point")]
    public Vector3 companionOffset = new Vector3(0.45f, 0f, 0.45f);

    void Awake()
    {
        Instance = this;
    }

    public void SpawnCustomer()
    {
        // The tutorial decides what its first customers want
        IceCreamRecipe tutorialRecipe = TutorialManager.Instance != null ? TutorialManager.Instance.GetNextRecipe() : null;
        
        // 1. Ask the VIP Manager if someone special is visiting today
        VIPCharacterData readyVIP = tutorialRecipe == null && VIPManager.Instance != null ? VIPManager.Instance.GetReadyVIP() : null;
        
        // 2. Pick the correct 3D Model
        VIPEncounter encounter = null;
        int encounterIndex = 0;
        if (readyVIP != null)
        {
            encounterIndex = PlayerPrefs.GetInt("VIP_Encounter_" + readyVIP.characterName, 0);
            encounter = readyVIP.encounters[encounterIndex];
        }
        GameObject prefabToSpawn = customerPrefab;
        if (encounter != null) prefabToSpawn = encounter.visitorPrefab != null ? encounter.visitorPrefab : readyVIP.vipPrefab;
        
        GameObject customer = Instantiate(prefabToSpawn, spawnPoint.position, Quaternion.identity);
        customer.transform.Rotate(0f, 90f, 0f);
        customer.AddComponent<CustomerWalker>();
        CustomerOrder order = customer.GetComponent<CustomerOrder>();
       
        // 3. Inject VIP Data directly into the prefab
        if (readyVIP != null)
        {
            order.isVIP = true;
            order.vipData = readyVIP;
            order.currentEncounter = encounter;
            if (encounter.companionPrefab != null)
            {
                GameObject companion = Instantiate(encounter.companionPrefab, spawnPoint.position + companionOffset, customer.transform.rotation);
                order.companion = companion.AddComponent<CustomerWalker>();
            }
            
            // Allow story-specific recipes!
            if (encounter.ordersInvention)
            {
                // Decided while talking, but all flavors have to be ready
                order.PrepareInvention(encounterIndex);
            }
            else if (order.currentEncounter.requiresOrder)
            {
                order.desiredRecipe = order.currentEncounter.specificOrder != null ? order.currentEncounter.specificOrder : GenerateDynamicRecipe();
                FlavorShelf.Instance.MakeRoomFor(order.desiredRecipe);
            }
        }
        else
        {
            order.desiredRecipe = tutorialRecipe != null ? tutorialRecipe : GenerateCustomerRecipe();
        }

        Buttons.Instance.currentCustomer = order;
        
        if (Buttons.Instance != null) 
        {
            Buttons.Instance.UpdateServeUI();
        }
    }
    
    private bool IsTaskOrder(IceCreamIngredient ingredient)
    {
        return TaskManager.Instance.IsWantedToday(ingredient) && Random.value < taskOrderChance;
    }

    // "Coffee and Pistacchio", "two scoops of Coffee" or "two scoops of Coffee and one of Pistacchio"
    private static string DescribeFlavors(List<string> names, out bool hasDoubles)
    {
        List<string> different = new List<string>();
        foreach (string name in names)
        {
            if (!different.Contains(name)) different.Add(name);
        }
        hasDoubles = different.Count < names.Count;

        if (hasDoubles)
        {
            int CountOf(string name) => names.FindAll(n => n == name).Count;
            different.Sort((a, b) => CountOf(b).CompareTo(CountOf(a)));
            string text = $"{NumberWords[CountOf(different[0])]} scoops of {different[0]}";
            return different.Count > 1 ? $"{text} and one of {different[1]}" : text;
        }

        if (different.Count == 1) return different[0];
        if (different.Count == 2) return $"{different[0]} and {different[1]}";
        return $"{different[0]}, {different[1]}, and {different[2]}";
    }

    private IceCreamRecipe GenerateCustomerRecipe()
    {
        IceCreamRecipe invention = VIPManager.Instance != null && Random.value < inventionChance ? VIPManager.Instance.GetFamousInvention() : null;
        if (invention == null) return GenerateDynamicRecipe();

        string template = inventionTemplates[Random.Range(0, inventionTemplates.Length)];
        invention.orderLines = new string[] { string.Format(template, invention.recipeName, Describe(invention)) };
        invention.correctResponseLines = new string[] { "Wow, it really is that good!", "Oh, so this is the one everybody means. I love it!" };
        invention.wrongResponseLines = new string[] { "Hmm, I think the real one tastes different." };
        return invention;
    }

    // "Cone with Raspberry and Coffee, and some Sprinkles on top"
    public static string Describe(IceCreamRecipe recipe)
    {
        string text = $"{recipe.baseCone.ingredientName} with {DescribeFlavors(recipe.flavors.ConvertAll(f => f.ingredientName), out _)}";
        foreach (IceCreamIngredient topping in recipe.toppings)
        {
            string amount = topping.interactionType == ToppingInteraction.PlaceFree ? $"one {topping.singularName}" : $"{topping.dialoguePrefix} {topping.ingredientName}";
            text += $", and {amount} on top";
        }
        return text;
    }

    // --- WISHES ---

    // Decides what is special about this order. Returns true if the player picks all the flavors.
    private bool PlanWishes(IceCreamRecipe recipe, List<IceCreamIngredient> onCounter, int scoopCount)
    {
        recipe.missingFlavor = null;
        if (!TownCalendar.Instance.IsOn) return false;

        // Flavors with their own way of scooping are explained when they are ordered, so that comes first
        TutorialManager tutorial = TutorialManager.Instance;
        if (tutorial != null && onCounter.Exists(tutorial.IsNew)) return false;

        if (Random.value < pickForMeChance)
        {
            recipe.freeScoops = scoopCount;
            recipe.freeGroup = onCounter[Random.Range(0, onCounter.Count)].group; // There is always something that fits
            return true;
        }

        int level = LevelManager.Instance.GetLevel(EconomyManager.Instance.xp);
        List<IceCreamIngredient> missing = TownCalendar.Instance.Favorites.FindAll(f => !FlavorShelf.Instance.IsOnCounter(f));
        List<IceCreamIngredient> inFreezer = missing.FindAll(FlavorShelf.Instance.IsOwned);
        List<IceCreamIngredient> inShop = missing.FindAll(f => !FlavorShelf.Instance.IsOwned(f) && UpgradeManager.Instance.allUpgrades.Exists(u => u.upgradeID == f.unlockID && u.requiredLevel <= level));

        List<IceCreamIngredient> wanted = null;
        if (inFreezer.Count > 0 && Random.value < missingChance) wanted = inFreezer;
        else if (inShop.Count > 0 && Random.value < notOwnedChance) wanted = inShop;
        if (wanted == null) return false;

        recipe.missingFlavor = wanted[Random.Range(0, wanted.Count)];
        recipe.freeGroup = recipe.missingFlavor.group;
        return false;
    }

    // One of today's favorites, or null if this scoop has nothing to do with the day
    private IceCreamIngredient PickFavorite(IceCreamRecipe recipe)
    {
        if (!TownCalendar.Instance.IsOn || Random.value >= favoriteChance) return null;

        List<IceCreamIngredient> favorites = TownCalendar.Instance.Favorites.FindAll(f => FlavorShelf.Instance.IsOnCounter(f) || f == recipe.missingFlavor);
        return favorites.Count > 0 ? favorites[Random.Range(0, favorites.Count)] : null;
    }

    // Toppings, cone and the number of scoops are always decided by the customer, only the flavor is up to the player
    private string DescribeWish(IceCreamRecipe recipe, string baseName, List<string> flavorNames, List<string> toppingTexts)
    {
        string word = groupWords[(int)recipe.freeGroup];
        string scoops = recipe.freeScoops == 1 ? "one scoop" : $"{NumberWords[recipe.freeScoops]} scoops";
        bool isPickForMe = recipe.missingFlavor == null;
        if (!isPickForMe) scoops += $" of something {word}";
        if (flavorNames.Count > 0) scoops = $"{DescribeFlavors(flavorNames, out _)} and {scoops}";

        string toppings = "";
        for (int i = 0; i < toppingTexts.Count; i++) toppings += (i == toppingTexts.Count - 1 ? " and " : ", ") + toppingTexts[i];

        string[] templates = isPickForMe ? pickForMeTemplates : missingTemplates;
        return string.Format(templates[Random.Range(0, templates.Length)], baseName, scoops, toppings, word, isPickForMe ? "" : recipe.missingFlavor.ingredientName);
    }

    private IceCreamRecipe GenerateDynamicRecipe()
    {
        IceCreamRecipe newRecipe = ScriptableObject.CreateInstance<IceCreamRecipe>();
        newRecipe.flavors = new List<IceCreamIngredient>();
        newRecipe.toppings = new List<IceCreamIngredient>();
        
        List<IceCreamIngredient> unlockedFlavors = availableFlavors.FindAll(FlavorShelf.Instance.IsOnCounter);
            
        List<IceCreamIngredient> unlockedToppings = availableToppings.FindAll(t => 
            string.IsNullOrEmpty(t.unlockID) || UpgradeManager.Instance.GetUpgradeLevel(t.unlockID) >= 1);

        if (unlockedFlavors.Count == 0) unlockedFlavors = availableFlavors;

        // --- BASE & FLAVORS ---
        IceCreamIngredient chosenBase = availableBases[Random.Range(0, availableBases.Count)];
        newRecipe.baseCone = chosenBase;
        int totalPrice = chosenBase.price;
        string baseName = chosenBase.ingredientName;
        
        bool isCone = chosenBase.prefab != null && chosenBase.prefab.TryGetComponent(out DraggableBase baseObject) && baseObject.isCone;
        if (coneDip != null && isCone && UpgradeManager.Instance.GetUpgradeLevel(coneDip.unlockID) >= 1 && (Random.value < dippedConeChance || IsTaskOrder(coneDip)))
        {
            newRecipe.toppings.Add(coneDip);
            totalPrice += coneDip.price;
            baseName = coneDip.ingredientName + " " + baseName;
        }
        
        Debug.Log(totalPrice);

        int scoopCount = forceScoopCount > 0 ? forceScoopCount : 1;
        if (forceScoopCount == 0)
        {
            float roll = Random.value + UpgradeManager.Instance.GetCurrentStatValueByID("flavor_craze") / 100f;
            if (roll <= chanceOneScoop) scoopCount = 1;
            else if (roll <= chanceOneScoop + chanceTwoScoops) scoopCount = 2;
            else scoopCount = 3;
        }
        scoopCount = Mathf.Clamp(scoopCount, 1, 3);
        
        bool isPickForMe = PlanWishes(newRecipe, unlockedFlavors, scoopCount);
        
        List<string> flavorNames = new List<string>();
        for (int i = 0; i < scoopCount && !isPickForMe; i++)
        {
            IceCreamIngredient chosenFlavor = unlockedFlavors[Random.Range(0, unlockedFlavors.Count)];
            IceCreamIngredient taskFlavor = unlockedFlavors.Find(IsTaskOrder);
            IceCreamIngredient favorite = PickFavorite(newRecipe);
            if (favorite != null) chosenFlavor = favorite;
            if (taskFlavor != null) chosenFlavor = taskFlavor;
            
            if (!FlavorShelf.Instance.IsOnCounter(chosenFlavor) && chosenFlavor == newRecipe.missingFlavor)
            {
                newRecipe.freeScoops++;
                continue;
            }
            newRecipe.flavors.Add(chosenFlavor);
            totalPrice += chosenFlavor.price;
            Debug.Log(totalPrice);
            flavorNames.Add(chosenFlavor.ingredientName);
        }

        // --- NEW: WEIGHTED TOPPING MATH ---
        int toppingCount = 0;
        
        float topRoll = Random.value;
        
        float toppingCrazeBonus = UpgradeManager.Instance.GetCurrentStatValueByID("topping_craze") / 100f;
        topRoll += toppingCrazeBonus;
        
        if (unlockedToppings.Count > 0)
        {
            if (topRoll <= 0.35f) toppingCount = 0;      // Base 35% chance for 0
            else if (topRoll <= 0.75f) toppingCount = 1; // Base 40% chance for 1
            else if (topRoll <= 0.95f) toppingCount = 2; // Base 20% chance for 2
            else toppingCount = 3;                       // Base 5% chance for 3
        }
        
        // Cap it to how many unique toppings we actually have unlocked
        toppingCount = Mathf.Min(toppingCount, unlockedToppings.Count);

        // Shuffle the unlocked toppings so we don't pick the same one twice
        for (int i = 0; i < unlockedToppings.Count; i++)
        {
            IceCreamIngredient temp = unlockedToppings[i];
            int randomIndex = Random.Range(i, unlockedToppings.Count);
            unlockedToppings[i] = unlockedToppings[randomIndex];
            unlockedToppings[randomIndex] = temp;
        }

        int taskTopping = unlockedToppings.FindIndex(IsTaskOrder);
        if (taskTopping >= 0)
        {
            (unlockedToppings[0], unlockedToppings[taskTopping]) = (unlockedToppings[taskTopping], unlockedToppings[0]);
            toppingCount = Mathf.Max(toppingCount, 1);
        }

        // Add them to the recipe
        List<string> toppingTexts = new List<string>();
        for (int i = 0; i < toppingCount; i++)
        {
            IceCreamIngredient topping = unlockedToppings[i];
            bool isCounted = topping.interactionType == ToppingInteraction.PlaceFree;
            int amount = isCounted ? Random.Range(topping.minPieces, topping.maxPieces + 1) : 1;
            
            for (int n = 0; n < amount; n++) newRecipe.toppings.Add(topping);
            totalPrice += topping.price * amount;
            Debug.Log(totalPrice);
            
            if (!isCounted) toppingTexts.Add($"{topping.dialoguePrefix} {topping.ingredientName}");
            else if (amount == 1) toppingTexts.Add($"one {topping.singularName}");
            else toppingTexts.Add($"{NumberWords[Mathf.Min(amount, NumberWords.Length - 1)]} {topping.ingredientName}");
        }
        
        newRecipe.price = totalPrice;
        Debug.Log(totalPrice);

        if (newRecipe.freeScoops == 0) newRecipe.missingFlavor = null;
        if (newRecipe.freeScoops > 0)
        {
            newRecipe.orderLines = new string[] { DescribeWish(newRecipe, baseName, flavorNames, toppingTexts) };
            newRecipe.correctResponseLines = new string[] { "Yum! Thanks!" }; // Depends on what the player picks, see CustomerOrder
            newRecipe.wrongResponseLines = new string[] { "Um, that's not what I ordered.", "Sorry, I think you mixed something up." };
            return newRecipe;
        }

        string flavorText = DescribeFlavors(flavorNames, out bool hasDoubles);
        string[] templates = hasDoubles ? scoopTemplates : baseAndFlavorTemplates;
        string dialogue = templates[Random.Range(0, templates.Length)];
        dialogue = string.Format(dialogue, baseName, flavorText, "");

        if (toppingCount > 0)
        {
            string connector = toppingConnectors[Random.Range(0, toppingConnectors.Length)];
            string toppingDialogue = connector;
            
            if (toppingCount == 1)
            {
                toppingDialogue += $"{toppingTexts[0]}?";
            }
            else if (toppingCount == 2)
            {
                toppingDialogue += $"{toppingTexts[0]} and {toppingTexts[1]}?";
            }
            else if (toppingCount >= 3)
            {
                toppingDialogue += $"{toppingTexts[0]}, {toppingTexts[1]}, and {toppingTexts[2]}?";
            }
            
            dialogue += toppingDialogue;
        }

        newRecipe.orderLines = new string[] { dialogue };
        newRecipe.correctResponseLines = new string[] { "Yum! Thanks!", "Perfect, thank you!", "Oh, that looks so good!" };
        newRecipe.wrongResponseLines = new string[] { "Um, that's not what I ordered.", "Sorry, I think you mixed something up." };

        return newRecipe;
    }
}