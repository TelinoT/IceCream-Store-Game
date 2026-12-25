using UnityEngine;
using System.Collections;
using System.Collections.Generic;

// The surface of the melted chocolate: cones and drops send small waves across it
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class ChocolateRipples : MonoBehaviour
{
    public float radius = 0.1f;
    public float waveHeight = 0.0045f;
    public float waveSpeed = 0.13f;
    [Tooltip("Height of the counter, for drops that miss the bowl")]
    public float counterHeight = 1.052f;

    private const int Rings = 26;
    private const int Segments = 44;
    private const float WaveLength = 0.03f;
    private const float WaveLife = 1.4f;

    private class Wave
    {
        public Vector2 center;
        public float age;
        public float strength;
    }

    private readonly List<Wave> waves = new List<Wave>();
    private Vector3[] vertices;
    private Mesh mesh;

    void Awake()
    {
        vertices = new Vector3[1 + Rings * Segments];
        int[] triangles = new int[Segments * 3 + (Rings - 1) * Segments * 6];
        int t = 0;
        for (int i = 0; i < Segments; i++)
        {
            int next = (i + 1) % Segments;
            triangles[t++] = 0; triangles[t++] = 1 + next; triangles[t++] = 1 + i;
            for (int ring = 0; ring < Rings - 1; ring++)
            {
                int a = 1 + ring * Segments + i;
                int b = 1 + ring * Segments + next;
                triangles[t++] = a; triangles[t++] = b; triangles[t++] = a + Segments;
                triangles[t++] = b; triangles[t++] = b + Segments; triangles[t++] = a + Segments;
            }
        }

        for (int ring = 0; ring < Rings; ring++)
        {
            for (int i = 0; i < Segments; i++)
            {
                float angle = i * Mathf.PI * 2f / Segments;
                float distance = radius * (ring + 1) / Rings;
                vertices[1 + ring * Segments + i] = new Vector3(Mathf.Cos(angle) * distance, 0f, Mathf.Sin(angle) * distance);
            }
        }

        mesh = new Mesh();
        mesh.MarkDynamic();
        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
        GetComponent<MeshFilter>().sharedMesh = mesh;
    }

    void OnDestroy()
    {
        Destroy(mesh);
    }

    public void Splash(Vector3 worldPoint, float strength)
    {
        Vector3 local = transform.InverseTransformPoint(worldPoint);
        if (waves.Count >= 6) waves.RemoveAt(0);
        waves.Add(new Wave { center = new Vector2(local.x, local.z), strength = strength });
    }

    void Update()
    {
        if (waves.Count == 0) return;

        foreach (Wave wave in waves) wave.age += Time.deltaTime;
        waves.RemoveAll(w => w.age > WaveLife);

        for (int i = 0; i < vertices.Length; i++)
        {
            float height = 0f;
            Vector2 point = new Vector2(vertices[i].x, vertices[i].z);
            foreach (Wave wave in waves)
            {
                float offset = Vector2.Distance(point, wave.center) - wave.age * waveSpeed;
                float packet = Mathf.Exp(-Mathf.Pow(offset / (WaveLength * 0.9f), 2f));
                height += Mathf.Cos(offset / WaveLength * Mathf.PI * 2f) * packet * wave.strength * Mathf.Pow(1f - wave.age / WaveLife, 1.5f);
            }
            vertices[i].y = height * waveHeight;
        }
        mesh.vertices = vertices;
        mesh.RecalculateNormals();
    }

    // A drop that falls from a freshly dipped cone
    public void Drip(Vector3 from)
    {
        StartCoroutine(FallingDrop(from));
    }

    private IEnumerator FallingDrop(Vector3 from)
    {
        GameObject drop = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Destroy(drop.GetComponent<Collider>());
        drop.name = "ChocolateDrop";
        drop.GetComponent<MeshRenderer>().sharedMaterial = GetComponent<MeshRenderer>().sharedMaterial;
        float size = Random.Range(0.008f, 0.012f);

        Vector3 flat = from - transform.position;
        flat.y = 0f;
        bool hitsChocolate = flat.magnitude < radius;
        float floor = hitsChocolate ? transform.position.y : counterHeight;

        // It hangs and gets longer first, then lets go
        float elapsed = 0f;
        Vector3 position = from;
        while (elapsed < 0.16f)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / 0.16f);
            drop.transform.position = from + Vector3.down * t * size;
            drop.transform.localScale = new Vector3(size, size * (1f + t * 0.8f), size) * t;
            yield return null;
        }

        float speed = 0f;
        position = drop.transform.position;
        while (position.y > floor)
        {
            speed += 5f * Time.deltaTime;
            position.y -= speed * Time.deltaTime;
            drop.transform.position = position;
            yield return null;
        }

        AudioManager.Instance.Play("Drip");
        if (hitsChocolate)
        {
            Splash(position, 0.6f);
            Destroy(drop);
            yield break;
        }

        // On the counter it leaves a small stain that fades away
        drop.transform.position = new Vector3(position.x, floor, position.z);
        elapsed = 0f;
        while (elapsed < 1.6f)
        {
            elapsed += Time.deltaTime;
            float spread = 1f - Mathf.Pow(1f - Mathf.Clamp01(elapsed / 0.12f), 3f);
            float fade = Mathf.Clamp01((1.6f - elapsed) / 0.3f);
            drop.transform.localScale = new Vector3(size * (1f + spread), size * Mathf.Lerp(1f, 0.25f, spread), size * (1f + spread)) * fade;
            yield return null;
        }
        Destroy(drop);
    }
}
