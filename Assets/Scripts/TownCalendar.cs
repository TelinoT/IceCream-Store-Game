using System.Collections.Generic;
using UnityEngine;

// Decides what is going on in town. In the evening "today" already means the next day, just like DayManager.currentDay.
public class TownCalendar : MonoBehaviour
{
    public static TownCalendar Instance;

    public List<TownEvent> weathers;
    public List<TownEvent> events;

    [Tooltip("Days with nothing but the weather")]
    [Range(0f, 1f)] public float quietDayChance = 0.2f;
    [Tooltip("The same event doesn't come back within this many days")]
    public int daysWithoutRepeat = 5;
    [Tooltip("The town only gets interesting once there are more flavors than places on the counter")]
    public int flavorsNeeded = 5;

    private const string DayKey = "Town_Day";
    private const string WeatherKey = "Town_Weather";
    private const string EventKey = "Town_Event";
    private const string RecentKey = "Town_Recent";

    private int loadedDay = -1;
    private TownEvent weather;
    private TownEvent townEvent;

    public TownEvent Weather { get { LoadDay(); return weather; } }
    public TownEvent Event { get { LoadDay(); return townEvent; } } // null on quiet days

    public bool IsOn => FlavorShelf.Instance.OwnedCount >= flavorsNeeded;

    void Awake()
    {
        Instance = this;
    }

    public List<TownEvent> Today
    {
        get
        {
            List<TownEvent> today = new List<TownEvent>();
            if (!IsOn) return today;
            today.Add(Weather);
            if (Event != null) today.Add(Event);
            return today;
        }
    }

    public bool IsFavorite(IceCreamIngredient flavor)
    {
        return Today.Exists(e => e.favorites.Contains(flavor));
    }

    public List<IceCreamIngredient> Favorites
    {
        get
        {
            List<IceCreamIngredient> favorites = new List<IceCreamIngredient>();
            foreach (TownEvent entry in Today)
            {
                foreach (IceCreamIngredient flavor in entry.favorites)
                {
                    if (!favorites.Contains(flavor)) favorites.Add(flavor);
                }
            }
            return favorites;
        }
    }

    public int ExtraCustomers => IsOn && Event != null ? Event.extraCustomers : 0;

    // --- CHOOSING A DAY ---

    private void LoadDay()
    {
        int day = DayManager.Instance.currentDay;
        if (loadedDay == day) return;
        loadedDay = day;

        weather = weathers.Find(e => e.name == PlayerPrefs.GetString(WeatherKey));
        if (PlayerPrefs.GetInt(DayKey, 0) == day && weather != null)
        {
            townEvent = events.Find(e => e.name == PlayerPrefs.GetString(EventKey));
            return;
        }

        List<string> recent = new List<string>(PlayerPrefs.GetString(RecentKey).Split(','));
        bool isFirst = !PlayerPrefs.HasKey(DayKey);
        string yesterday = PlayerPrefs.GetString(WeatherKey);

        weather = Pick(weathers.FindAll(e => e.name != yesterday), new List<IceCreamIngredient>(), false);
        bool isQuiet = !isFirst && Random.value < quietDayChance && CountOwned(weather.favorites) >= 1;
        townEvent = isQuiet ? null : Pick(events.FindAll(e => !recent.Contains(e.name)), weather.favorites, isFirst);

        if (townEvent != null) recent.Add(townEvent.name);
        while (recent.Count > daysWithoutRepeat) recent.RemoveAt(0);

        PlayerPrefs.SetInt(DayKey, day);
        PlayerPrefs.SetString(WeatherKey, weather.name);
        PlayerPrefs.SetString(EventKey, townEvent != null ? townEvent.name : "");
        PlayerPrefs.SetString(RecentKey, string.Join(",", recent));
        PlayerPrefs.Save();
    }

    // Prefers days the player can do something with: a favorite they own, and the first time one that is still in the freezer
    private TownEvent Pick(List<TownEvent> options, List<IceCreamIngredient> otherFavorites, bool needsFreezer)
    {
        FlavorShelf shelf = FlavorShelf.Instance;
        List<TownEvent> useful = options.FindAll(e => e.favorites.Exists(f => shelf.IsOwned(f) && !otherFavorites.Contains(f)));
        if (useful.Count == 0) useful = options;

        if (needsFreezer)
        {
            List<TownEvent> fromFreezer = useful.FindAll(e => e.favorites.Exists(f => shelf.IsOwned(f) && !shelf.IsOnCounter(f)));
            if (fromFreezer.Count > 0) useful = fromFreezer;
        }

        float total = 0f;
        foreach (TownEvent option in useful) total += option.weight;
        float roll = Random.value * total;
        foreach (TownEvent option in useful)
        {
            roll -= option.weight;
            if (roll <= 0f) return option;
        }
        return useful[useful.Count - 1];
    }

    private static int CountOwned(List<IceCreamIngredient> flavors)
    {
        return flavors.FindAll(FlavorShelf.Instance.IsOwned).Count;
    }
}
