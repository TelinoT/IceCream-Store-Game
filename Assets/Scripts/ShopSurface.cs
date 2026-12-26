using UnityEngine;
using System.Collections;

// What a wall, the floor or furniture is painted with
[System.Serializable]
public class SurfaceLook
{
    [Tooltip("Black = color, white = pattern color. Leave empty for one plain color")]
    public Texture2D pattern;
    public Color color = Color.white;
    public Color patternColor = Color.white;
    [Tooltip("How big the pattern is, in meters")]
    public float size = 1f;
    [Range(0f, 1f)] public float smoothness = 0.1f;
}

// A part of the shop that can be repainted, for example all walls. The new look spreads out like paint.
public class ShopSurface : MonoBehaviour
{
    [System.Serializable]
    public struct Part
    {
        public Renderer renderer;
        public int materialSlot;
    }

    public Part[] parts;
    [Tooltip("The material it has without any paint")]
    public Material originalMaterial;
    public Shader surfaceShader;
    public float spreadSpeed = 9f;

    private Material paint;
    private Material[] originals;
    private Coroutine spreadRoutine;
    private SurfaceLook currentLook = null; // null = original

    public virtual void Show(SurfaceLook look, bool animate)
    {
        if (look == currentLook) return;

        if (paint == null)
        {
            paint = new Material(surfaceShader);
            originals = new Material[parts.Length];
            for (int i = 0; i < parts.Length; i++) originals[i] = parts[i].renderer.sharedMaterials[parts[i].materialSlot];
        }
        if (spreadRoutine != null) StopCoroutine(spreadRoutine);
        spreadRoutine = null;

        SetLook("Old", currentLook);
        SetLook("New", look);
        currentLook = look;

        if (animate && isActiveAndEnabled)
        {
            SetMaterial(true);
            spreadRoutine = StartCoroutine(SpreadRoutine());
        }
        else
        {
            FinishSpread();
        }
    }

    private void SetLook(string side, SurfaceLook look)
    {
        if (look != null)
        {
            paint.SetTexture("_Map" + side, look.pattern != null ? look.pattern : Texture2D.blackTexture);
            paint.SetColor("_ColorA" + side, look.color);
            paint.SetColor("_ColorB" + side, look.patternColor);
            paint.SetVector("_Params" + side, new Vector4(look.size, 0f, look.smoothness, 0f));
        }
        else
        {
            Texture map = originalMaterial.GetTexture("_BaseMap");
            paint.SetTexture("_Map" + side, map != null ? map : Texture2D.whiteTexture);
            paint.SetColor("_ColorA" + side, originalMaterial.GetColor("_BaseColor"));
            paint.SetVector("_Params" + side, new Vector4(1f, 1f, originalMaterial.GetFloat("_Smoothness"), 0f));
        }
    }

    // Unscaled, because decorating happens while the game is paused at night
    private IEnumerator SpreadRoutine()
    {
        Vector3 center = transform.position;
        float farthest = 0f;
        foreach (Part part in parts) farthest = Mathf.Max(farthest, Vector3.Distance(center, part.renderer.bounds.center) + part.renderer.bounds.extents.magnitude);
        farthest = Mathf.Min(farthest, 11f); // The floor goes on far outside of the shop

        float radius = 0f;
        while (radius < farthest)
        {
            radius += Time.unscaledDeltaTime * spreadSpeed * (0.35f + radius / farthest);
            paint.SetVector("_Spread", new Vector4(center.x, center.y, center.z, radius));
            yield return null;
        }
        spreadRoutine = null;
        FinishSpread();
    }

    private void FinishSpread()
    {
        paint.SetVector("_Spread", new Vector4(0f, 0f, 0f, 1000f));
        SetMaterial(currentLook != null);
    }

    private void SetMaterial(bool isPainted)
    {
        for (int i = 0; i < parts.Length; i++)
        {
            Material[] materials = parts[i].renderer.sharedMaterials;
            materials[parts[i].materialSlot] = isPainted ? paint : originals[i];
            parts[i].renderer.sharedMaterials = materials;
        }
    }

    void OnDestroy()
    {
        if (paint != null) Destroy(paint);
    }
}
