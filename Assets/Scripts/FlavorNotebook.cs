using System.Collections.Generic;
using UnityEngine;

// What the player has found out so far: which flavors people love on which kind of day
public static class FlavorNotebook
{
    // The kind of day that is being played, and what was found out on it. Still there in the evening for the summary.
    public static readonly List<TownEvent> PlayedDay = new List<TownEvent>();
    public static readonly List<IceCreamIngredient> LovedToday = new List<IceCreamIngredient>();
    public static readonly List<IceCreamIngredient> NewToday = new List<IceCreamIngredient>();

    private static string HeartKey(TownEvent entry, IceCreamIngredient flavor) => "Fav_" + entry.name + "_" + flavor.name;
    private static string SeenKey(TownEvent entry) => "Seen_" + entry.name;

    public static void Forget()
    {
        PlayedDay.Clear();
        LovedToday.Clear();
        NewToday.Clear();
    }

    public static bool IsKnown(TownEvent entry, IceCreamIngredient flavor) => PlayerPrefs.GetInt(HeartKey(entry, flavor), 0) == 1;
    public static bool IsSeen(TownEvent entry) => PlayerPrefs.GetInt(SeenKey(entry), 0) == 1;

    // Does the player already know that this flavor works today?
    public static bool IsKnownToday(IceCreamIngredient flavor)
    {
        return TownCalendar.Instance.Today.Exists(e => e.favorites.Contains(flavor) && IsKnown(e, flavor));
    }

    public static void BeginDay()
    {
        PlayedDay.Clear();
        PlayedDay.AddRange(TownCalendar.Instance.Today);
        LovedToday.Clear();
        NewToday.Clear();
        foreach (TownEvent entry in PlayedDay) MarkSeen(entry);
    }

    public static void MarkSeen(TownEvent entry)
    {
        if (IsSeen(entry)) return;
        PlayerPrefs.SetInt(SeenKey(entry), 1);
        PlayerPrefs.Save();
    }

    // Somebody bought or asked for a flavor. Returns true if it is one of today's favorites.
    public static bool Notice(IceCreamIngredient flavor, bool isSold)
    {
        List<TownEvent> fitting = PlayedDay.FindAll(e => e.favorites.Contains(flavor));
        if (fitting.Count == 0) return false;

        if (isSold && !LovedToday.Contains(flavor)) LovedToday.Add(flavor);

        TownEvent news = fitting.Find(e => !IsKnown(e, flavor));
        if (news != null)
        {
            foreach (TownEvent entry in fitting) PlayerPrefs.SetInt(HeartKey(entry, flavor), 1);
            PlayerPrefs.Save();
            NewToday.Add(flavor);
            if (NotebookToast.Instance != null) NotebookToast.Instance.Show(news, flavor);
        }
        return true;
    }
}
