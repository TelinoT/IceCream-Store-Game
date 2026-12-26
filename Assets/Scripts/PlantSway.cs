using System.Collections.Generic;
using UnityEngine;

// Lets the leaves and flowers of a decoration move a little, as if there was a soft breeze. Pots stand still.
public class PlantSway : MonoBehaviour
{
    [Tooltip("How far single flowers and leaves lean (degrees)")]
    public float leanAngle = 2.2f;
    [Tooltip("How far the top of a potted plant moves, as a share of its height")]
    public float potStrength = 0.03f;
    public float speed = 1.1f;

    private const float PotShare = 0.35f; // The lower part of a potted plant that stands still

    // A flower or leaf that is its own object
    private class Stem
    {
        public Transform transform;
        public Vector3 position, pivot;
        public Quaternion rotation;
        public float phase;
    }

    // Pot and plant in one model, so only the upper part is bent
    private class Pot
    {
        public Mesh mesh;
        public Vector3[] rest, vertices;
        public float[] amounts;
        public Vector3 sideways, forwards;
        public float phase;
    }

    private readonly List<Stem> stems = new List<Stem>();
    private readonly List<Pot> pots = new List<Pot>();

    public static bool IsStem(string name) => name.StartsWith("Tulip") || name.StartsWith("Daisy") || name.StartsWith("Leaf");
    public static bool IsPot(string name) => name.StartsWith("TSP_Plant");

    void Start()
    {
        foreach (MeshFilter part in GetComponentsInChildren<MeshFilter>(true))
        {
            float phase = part.transform.position.x * 3f + part.transform.position.z * 5f;
            if (IsStem(part.name)) AddStem(part.transform, part.GetComponent<Renderer>().bounds, phase);
            else if (IsPot(part.name) && part.sharedMesh.isReadable) AddPot(part, phase);
        }
    }

    private void AddStem(Transform part, Bounds bounds, float phase)
    {
        Vector3 pivot = new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
        stems.Add(new Stem { transform = part, position = part.position, rotation = part.rotation, pivot = pivot, phase = phase });
    }

    private void AddPot(MeshFilter part, float phase)
    {
        Pot pot = new Pot { mesh = part.mesh, phase = phase }; // A copy that only belongs to this plant
        pot.mesh.MarkDynamic();
        pot.rest = pot.mesh.vertices;
        pot.vertices = pot.mesh.vertices;
        pot.amounts = new float[pot.rest.Length];

        float bottom = float.MaxValue, top = float.MinValue;
        for (int i = 0; i < pot.rest.Length; i++)
        {
            pot.amounts[i] = part.transform.TransformPoint(pot.rest[i]).y;
            bottom = Mathf.Min(bottom, pot.amounts[i]);
            top = Mathf.Max(top, pot.amounts[i]);
        }

        float height = Mathf.Max(0.01f, top - bottom);
        for (int i = 0; i < pot.amounts.Length; i++)
        {
            float share = Mathf.Clamp01(((pot.amounts[i] - bottom) / height - PotShare) / (1f - PotShare));
            pot.amounts[i] = share * share;
        }

        pot.sideways = part.transform.InverseTransformVector(Vector3.forward * height * potStrength);
        pot.forwards = part.transform.InverseTransformVector(Vector3.right * height * potStrength);
        pots.Add(pot);
    }

    private float Wind(float phase) => Mathf.Sin(Time.unscaledTime * speed + phase) + Mathf.Sin((Time.unscaledTime * speed + phase) * 2.3f) * 0.3f;

    void Update()
    {
        foreach (Stem stem in stems)
        {
            Quaternion lean = Quaternion.Euler(Wind(stem.phase + 2f) * leanAngle * 0.6f, 0f, Wind(stem.phase) * leanAngle);
            stem.transform.SetPositionAndRotation(stem.pivot + lean * (stem.position - stem.pivot), lean * stem.rotation);
        }

        foreach (Pot pot in pots)
        {
            Vector3 offset = pot.sideways * Wind(pot.phase) + pot.forwards * Wind(pot.phase + 2f) * 0.6f;
            for (int i = 0; i < pot.vertices.Length; i++) pot.vertices[i] = pot.rest[i] + offset * pot.amounts[i];
            pot.mesh.vertices = pot.vertices;
        }
    }
}
