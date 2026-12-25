using UnityEngine;

// While scraping, the ice cream rolls up like a thick ribbon. Once the scoop is full, the finished ball takes over.
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class ScoopCurl : MonoBehaviour
{
    private const int Steps = 90;
    private const int Corners = 8;
    private const float Turns = 2.4f;
    private const float Thickness = 0.011f;

    private Mesh mesh;
    private float radius;
    private Renderer[] ballRenderers;
    private readonly Vector3[] vertices = new Vector3[Steps * Corners];

    public static ScoopCurl Create(Transform scoop, Vector2 paletteUV)
    {
        Renderer[] renderers = scoop.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return null;

        Renderer ball = renderers[0];
        GameObject obj = new GameObject("ScoopCurl", typeof(MeshFilter), typeof(MeshRenderer));
        obj.transform.SetParent(scoop, false);
        obj.transform.position = ball.bounds.center;
        obj.transform.rotation = Quaternion.Euler(0f, 35f, 0f);
        Vector3 scale = scoop.lossyScale;
        obj.transform.localScale = new Vector3(1f / scale.x, 1f / scale.y, 1f / scale.z);
        obj.GetComponent<MeshRenderer>().sharedMaterial = ball.sharedMaterial;

        ScoopCurl curl = obj.AddComponent<ScoopCurl>();
        curl.radius = ball.bounds.extents.x;
        curl.ballRenderers = renderers;
        foreach (Renderer r in renderers) r.enabled = false;
        curl.SetProgress(0f);
        
        Vector2[] uv = new Vector2[Steps * Corners];
        System.Array.Fill(uv, paletteUV);
        curl.mesh.uv = uv;
        return curl;
    }

    void Awake()
    {
        mesh = new Mesh();
        mesh.MarkDynamic();
        GetComponent<MeshFilter>().sharedMesh = mesh;
    }

    void OnDestroy()
    {
        Destroy(mesh);
    }

    public void SetProgress(float progress)
    {
        float fullAngle = Turns * Mathf.PI * 2f;
        float outerAngle = fullAngle * Mathf.Lerp(0.12f, 1f, Mathf.Pow(progress, 0.7f));
        float rollRadius = radius * 0.95f;
        float middleWidth = radius * Mathf.Lerp(0.35f, 0.75f, progress); // Starts as a small roll and never gets wider than the ball

        for (int step = 0; step < Steps; step++)
        {
            float t = step / (Steps - 1f);
            float angle = outerAngle * t;
            float distance = Mathf.Lerp(0.006f, rollRadius, angle / fullAngle);
            distance += Mathf.Pow(Mathf.InverseLerp(0.85f, 1f, t), 2f) * 0.005f; // The loose end sticks out a little
            
            // The end of the ribbon always points down to the tub, so the roll turns while it grows
            float turned = angle - outerAngle - Mathf.PI * 0.5f;
            Vector3 outward = new Vector3(Mathf.Cos(turned), Mathf.Sin(turned), 0f);
            float halfWidth = middleWidth * Mathf.Sqrt(1f - Mathf.Pow(distance / (radius * 1.3f), 2f));
            float halfThickness = Thickness * 0.5f * Mathf.Sqrt(Mathf.Clamp01((1f - t) * 14f) * 0.85f + 0.15f);

            for (int i = 0; i < Corners; i++)
            {
                // A rectangle with soft corners
                float corner = (i + 0.5f) * Mathf.PI * 2f / Corners;
                float across = Mathf.Clamp(Mathf.Cos(corner) * 1.08f, -1f, 1f);
                float up = Mathf.Clamp(Mathf.Sin(corner) * 1.3f, -1f, 1f);
                vertices[step * Corners + i] = outward * (distance + up * halfThickness) + Vector3.forward * across * halfWidth;
            }
        }

        mesh.vertices = vertices;
        if (mesh.GetIndexCount(0) == 0) mesh.triangles = BuildTriangles();
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
    }

    public void ShowBall()
    {
        foreach (Renderer r in ballRenderers)
        {
            if (r != null) r.enabled = true;
        }
        Destroy(gameObject);
    }

    private static int[] BuildTriangles()
    {
        int[] triangles = new int[(Steps - 1) * Corners * 6 + (Corners - 2) * 6];
        int t = 0;
        for (int step = 0; step < Steps - 1; step++)
        {
            for (int i = 0; i < Corners; i++)
            {
                int a = step * Corners + i;
                int b = step * Corners + (i + 1) % Corners;
                int c = a + Corners;
                int d = b + Corners;
                triangles[t++] = a; triangles[t++] = b; triangles[t++] = c;
                triangles[t++] = b; triangles[t++] = d; triangles[t++] = c;
            }
        }
        int last = (Steps - 1) * Corners;
        for (int i = 1; i < Corners - 1; i++)
        {
            triangles[t++] = 0; triangles[t++] = i + 1; triangles[t++] = i;
            triangles[t++] = last; triangles[t++] = last + i; triangles[t++] = last + i + 1;
        }
        return triangles;
    }
}
