using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// The city outside is huge, but the player only sees a small part of it through the door and the windows.
// The rest is not drawn while playing, that keeps the game smooth on phones.
// After changing the walls, the windows, the street or a camera position: right click on this component > Find What You Can See
public class StreetView : MonoBehaviour
{
    [Tooltip("The walls that hide the street")]
    public Renderer[] walls;
    [Tooltip("Everywhere the camera goes")]
    public Vector3[] cameraPath;
    [Tooltip("Filled in by \"Find What You Can See\"")]
    public Renderer[] neverSeen;
    [Tooltip("Not seen either, but their shadows are")]
    public Renderer[] onlyShadows;
    public Light sun;

    void Awake()
    {
        foreach (Renderer part in neverSeen)
        {
            if (part != null) part.enabled = false;
        }
        foreach (Renderer part in onlyShadows)
        {
            if (part != null) part.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
        }
    }

#if UNITY_EDITOR
    [ContextMenu("Find What You Can See")]
    public void FindWhatYouCanSee()
    {
        const int size = 1024;
        const float stepLength = 0.25f;

        // Every part of the city gets its own color, then we look which colors are in the pictures
        Renderer[] parts = GetComponentsInChildren<Renderer>();
        Shader shader = Shader.Find("Hidden/StreetViewId");
        Material[] colors = new Material[parts.Length + 1];
        for (int i = 0; i < colors.Length; i++)
        {
            colors[i] = new Material(shader);
            colors[i].SetVector("_Id", new Vector4((i & 255) / 255f, (i >> 8) / 255f, 0f, 1f));
        }

        RenderTexture target = new RenderTexture(size, size, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
        target.filterMode = FilterMode.Point;
        Texture2D picture = new Texture2D(size, size, TextureFormat.RGBA32, false, true);
        HashSet<int> seen = new HashSet<int>();
        Matrix4x4 projection = Matrix4x4.Perspective(91f, 1f, 0.05f, 1000f);
        Vector3[] directions = { Vector3.right, Vector3.forward, Vector3.back, Vector3.left };

        List<Vector3> positions = new List<Vector3> { cameraPath[0] };
        for (int i = 1; i < cameraPath.Length; i++)
        {
            int steps = Mathf.CeilToInt(Vector3.Distance(cameraPath[i - 1], cameraPath[i]) / stepLength);
            for (int s = 1; s <= steps; s++) positions.Add(Vector3.Lerp(cameraPath[i - 1], cameraPath[i], s / (float)steps));
        }

        foreach (Vector3 position in positions)
        {
            foreach (Vector3 direction in directions)
            {
                Matrix4x4 view = Matrix4x4.Scale(new Vector3(1f, 1f, -1f)) * Matrix4x4.TRS(position, Quaternion.LookRotation(direction), Vector3.one).inverse;
                Plane[] frustum = GeometryUtility.CalculateFrustumPlanes(projection * view);

                CommandBuffer commands = new CommandBuffer();
                commands.SetRenderTarget(target);
                commands.ClearRenderTarget(true, true, Color.clear);
                commands.SetViewProjectionMatrices(view, projection);
                foreach (Renderer wall in walls) Draw(commands, wall, colors[0]);
                for (int i = 0; i < parts.Length; i++)
                {
                    if (GeometryUtility.TestPlanesAABB(frustum, parts[i].bounds)) Draw(commands, parts[i], colors[i + 1]);
                }
                Graphics.ExecuteCommandBuffer(commands);
                commands.Release();

                RenderTexture.active = target;
                picture.ReadPixels(new Rect(0, 0, size, size), 0, 0);
                RenderTexture.active = null;
                foreach (Color32 pixel in picture.GetRawTextureData<Color32>()) seen.Add(pixel.r + (pixel.g << 8));
            }
        }

        // Glass is not in the pictures, it belongs to the walls next to it
        List<Bounds> seenBounds = new List<Bounds>();
        for (int i = 0; i < parts.Length; i++)
        {
            if (seen.Contains(i + 1)) seenBounds.Add(parts[i].bounds);
        }

        Bounds shop = walls[0].bounds;
        foreach (Renderer wall in walls) shop.Encapsulate(wall.bounds);
        Vector3 center = shop.center;
        List<Bounds> shadowed = seenBounds.FindAll(b => Vector3.Distance(b.ClosestPoint(center), center) < 30f);
        shadowed.Add(shop);

        List<Renderer> hidden = new List<Renderer>();
        List<Renderer> shadows = new List<Renderer>();
        for (int i = 0; i < parts.Length; i++)
        {
            Bounds near = parts[i].bounds;
            near.Expand(0.5f);
            bool isSeen = IsGlass(parts[i]) ? seenBounds.Exists(b => b.size.magnitude < 40f && b.Intersects(near)) : seen.Contains(i + 1);
            if (isSeen) continue;

            // Everything between the object and the place where its shadow lands
            Bounds shadow = parts[i].bounds;
            Vector3 down = sun.transform.forward * (shadow.max.y / -sun.transform.forward.y);
            shadow.Encapsulate(new Bounds(shadow.center + down, shadow.size));
            bool castsShadow = !IsGlass(parts[i]) && shadowed.Exists(b => b.Intersects(shadow));
            (castsShadow ? shadows : hidden).Add(parts[i]);
        }
        neverSeen = hidden.ToArray();
        onlyShadows = shadows.ToArray();
        UnityEditor.EditorUtility.SetDirty(this);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);

        foreach (Material color in colors) DestroyImmediate(color);
        DestroyImmediate(target);
        DestroyImmediate(picture);
        Debug.Log($"{parts.Length - hidden.Count - shadows.Count} of {parts.Length} parts of the city can be seen from the shop");
    }

    private static bool IsGlass(Renderer part) => part.sharedMaterial != null && part.sharedMaterial.renderQueue >= 2450;

    private static void Draw(CommandBuffer commands, Renderer part, Material color)
    {
        if (IsGlass(part)) return;
        for (int i = 0; i < part.sharedMaterials.Length; i++) commands.DrawRenderer(part, color, i, 0);
    }
#endif
}
