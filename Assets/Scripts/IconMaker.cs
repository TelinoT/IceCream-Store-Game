using UnityEngine;
using System.IO;

public class IconMaker : MonoBehaviour
{
    public Camera snapCam;
    public int resWidth = 512;
    public int resHeight = 512;
    
    [Tooltip("Change this name before clicking Take Picture!")]
    public string saveName = "Icon_Basket"; 
    
    [Tooltip("If checked, turns the entire 3D model into a flat white silhouette.")]
    public bool makePureWhite = true;

    [Header("Even Sizes")]
    [Tooltip("Centers every object and scales it, so all icons look equally big no matter how far away the camera was.")]
    public bool evenOutSize = true;
    [Tooltip("The longest side never gets bigger than this part of the picture.")]
    [Range(0.5f, 1f)] public float maxFill = 0.86f;
    [Tooltip("How much of the picture the object should cover. Keeps chunky objects from looking bigger than thin ones.")]
    [Range(0.1f, 0.6f)] public float targetCoverage = 0.32f;

    private const int Sharpness = 4; // The picture is taken this much bigger, so it stays crisp when it's scaled

    [ContextMenu("Take Picture")]
    public void TakePicture()
    {
        if (snapCam == null) snapCam = GetComponent<Camera>();

        // --- FIX 1: Add 8x Anti-Aliasing to the RenderTexture for buttery smooth edges! ---
        int photoWidth = evenOutSize ? resWidth * Sharpness : resWidth;
        int photoHeight = evenOutSize ? resHeight * Sharpness : resHeight;
        RenderTexture rt = new RenderTexture(photoWidth, photoHeight, 24);
        rt.antiAliasing = 8; 
        snapCam.targetTexture = rt;
        
        Texture2D screenShot = new Texture2D(photoWidth, photoHeight, TextureFormat.ARGB32, false);
        snapCam.Render();
        RenderTexture.active = rt;
        
        screenShot.ReadPixels(new Rect(0, 0, photoWidth, photoHeight), 0, 0);
        
        if (makePureWhite)
        {
            Color[] pixels = screenShot.GetPixels();
            for (int i = 0; i < pixels.Length; i++)
            {
                // --- FIX 2: No more blunt clipping! 
                // We just force the color to pure white, but keep the EXACT original 
                // soft transparency of the anti-aliased edge.
                pixels[i] = new Color(1f, 1f, 1f, pixels[i].a);
            }
            screenShot.SetPixels(pixels);
            screenShot.Apply();
        }
        
        snapCam.targetTexture = null;
        RenderTexture.active = null; 
        DestroyImmediate(rt);
        
        if (evenOutSize) screenShot = EvenOut(screenShot, resWidth, resHeight);
        
        byte[] bytes = screenShot.EncodeToPNG();
        string path = Application.dataPath + "/CustomIcons/" + "Icon_" + saveName + ".png";
        File.WriteAllBytes(path, bytes);
        
        Debug.Log("📸 Snap! Saved buttery-smooth icon to: " + path);
        
        #if UNITY_EDITOR
        UnityEditor.AssetDatabase.Refresh();
        #endif
    }

    // Fixes the pictures that were already taken
    [ContextMenu("Even Out All Existing Icons")]
    public void EvenOutAllIcons()
    {
        foreach (string path in Directory.GetFiles(Application.dataPath + "/CustomIcons", "*.png"))
        {
            Texture2D icon = new Texture2D(2, 2, TextureFormat.ARGB32, false);
            icon.LoadImage(File.ReadAllBytes(path));
            
            // Leave icons alone that already fit, they would only get blurrier
            Texture2D result = EvenOut(icon, icon.width, icon.height);
            if (result != icon) File.WriteAllBytes(path, result.EncodeToPNG());
        }

        #if UNITY_EDITOR
        UnityEditor.AssetDatabase.Refresh();
        #endif
    }

    private Texture2D EvenOut(Texture2D photo, int width, int height)
    {
        Color[] pixels = photo.GetPixels();
        int minX = photo.width, minY = photo.height, maxX = -1, maxY = -1;
        float covered = 0f;
        for (int y = 0; y < photo.height; y++)
        {
            for (int x = 0; x < photo.width; x++)
            {
                float alpha = pixels[y * photo.width + x].a;
                if (alpha < 0.03f) continue;
                
                covered += 1f; // Glass counts like any other part of the object
                minX = Mathf.Min(minX, x);
                maxX = Mathf.Max(maxX, x);
                minY = Mathf.Min(minY, y);
                maxY = Mathf.Max(maxY, y);
            }
        }
        if (maxX < 0) return photo; // Empty picture

        // How many photo pixels end up in one icon pixel
        float longestSide = Mathf.Max((maxX - minX + 1f) / width, (maxY - minY + 1f) / height);
        float step = Mathf.Max(longestSide / maxFill, Mathf.Sqrt(covered / (targetCoverage * width * height)));
        Vector2 center = new Vector2((minX + maxX + 1) * 0.5f, (minY + maxY + 1) * 0.5f);

        bool isCentered = (center - new Vector2(photo.width, photo.height) * 0.5f).magnitude < width * 0.01f;
        if (photo.width == width && isCentered && Mathf.Abs(step - 1f) < 0.03f) return photo;

        Texture2D icon = new Texture2D(width, height, TextureFormat.ARGB32, false);
        Color[] iconPixels = new Color[width * height];
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                // Average several spots for smooth edges
                Color sum = Color.clear;
                for (int i = 0; i < Sharpness * Sharpness; i++)
                {
                    float offsetX = (i % Sharpness + 0.5f) / Sharpness;
                    float offsetY = (i / Sharpness + 0.5f) / Sharpness;
                    Color sample = Sample(pixels, photo.width, photo.height,
                        center.x + (x + offsetX - width * 0.5f) * step,
                        center.y + (y + offsetY - height * 0.5f) * step);
                    sum += new Color(sample.r * sample.a, sample.g * sample.a, sample.b * sample.a, sample.a);
                }

                float totalAlpha = sum.a;
                iconPixels[y * width + x] = totalAlpha <= 0f ? new Color(1f, 1f, 1f, 0f) :
                    new Color(sum.r / totalAlpha, sum.g / totalAlpha, sum.b / totalAlpha, totalAlpha / (Sharpness * Sharpness));
            }
        }
        icon.SetPixels(iconPixels);
        icon.Apply();
        return icon;
    }

    private static Color Sample(Color[] pixels, int width, int height, float x, float y)
    {
        x -= 0.5f;
        y -= 0.5f;
        int left = Mathf.FloorToInt(x);
        int bottom = Mathf.FloorToInt(y);
        return Color.Lerp(
            Color.Lerp(Pixel(pixels, width, height, left, bottom), Pixel(pixels, width, height, left + 1, bottom), x - left),
            Color.Lerp(Pixel(pixels, width, height, left, bottom + 1), Pixel(pixels, width, height, left + 1, bottom + 1), x - left),
            y - bottom);
    }

    private static Color Pixel(Color[] pixels, int width, int height, int x, int y)
    {
        if (x < 0 || y < 0 || x >= width || y >= height) return new Color(1f, 1f, 1f, 0f);
        return pixels[y * width + x];
    }
}
