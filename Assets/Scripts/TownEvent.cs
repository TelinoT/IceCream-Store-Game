using System.Collections.Generic;
using UnityEngine;

// Something that makes a day in town different: the weather or an event.
// It always wants the same flavors, so the player can learn what works.
[CreateAssetMenu(fileName = "NewTownEvent", menuName = "Shop/Town Event")]
public class TownEvent : ScriptableObject
{
    public string title;
    [Tooltip("What the notice board says. Only a hint, never the names of the flavors")]
    [TextArea] public string notice;
    public Sprite icon;
    public Color color = Color.white;
    public bool isWeather = false;

    public List<IceCreamIngredient> favorites;

    [Tooltip("Big events bring more people into town")]
    public int extraCustomers = 0;
    [Tooltip("How often it happens compared to the others (1 = normal)")]
    public float weight = 1f;

    [Header("In the Shop")]
    public bool isRaining = false;
    public bool hasBunting = false;
    [Tooltip("Color of the sunlight on this day")]
    public Color sunTint = Color.white;
}
