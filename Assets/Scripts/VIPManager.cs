using UnityEngine;
using System.Collections.Generic;

public class VIPManager : MonoBehaviour
{
    public static VIPManager Instance;
    public static event System.Action StoryMovedOn;
    
    [Header("VIP Roster")]
    public List<VIPCharacterData> allVIPs;
    
    [Header("Spawn Settings")]
    [Range(0f, 1f)] public float vipSpawnChance = 0.3f;
    [Tooltip("How many characters can be in the middle of their story at the same time.")]
    public int maxRunningStories = 3;
    private bool vipSpawnedToday = false;

    void Awake()
    {
        Instance = this;
    }

    public void ResetDailyVIPLimit()
    {
        vipSpawnedToday = false;
    }

    public VIPCharacterData GetReadyVIP()
    {
        // Don't overwhelm the player: only one VIP per day
        if (vipSpawnedToday || Random.value > vipSpawnChance) return null;

        int runningStories = allVIPs.FindAll(IsStoryRunning).Count;
        List<VIPCharacterData> readyVIPs = new List<VIPCharacterData>();

        foreach (var vip in allVIPs)
        {
            // New characters wait until one of the running stories is over
            if (!IsStoryRunning(vip) && runningStories >= maxRunningStories) continue;

            if (IsReady(vip)) readyVIPs.Add(vip);
        }
        if (readyVIPs.Count == 0) return null;

        vipSpawnedToday = true;
        return readyVIPs[Random.Range(0, readyVIPs.Count)];
    }

    private bool IsStoryRunning(VIPCharacterData vip)
    {
        int encounterIndex = PlayerPrefs.GetInt("VIP_Encounter_" + vip.characterName, 0);
        bool hasStarted = encounterIndex > 0 || PlayerPrefs.GetInt("VIP_WaitingForTask_" + vip.characterName, 0) == 1;
        return hasStarted && encounterIndex < vip.encounters.Count;
    }

    private bool IsReady(VIPCharacterData vip)
    {
        int encounterIndex = PlayerPrefs.GetInt("VIP_Encounter_" + vip.characterName, 0);

        // Story completely finished for this VIP!
        if (encounterIndex >= vip.encounters.Count) return false;

        if (PlayerPrefs.GetInt("VIP_WaitingForTask_" + vip.characterName, 0) == 1)
        {
            // Only move to the next chapter once the task was really finished and claimed
            TaskData task = vip.encounters[encounterIndex].taskToAssign;
            if (task != null && !TaskManager.Instance.IsLifetimeTaskFinished(task))
            {
                // Puts the task back if an older save lost it (does nothing if it's still active)
                TaskManager.Instance.AddLifetimeTask(task);
                return false;
            }

            encounterIndex++;
            PlayerPrefs.SetInt("VIP_Encounter_" + vip.characterName, encounterIndex);
            PlayerPrefs.SetInt("VIP_WaitingForTask_" + vip.characterName, 0);
            PlayerPrefs.Save();
            if (encounterIndex >= vip.encounters.Count) return false;
        }

        return DayManager.Instance.currentDay >= vip.encounters[encounterIndex].minDayRequired;
    }

    // A flavor that a character will ask for on their next visit, so the player can have it ready
    public IceCreamIngredient GetWish(out string characterName)
    {
        characterName = null;
        int runningStories = allVIPs.FindAll(IsStoryRunning).Count;
        foreach (VIPCharacterData vip in allVIPs)
        {
            if ((!IsStoryRunning(vip) && runningStories >= maxRunningStories) || !IsReady(vip)) continue;

            int encounterIndex = PlayerPrefs.GetInt("VIP_Encounter_" + vip.characterName, 0);
            VIPEncounter encounter = vip.encounters[encounterIndex];
            if (!IsStoryRunning(vip) || !encounter.requiresOrder) continue; // Nobody knows new characters yet

            IceCreamRecipe recipe = encounter.ordersInvention ? BuildInvention(vip, encounterIndex) : encounter.specificOrder;
            IceCreamIngredient flavor = recipe != null ? recipe.flavors.Find(FlavorShelf.Instance.IsOwned) : null;
            if (flavor == null) continue;

            characterName = string.IsNullOrEmpty(encounter.visitorName) ? vip.characterName : encounter.visitorName;
            return flavor;
        }
        return null;
    }

    // Stories can bring up earlier choices again: {0} is what the player picked in the first encounter, {1} in the second...
    public void SaveChoice(VIPCharacterData vip, bool choseA)
    {
        int encounterIndex = PlayerPrefs.GetInt("VIP_Encounter_" + vip.characterName, 0);
        PlayerPrefs.SetInt("VIP_Choice_" + vip.characterName + "_" + encounterIndex, choseA ? 0 : 1);
        PlayerPrefs.Save();
    }

    public string FillInStory(VIPCharacterData vip, string line)
    {
        for (int i = 0; i < vip.encounters.Count; i++)
        {
            bool choseA = PlayerPrefs.GetInt("VIP_Choice_" + vip.characterName + "_" + i, 0) == 0;
            line = line.Replace("{" + i + "}", choseA ? vip.encounters[i].optionA_Text : vip.encounters[i].optionB_Text);
        }

        if (!line.Contains("{review}")) return line;

        int goodOrders = 0;
        for (int i = 0; i < vip.encounters.Count; i++) goodOrders += PlayerPrefs.GetInt("VIP_GoodOrder_" + vip.characterName + "_" + i, 0);
        return line.Replace("{review}", vip.reviewLines[Mathf.Min(goodOrders, vip.reviewLines.Count - 1)]);
    }

