using UnityEngine;

// Draws the chocolate around a cone's rim. It gets taller the longer the cone is dipped, with a drippy lower edge.
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class ChocolateCoat : MonoBehaviour
{
    private const int Segments = 40;
    private const int Rings = 6;
    
    // Shape of the cone model (in its own space): how wide it is at which height
    private static readonly float[] ProfileHeight = { 0f, 0.46f, 0.52f, 0.66f, 0.69f, 0.73f };
    private static readonly float[] ProfileRadius = { 0.088f, 0.161f, 0.185f, 0.199f, 0.216f, 0.216f };
    private const float TopHeight = 0.735f;
    private const float FullLength = 0.36f;
    private const float Thickness = 0.012f;

    public float Progress { get; private set; }

    private Mesh mesh;
    private float[] dripLengths;

    public static ChocolateCoat Create(Transform cone, Material material)
    {
        GameObject obj = new GameObject("ChocolateCoat", typeof(MeshFilter), typeof(MeshRenderer));
        obj.transform.SetParent(cone, false);
        obj.GetComponent<MeshRenderer>().sharedMaterial = material;
        return obj.AddComponent<ChocolateCoat>();
    }

    void Awake()
    {
        mesh = new Mesh();
        GetComponent<MeshFilter>().mesh = mesh;

        // A few waves on top of each other make every cone's drips look different
        float phaseA = Random.Range(0f, 6.28f);
        float phaseB = Random.Range(0f, 6.28f);
        dripLengths = new float[Segments + 1];
        for (int i = 0; i <= Segments; i++)
        {
            float angle = i * Mathf.PI * 2f / Segments;
            float wave = Mathf.Sin(angle * 5f + phaseA) * 0.6f + Mathf.Sin(angle * 3f + phaseB) * 0.4f;
            dripLengths[i] = 0.8f + wave * 0.2f;
        }
    }

    void OnDestroy()
    {
        Destroy(mesh);
    }

    public void SetProgress(float progress)
    {
        Progress = Mathf.Clamp01(progress);

        // One extra ring at the top closes the rim, one at the bottom rounds off the edge
        int ringCount = Rings + 3;
        Vector3[] vertices = new Vector3[ringCount * (Segments + 1)];
        int[] triangles = new int[(ringCount - 1) * Segments * 6];

        for (int i = 0; i <= Segments; i++)
        {
            float angle = i * Mathf.PI * 2f / Segments;
            Vector3 direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            float length = FullLength * Progress * dripLengths[i];

            for (int ring = 0; ring < ringCount; ring++)
            {
                float along = Mathf.Clamp01((ring - 1) / (float)Rings);
                float height = TopHeight - length * along;
                float radius = RadiusAt(height) + Thickness;

                if (ring == 0) radius *= 0.8f;
                if (ring == ringCount - 1) radius -= Thickness * 1.5f;

                vertices[ring * (Segments + 1) + i] = direction * radius + Vector3.up * height;
            }
        }

        int t = 0;
        for (int ring = 0; ring < ringCount - 1; ring++)
        {
            for (int i = 0; i < Segments; i++)
            {
                int a = ring * (Segments + 1) + i;
                int b = a + Segments + 1;
                triangles[t++] = a; triangles[t++] = a + 1; triangles[t++] = b;
                triangles[t++] = a + 1; triangles[t++] = b + 1; triangles[t++] = b;
            }
        }

        mesh.Clear();
        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
    }

    private static float RadiusAt(float height)
    {
        for (int i = 1; i < ProfileHeight.Length; i++)
        {
            if (height <= ProfileHeight[i])
            {
                float t = Mathf.InverseLerp(ProfileHeight[i - 1], ProfileHeight[i], height);
                return Mathf.Lerp(ProfileRadius[i - 1], ProfileRadius[i], t);
            }
        }
        return ProfileRadius[ProfileRadius.Length - 1];
    }
}
