using UnityEngine;

// Whipped cream that is piped on ring by ring and ends in a little peak
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class CreamSwirl : MonoBehaviour
{
    private const int Rings = 130;
    private const int Sides = 20;
    private const float Turns = 3.4f;
    private const float Height = 0.07f;
    private const float CoilRadius = 0.027f;
    private const float Thickness = 0.0165f;
    private const float RidgeCount = 5f;

    private Mesh mesh;
    private readonly Vector3[] vertices = new Vector3[Rings * (Sides + 1)];
    
    // Where the nozzle is right now (the coil's centre line)
    public Vector3 Tip { get; private set; }

    public static CreamSwirl Create(Transform parent, Material material, Vector2 paletteUV, int layer)
    {
        GameObject obj = new GameObject("CreamSwirl", typeof(MeshFilter), typeof(MeshRenderer));
        obj.layer = layer;
        obj.transform.SetParent(parent, false);
        
        // The swirl is modelled in its real size, no matter how the parent is scaled
        Vector3 scale = parent.lossyScale;
        obj.transform.localScale = new Vector3(1f / scale.x, 1f / scale.y, 1f / scale.z);
        obj.GetComponent<MeshRenderer>().sharedMaterial = material;
        
        CreamSwirl swirl = obj.AddComponent<CreamSwirl>();
        Vector2[] uv = new Vector2[Rings * (Sides + 1)];
        System.Array.Fill(uv, paletteUV);
        swirl.mesh.uv = uv;
        return swirl;
    }

    void Awake()
    {
        mesh = new Mesh();
        mesh.MarkDynamic();
        GetComponent<MeshFilter>().sharedMesh = mesh;
        SetProgress(0f);
    }

    void OnDestroy()
    {
        Destroy(mesh);
    }

    public void SetProgress(float progress)
    {
        // The last rings close the end, wherever the cream currently stops
        float end = Mathf.Lerp(0.02f, 1f, progress);
        for (int ring = 0; ring < Rings; ring++)
        {
            float along = end * ring / (Rings - 1f);
            Vector3 center = CenterAt(along);
            Vector3 direction = (CenterAt(along + 0.004f) - center).normalized;
            Vector3 side = Vector3.Cross(Vector3.up, direction).normalized;
            Vector3 top = Vector3.Cross(direction, side);

            float toEnd = (end - along) * 9f;
            float thickness = Mathf.Lerp(Thickness, 0.004f, along * along) * Mathf.Sqrt(Mathf.Clamp01(toEnd)) * Mathf.Sqrt(Mathf.Clamp01(along * 40f + 0.05f));

            for (int i = 0; i <= Sides; i++)
            {
                float angle = i * Mathf.PI * 2f / Sides;
                float ridge = 1f + 0.13f * Mathf.Cos(angle * RidgeCount);
                vertices[ring * (Sides + 1) + i] = center + (side * Mathf.Cos(angle) + top * Mathf.Sin(angle)) * thickness * ridge;
            }
        }

        mesh.vertices = vertices;
        if (mesh.GetIndexCount(0) == 0) mesh.triangles = BuildTriangles();
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        Tip = CenterAt(end);
    }

    private static Vector3 CenterAt(float along)
    {
        float angle = along * Turns * Mathf.PI * 2f;
        float radius = CoilRadius * Mathf.Pow(Mathf.Clamp01(1f - along), 0.75f);
        return new Vector3(Mathf.Cos(angle) * radius, Thickness * 0.5f + along * Height, Mathf.Sin(angle) * radius);
    }

    private static int[] BuildTriangles()
    {
        int[] triangles = new int[(Rings - 1) * Sides * 6];
        int t = 0;
        for (int ring = 0; ring < Rings - 1; ring++)
        {
            for (int i = 0; i < Sides; i++)
            {
                int a = ring * (Sides + 1) + i;
                int b = a + Sides + 1;
                triangles[t++] = a; triangles[t++] = a + 1; triangles[t++] = b;
                triangles[t++] = a + 1; triangles[t++] = b + 1; triangles[t++] = b;
            }
        }
        return triangles;
    }
}
