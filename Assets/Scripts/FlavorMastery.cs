using System.Collections.Generic;
using UnityEngine;

// The more scoops of a flavor the player has sold, the better it gets
public static class FlavorMastery
{
    // Scoops until the next step
    public static readonly int[] Goals = { 10, 35, 90 };
    public static readonly string[] Titles = { "Still practicing", "Getting good", "House favorite", "Signature flavor" };
    private static readonly int[] Bonus = { 0, 0, 1, 2 }; // Extra coins for an ice cream with it

    private static string Key(IceCreamIngredient flavor) => "Mastery_" + flavor.name;

    public static int Scoops(IceCreamIngredient flavor) => PlayerPrefs.GetInt(Key(flavor), 0);
    public static int Level(IceCreamIngredient flavor) => LevelOf(Scoops(flavor));
    public static bool IsSignature(IceCreamIngredient flavor) => Level(flavor) >= Goals.Length;
    public static int BonusOf(IceCreamIngredient flavor) => Bonus[Level(flavor)];

    private static int LevelOf(int scoops)
    {
        int level = 0;
        while (level < Goals.Length && scoops >= Goals[level]) level++;
        return level;
    }

    // How far it is on the way to the next step, 0 to 1
    public static float Progress(IceCreamIngredient flavor)
    {
        int level = Level(flavor);
        if (level >= Goals.Length) return 1f;
        int start = level == 0 ? 0 : Goals[level - 1];
        return (Scoops(flavor) - start) / (float)(Goals[level] - start);
    }

    // Counts the scoops of an ice cream that was sold. Returns the extra coins, only the best flavor in it counts.
    public static int Sell(List<IceCreamIngredient> scoops)
    {
        int bonus = 0;
        foreach (IceCreamIngredient flavor in new HashSet<IceCreamIngredient>(scoops))
        {
            bonus = Mathf.Max(bonus, BonusOf(flavor));
            int before = Level(flavor);
            PlayerPrefs.SetInt(Key(flavor), Scoops(flavor) + scoops.FindAll(s => s == flavor).Count);
            if (Level(flavor) > before) Celebrate(flavor);
        }
        PlayerPrefs.Save();
        return bonus;
    }

    private static void Celebrate(IceCreamIngredient flavor)
    {
        string news = Level(flavor) switch
        {
            1 => "You wrote something down about it!",
            2 => "People keep coming back for this one!",
            _ => "That's what your shop is known for now!"
        };
        if (TaskNotificationManager.Instance != null) TaskNotificationManager.Instance.ShowNotification(flavor.ingredientName + "\n" + news, "Perfect", MasteryFlag.RefreshAll, flavor.icon);
    }
}
