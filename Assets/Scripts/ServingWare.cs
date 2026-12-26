using System.Collections;
using UnityEngine;

// How all cups or all cones look. Works like a surface that can be painted, but it also dresses every new one the player takes.
public class ServingWare : ShopSurface
{
    [Header("Cups or Cones")]
    public IceCreamIngredient ingredient;
    public Mesh originalMesh;
    [Tooltip("The same shape, the second part of it is the print")]
    public Mesh printedMesh;
    [Tooltip("On: plain colors are for the whole thing. Off: only for the printed part")]
    public bool colorsEverything = false;
    public Material plainMaterial;
    [Tooltip("The ones that wait at the prep station")]
    public MeshFilter[] stacked;

    [Header("In the Decoration Shop")]
    [Tooltip("A big one on the counter, only there while the player is choosing")]
    public GameObject sample;
    public MeshFilter sampleModel;

    private static ServingWare[] all;
    private SurfaceLook look = null; // null = the look it always had
    private Material print;
    private Coroutine popRoutine;
    private Vector3 sampleScale;

    void Awake()
    {
        all = FindObjectsByType<ServingWare>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        sampleScale = sample.transform.localScale;
        sample.SetActive(false);
    }

    public override void Show(SurfaceLook newLook, bool animate)
    {
        look = newLook;
        if (look != null)
        {
            if (print == null) print = new Material(plainMaterial);
            print.mainTexture = look.pattern;
            print.color = look.color;
            print.mainTextureScale = Vector2.one / look.size;
        }

        foreach (MeshFilter filter in stacked) Dress(filter);
        Dress(sampleModel);
        if (!animate || !sample.activeInHierarchy) return;

        if (popRoutine != null) StopCoroutine(popRoutine);
        popRoutine = StartCoroutine(PopRoutine());
    }

    // Only the one that is being chosen stands on the counter, null = none
    public static void ShowSample(ShopSurface chosen)
    {
        if (all == null) return;
        foreach (ServingWare ware in all) ware.sample.SetActive(ware == chosen);
    }

    // For a new cup or cone from the dispenser
    public static void Dress(GameObject taken, IceCreamIngredient ingredient)
    {
        if (all == null) return;
        foreach (ServingWare ware in all)
        {
            if (ware.ingredient == ingredient) ware.Dress(taken.GetComponentInChildren<MeshFilter>());
        }
    }

    private void Dress(MeshFilter filter)
    {
        MeshRenderer renderer = filter.GetComponent<MeshRenderer>();
        if (look == null)
        {
            filter.sharedMesh = originalMesh;
            renderer.sharedMaterials = new[] { originalMaterial };
        }
        else if (colorsEverything && look.pattern == null)
        {
            filter.sharedMesh = originalMesh;
            renderer.sharedMaterials = new[] { print };
        }
        else
        {
            filter.sharedMesh = printedMesh;
            renderer.sharedMaterials = new[] { originalMaterial, print };
        }
    }

    private IEnumerator PopRoutine()
    {
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.3f)
        {
            sample.transform.localScale = sampleScale * (1f + 0.12f * Mathf.Sin(t * Mathf.PI));
            yield return null;
        }
        sample.transform.localScale = sampleScale;
    }
}
