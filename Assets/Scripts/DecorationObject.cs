using UnityEngine;

// One color or version of a decoration
[System.Serializable]
public class DecorationStyle
{
    public string styleName;
    [Tooltip("The colors of the round button in the shop")]
    public Color swatch = Color.white;
    public Color secondSwatch = Color.white;

    [Tooltip("Optional: the child object that is only visible with this style")]
    public GameObject model;
    [Tooltip("Optional: materials that are exchanged for this style")]
    public MaterialSwap[] swaps;
    [Tooltip("Only for walls, floor and furniture")]
    public SurfaceLook look;
}

[System.Serializable]
public class MaterialSwap
{
    public Material from;
    public Material to;
}

public class DecorationObject : MonoBehaviour
{
    [Tooltip("The name in the shop. Empty = the name of the object")]
    public string displayName;
    public int price;
    public DecorationCategory category; // For UI filtering
    [Tooltip("Only one decoration per spot can be used at the same time. Empty = it has its own spot")]
    public string spot;

    public Sprite uiIcon;

    [Header("Styles")]
    public DecorationStyle[] styles;
    [Tooltip("Price for every other color once the decoration is bought")]
    public int stylePrice = 8;

    [Tooltip("Only for paint: what is painted. Leave empty for objects")]
    public ShopSurface surface;

    // The key for the save file, so objects and their parents must not be renamed
    public string DecorationID => transform.parent != null ? transform.parent.name + "_" + gameObject.name : gameObject.name;

    public string DisplayName => string.IsNullOrEmpty(displayName) ? gameObject.name : displayName;
    public string SpotName => string.IsNullOrEmpty(spot) ? gameObject.name : spot;
    public bool HasStyles => styles != null && styles.Length > 1;

    private Renderer[] renderers;
    private Material[][] originalMaterials;

    // --- SAVED STATE ---

    public bool IsBought() => PlayerPrefs.GetInt(DecorationID + "_bought", 0) == 1;
    public bool IsActive() => PlayerPrefs.GetInt(DecorationID + "_active", 0) == 1;
    public int SavedStyle => Mathf.Clamp(PlayerPrefs.GetInt(DecorationID + "_style", 0), 0, styles != null && styles.Length > 0 ? styles.Length - 1 : 0);

    // The style it was bought in is included. Decorations from before there were styles own the first one.
    public bool IsStyleBought(int style)
    {
        if (!IsBought()) return false;
        if (PlayerPrefs.GetInt(DecorationID + "_style" + style + "_bought", 0) == 1) return true;
        return style == 0 && !PlayerPrefs.HasKey(DecorationID + "_hasStyles");
    }

    public void SaveBought(int style)
    {
        if (!IsBought()) PlayerPrefs.SetInt(DecorationID + "_hasStyles", 1);
        PlayerPrefs.SetInt(DecorationID + "_bought", 1);
        PlayerPrefs.SetInt(DecorationID + "_style" + style + "_bought", 1);
    }

    public void SaveActive(bool isActive)
    {
        PlayerPrefs.SetInt(DecorationID + "_active", isActive ? 1 : 0);
    }

    public void SaveStyle(int style)
    {
        PlayerPrefs.SetInt(DecorationID + "_style", style);
    }

    // --- LOOKS ---

    public void Show(int style, bool animate)
    {
        gameObject.SetActive(true);
        if (surface != null) surface.Show(styles[style].look, animate);
        else ApplyStyle(style);
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }

    private void ApplyStyle(int style)
    {
        if (styles == null || styles.Length == 0) return;

        if (renderers == null)
        {
            renderers = GetComponentsInChildren<Renderer>(true);
            originalMaterials = new Material[renderers.Length][];
            for (int i = 0; i < renderers.Length; i++) originalMaterials[i] = renderers[i].sharedMaterials;
        }

        foreach (DecorationStyle other in styles)
        {
            if (other.model != null) other.model.SetActive(other.model == styles[style].model);
        }

        for (int i = 0; i < renderers.Length; i++)
        {
            Material[] materials = (Material[])originalMaterials[i].Clone();
            for (int slot = 0; slot < materials.Length; slot++)
            {
                foreach (MaterialSwap swap in styles[style].swaps)
                {
                    if (originalMaterials[i][slot] == swap.from) materials[slot] = swap.to;
                }
            }
            renderers[i].sharedMaterials = materials;
        }
    }
}
public enum DecorationCategory { WallLeft, Counter, WallRight, WallFront, Tables, Floor, Paint, Serving }
