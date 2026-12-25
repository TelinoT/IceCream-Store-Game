using UnityEngine;
using System.Collections.Generic;

public class VIPManager : MonoBehaviour
{
    public static VIPManager Instance;
    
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
        }
    }
}