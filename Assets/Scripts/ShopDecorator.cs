using UnityEngine;
using System.Collections.Generic;

// A place in the shop, with everything that can go there
public class DecorationSpot
{
    public string name;
    public DecorationCategory category;
    public readonly List<DecorationObject> options = new List<DecorationObject>();

    public DecorationObject Placed => options.Find(o => o.IsActive());
    public ShopSurface Surface => options[0].surface;

    // Shows what the player has really placed here
    public void Restore(bool animate)
    {
        DecorationObject placed = Placed;
        foreach (DecorationObject option in options)
        {
            if (option != placed) option.Hide();
        }

        if (placed != null) placed.Show(placed.SavedStyle, animate);
        else if (Surface != null) Surface.Show(null, animate);
    }

    // Only for looking at it, nothing is saved
    public void Preview(DecorationObject decoration, int style)
    {
        foreach (DecorationObject option in options)
        {
            if (option != decoration) option.Hide();
        }
        decoration.Show(style, true);
    }

    public void Place(DecorationObject decoration, int style)
    {
        foreach (DecorationObject option in options) option.SaveActive(option == decoration);
        decoration.SaveStyle(style);
        PlayerPrefs.Save();
        Restore(true);
    }

    public void Clear()
    {
        foreach (DecorationObject option in options) option.SaveActive(false);
        PlayerPrefs.Save();
        Restore(true);
    }
}

// Where the arrow points for a spot, and how close the camera goes
[System.Serializable]
public class SpotMarker
{
    public DecorationCategory category;
    public string spot;
    [Tooltip("The name on the button in the decoration shop. Empty = the name of the spot")]
    public string label;
    public Vector3 position;
    [Tooltip("Field of view when the player looks at this spot. 0 = stay with the view of the whole shop")]
    public float zoom = 40f;
}

// Knows every spot in the shop and puts the player's decorations in place when the game starts
public class ShopDecorator : MonoBehaviour
{
    public static ShopDecorator Instance;

    public SpotMarker[] markers;

    public readonly List<DecorationSpot> Spots = new List<DecorationSpot>();
    public int PlacedCount => Spots.FindAll(s => s.Placed != null).Count;

    void Awake()
    {
        Instance = this;

        foreach (DecorationObject decoration in GetComponentsInChildren<DecorationObject>(true))
        {
            DecorationSpot spot = Spots.Find(s => s.category == decoration.category && s.name == decoration.SpotName);
            if (spot == null)
            {
                spot = new DecorationSpot { name = decoration.SpotName, category = decoration.category };
                Spots.Add(spot);
            }
            spot.options.Add(decoration);
        }

        foreach (DecorationSpot spot in Spots) spot.Restore(false);
    }

    public SpotMarker GetMarker(DecorationSpot spot)
    {
        return System.Array.Find(markers, m => m.category == spot.category && m.spot == spot.name);
    }
}
