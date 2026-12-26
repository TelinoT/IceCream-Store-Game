using UnityEngine;
using System.Collections.Generic;

public class RandomObjectActivator : MonoBehaviour
{
    [Tooltip("List of objects to choose from")]
    public List<GameObject> objects = new List<GameObject>();

    [Tooltip("Don't pick something that was picked shortly before (used for the customers)")]
    public bool avoidRecent;

    // Enough that nobody meets their own twin in the shop
    private const int RememberedPicks = 8;
    private static readonly Queue<string> recent = new Queue<string>();

    private static bool IsRecent(GameObject obj) => obj != null && recent.Contains(obj.name);

    void Start()
    {
        if (objects == null || objects.Count == 0)
        {
            Debug.LogWarning("No objects assigned to RandomObjectActivator.");
            return;
        }

        // Deactivate all objects first
        foreach (GameObject obj in objects)
        {
            if (obj != null)
                obj.SetActive(false);
        }

        // Pick a random one that was not here just now and activate it
        int randomIndex = Random.Range(0, objects.Count);
        for (int i = 0; avoidRecent && i < objects.Count && IsRecent(objects[randomIndex]); i++)
            randomIndex = (randomIndex + 1) % objects.Count;

        if (objects[randomIndex] != null)
        {
            objects[randomIndex].SetActive(true);
            if (avoidRecent) recent.Enqueue(objects[randomIndex].name);
            if (recent.Count > RememberedPicks) recent.Dequeue();
        }
    }
}