    // Who gave this task to the player, the last thing they said, and who comes by once it's done
    public bool FindStory(TaskData task, out string giver, out string quote, out string nextVisitor)
    {
        foreach (VIPCharacterData vip in allVIPs)
        {
            int index = vip.encounters.FindIndex(e => e.taskToAssign == task);
            if (index < 0) continue;

            VIPEncounter encounter = vip.encounters[index];
            giver = GetVisitorName(vip, encounter);
            nextVisitor = index + 1 < vip.encounters.Count ? GetVisitorName(vip, vip.encounters[index + 1]) : giver;

            List<string> lines = ChoseA(vip, index) ? encounter.responseA_Lines : encounter.responseB_Lines;
            if (lines == null || lines.Count == 0) lines = encounter.introLines;
            quote = lines != null && lines.Count > 0 ? GetEnding(FillInStory(vip, lines[lines.Count - 1]), 75) : "";
            return true;
        }

        giver = quote = nextVisitor = "";
        return false;
    }

    private string GetVisitorName(VIPCharacterData vip, VIPEncounter encounter)
    {
        return string.IsNullOrEmpty(encounter.visitorName) ? vip.characterName : encounter.visitorName;
    }

    // The last sentences, as many as fit onto a note
    private string GetEnding(string line, int maxLength)
    {
        string[] sentences = System.Text.RegularExpressions.Regex.Split(line, @"(?<=[.!?])\s+");
        string ending = sentences[sentences.Length - 1];
        for (int i = sentences.Length - 2; i >= 0; i--)
        {
            if (ending.Length + sentences[i].Length + 1 > maxLength) break;
            ending = sentences[i] + " " + ending;
        }
        return ending;
    }

    public bool IsStoryOver(VIPCharacterData vip)
    {
        return PlayerPrefs.GetInt("VIP_Encounter_" + vip.characterName, 0) >= vip.encounters.Count;
    }

    public bool ChoseA(VIPCharacterData vip, int encounterIndex)
    {
        return PlayerPrefs.GetInt("VIP_Choice_" + vip.characterName + "_" + encounterIndex, 0) == 0;
    }

    // --- INVENTIONS ---

    // Everything that was chosen up to this encounter. Toppings the shop doesn't have yet are left out.
    public IceCreamRecipe BuildInvention(VIPCharacterData vip, int lastEncounter)
    {
        IceCreamRecipe recipe = ScriptableObject.CreateInstance<IceCreamRecipe>();
        recipe.recipeName = vip.inventionName;
        recipe.flavors = new List<IceCreamIngredient>();
        recipe.toppings = new List<IceCreamIngredient>();

        for (int i = 0; i <= Mathf.Min(lastEncounter, vip.encounters.Count - 1); i++)
        {
            VIPEncounter encounter = vip.encounters[i];
            IceCreamIngredient chosen = ChoseA(vip, i) ? encounter.optionA_Ingredient : encounter.optionB_Ingredient;
            if (chosen == null) continue;

            if (chosen.type == IngredientType.Base) recipe.baseCone = chosen;
            else if (chosen.type == IngredientType.Flavor) recipe.flavors.Add(chosen);
            else if (UpgradeManager.Instance.GetUpgradeLevel(chosen.unlockID) >= 1) recipe.toppings.Add(chosen);
        }
        if (recipe.flavors.Count == 0) recipe.flavors.Add(vip.inventionTestFlavor);

        recipe.price = recipe.baseCone.price;
        foreach (IceCreamIngredient flavor in recipe.flavors) recipe.price += flavor.price;
        foreach (IceCreamIngredient topping in recipe.toppings) recipe.price += topping.price;
        return recipe;
    }

    // An ice cream that a character invented, if everything for it is on the counter
    public IceCreamRecipe GetFamousInvention()
    {
        foreach (VIPCharacterData vip in allVIPs)
        {
            if (string.IsNullOrEmpty(vip.inventionName) || !IsStoryOver(vip)) continue;

            IceCreamRecipe recipe = BuildInvention(vip, vip.encounters.Count - 1);
            if (recipe.flavors.TrueForAll(FlavorShelf.Instance.IsOnCounter)) return recipe;
        }
        return null;
    }

    // Remembers which orders a VIP was happy with, for the {review} at the end of a story
    public void SaveGoodOrder(VIPCharacterData vip, VIPEncounter encounter)
    {
        PlayerPrefs.SetInt("VIP_GoodOrder_" + vip.characterName + "_" + vip.encounters.IndexOf(encounter), 1);
        PlayerPrefs.Save();
    }

    public void AssignVIPTask(VIPCharacterData vip)
    {
        int encounterIndex = PlayerPrefs.GetInt("VIP_Encounter_" + vip.characterName, 0);
        VIPEncounter currentEncounter = vip.encounters[encounterIndex];

        if (currentEncounter.taskToAssign != null)
        {
            TaskManager.Instance.AddLifetimeTask(currentEncounter.taskToAssign);

            PlayerPrefs.SetInt("VIP_WaitingForTask_" + vip.characterName, 1);
            PlayerPrefs.Save();
        }
        else
        {
            // If they just wanted to chat with no task, prep the next encounter instantly
            PlayerPrefs.SetInt("VIP_Encounter_" + vip.characterName, encounterIndex + 1);
            PlayerPrefs.Save();
            StoryMovedOn?.Invoke();
        }
    }
}