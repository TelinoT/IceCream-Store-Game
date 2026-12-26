using System.Collections.Generic;
using UnityEngine;

// The flavors on the counter. There are only so many places, so the player packs the counter every morning.
// Customers only order what is on the counter.
public class FlavorShelf : MonoBehaviour
{
    public static FlavorShelf Instance;

    [Tooltip("All tubs. New players get the first ones in this order")]
    public IngredientDispenser[] tubs;
    [Tooltip("Middle of every place on the counter, the best ones first")]
    public Vector3[] places;
    [Tooltip("Lies under the tub on every place, so the player can see where something fits")]
    public Renderer[] mats;
    [Tooltip("Places without any upgrades")]
    public int startPlaces = 4;
    [Tooltip("So the menu never gets too short")]
    public int minFlavors = 3;

    private const string SaveKey = "FlavorsOnCounter";

    private IngredientDispenser[] placed; // One per place, null = empty
    private Vector3[] tubOffsets;         // Not every tub model has its pivot in the middle
    private IngredientDispenser previewed;

    public int Count => System.Array.FindAll(Placed, t => t != null).Length;
    // --- UPGRADE: Bigger Counter ---
    public int Capacity => Mathf.Min(places.Length, startPlaces + Mathf.RoundToInt(UpgradeManager.Instance.GetCurrentStatValueByID("counter_spots")));
    public bool IsFull => Count >= Capacity;
    public int OwnedCount => System.Array.FindAll(tubs, t => t.IsUnlocked).Length;

    private IngredientDispenser[] Placed
    {
        get
        {
            if (placed == null) Load();
            return placed;
        }
    }

    void Awake()
    {
        Instance = this;
        tubOffsets = new Vector3[tubs.Length];
        for (int i = 0; i < tubs.Length; i++)
        {
            Renderer model = tubs[i].visualModel.GetComponent<Renderer>();
            Vector3 offset = tubs[i].transform.position - model.transform.TransformPoint(model.localBounds.center);
            tubOffsets[i] = new Vector3(offset.x, 0f, offset.z);
        }
    }

    void Start()
    {
        Arrange();
    }

    public bool IsOnCounter(IceCreamIngredient flavor)
    {
        return System.Array.Exists(Placed, t => t != null && t.ingredient == flavor);
    }

    public bool IsOwned(IceCreamIngredient flavor)
    {
        return System.Array.Exists(tubs, t => t.ingredient == flavor && t.IsUnlocked);
    }

    public IngredientDispenser GetTub(IceCreamIngredient flavor)
    {
        return System.Array.Find(tubs, t => t.ingredient == flavor);
    }

    public IngredientDispenser TubAt(int place) => Placed[place];
    public Vector3 PlacePosition(int place) => transform.TransformPoint(places[place]) + Vector3.up * 1.1f; // As high as the ice cream

    // --- CHANGING THE MENU ---

    // Returns false if there is no place left
    public bool PutOut(IngredientDispenser tub)
    {
        if (IsOnCounter(tub.ingredient)) return true;

        int place = System.Array.IndexOf(Placed, null, 0, Capacity);
        if (place < 0) return false;

        Placed[place] = tub;
        Save();
        Arrange();
        return true;
    }

    public bool PutAway(IngredientDispenser tub)
    {
        int place = System.Array.IndexOf(Placed, tub);
        if (place < 0) return false;

        Placed[place] = null;
        Save();
        tub.HopOut();
        return true;
    }

    // Puts a tub on exactly this place. Whatever was there swaps with it or goes into the freezer.
    public void PlaceAt(IngredientDispenser tub, int place)
    {
        int from = System.Array.IndexOf(Placed, tub);
        if (from == place) return;

        IngredientDispenser other = Placed[place];
        Placed[place] = tub;
        if (from >= 0) Placed[from] = other;
        Save();
        Arrange();

        if (from < 0 && other != null)
        {
            other.gameObject.SetActive(true);
            other.HopOut();
        }
    }

    // After buying a new place
    public void Refresh()
    {
        if (OwnedCount <= Capacity)
        {
            foreach (IngredientDispenser tub in tubs)
            {
                if (tub.IsUnlocked) PutOut(tub);
            }
        }
        Arrange();
    }

    // Story characters may want something that isn't on the counter right now
    public void MakeRoomFor(IceCreamRecipe recipe)
    {
        foreach (IceCreamIngredient flavor in recipe.flavors)
        {
            IngredientDispenser tub = System.Array.Find(tubs, t => t.ingredient == flavor);
            if (tub == null || !tub.IsUnlocked || PutOut(tub)) continue;

            int place = System.Array.FindLastIndex(Placed, t => t != null && !recipe.flavors.Contains(t.ingredient));
            Placed[place] = tub;
            Save();
            Arrange();
        }
    }

    // --- TRYING OUT IN THE SHOP ---

    // Shows a tub on the first free place, or instead of the last one if the counter is full
    public void Preview(IngredientDispenser tub)
    {
        EndPreview();
        if (IsOnCounter(tub.ingredient)) return;

        previewed = tub;
        int place = System.Array.IndexOf(Placed, null, 0, Capacity);
        if (place < 0)
        {
            place = Capacity - 1;
            Placed[place].gameObject.SetActive(false);
        }
        MoveTo(tub, place);
        tub.gameObject.SetActive(true);
    }

    public void EndPreview()
    {
        if (previewed == null) return;
        previewed = null;
        Arrange();
    }

    // --- PLACING ---

    private void Arrange()
    {
        for (int i = 0; i < places.Length; i++)
        {
            if (Placed[i] == null) continue;
            Placed[i].FinishDrop();
            MoveTo(Placed[i], i);
        }
        foreach (IngredientDispenser tub in tubs) tub.CheckUnlockState();
        for (int i = 0; i < mats.Length; i++) mats[i].gameObject.SetActive(i < Capacity);
    }

    private void MoveTo(IngredientDispenser tub, int place)
    {
        Vector3 position = transform.TransformPoint(places[place]) + tubOffsets[System.Array.IndexOf(tubs, tub)];
        position.y = tub.transform.position.y;
        tub.transform.position = position;
    }

    // --- SAVING ---

    private void Load()
    {
        placed = new IngredientDispenser[places.Length];
        if (PlayerPrefs.HasKey(SaveKey))
        {
            string[] names = PlayerPrefs.GetString(SaveKey).Split(',');
            for (int i = 0; i < Mathf.Min(names.Length, places.Length); i++)
            {
                IngredientDispenser tub = System.Array.Find(tubs, t => t.ingredient.name == names[i] && t.IsUnlocked);
                int place = i < Capacity ? i : System.Array.IndexOf(placed, null, 0, Capacity); // Older saves had more places
                if (tub != null && place >= 0) placed[place] = tub;
            }
        }

        // First start with this menu, a broken save, or there is a place for everything anyway
        if (OwnedCount <= Capacity || System.Array.TrueForAll(placed, t => t == null))
        {
            foreach (IngredientDispenser tub in tubs)
            {
                int free = System.Array.IndexOf(placed, null, 0, Capacity);
                if (tub.IsUnlocked && free >= 0 && System.Array.IndexOf(placed, tub) < 0) placed[free] = tub;
            }
        }
    }

    private void Save()
    {
        PlayerPrefs.SetString(SaveKey, string.Join(",", System.Array.ConvertAll(placed, t => t != null ? t.ingredient.name : "")));
        PlayerPrefs.Save();
    }
}
