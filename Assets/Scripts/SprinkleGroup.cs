using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class SprinkleGroup : MonoBehaviour
{
    private const float FallDuration = 0.28f;
    private const float BounceDuration = 0.13f;
    
    private List<GameObject> hiddenSprinkles = new List<GameObject>();

    void Awake()
    {
        // Gather all child sprinkles and hide them immediately
        foreach (Transform child in transform)
        {
            hiddenSprinkles.Add(child.gameObject);
            child.gameObject.SetActive(false);
        }
    }

    // The sprinkles fall out of the jar at "from", bounce once and stick
    public void RevealRandom(float percentage, Vector3 from)
    {
        // Calculate how many total sprinkles should be visible at this percentage
        int targetActive = Mathf.RoundToInt(transform.childCount * percentage);
        int currentlyActive = transform.childCount - hiddenSprinkles.Count;
        int toActivate = targetActive - currentlyActive;

        // Pick random sprinkles from the hidden list and turn them on
        for (int i = 0; i < toActivate; i++)
        {
            if (hiddenSprinkles.Count == 0) break;

            int randomIndex = Random.Range(0, hiddenSprinkles.Count);
            GameObject sprinkle = hiddenSprinkles[randomIndex];
            hiddenSprinkles.RemoveAt(randomIndex);
            
            StartCoroutine(FallOnto(sprinkle, from, Random.Range(0f, 0.15f)));
        }
    }

    // A few always miss the ice cream and hop across the mat
    public void SpillStrays(int count, Vector3 from, Transform stack)
    {
        for (int i = 0; i < count; i++)
        {
            GameObject source = transform.GetChild(Random.Range(0, transform.childCount)).gameObject;
            GameObject stray = Instantiate(source, stack);
            stray.transform.localScale = Vector3.Scale(source.transform.localScale, transform.lossyScale);
            
            Vector2 direction = Random.insideUnitCircle.normalized * Random.Range(0.07f, 0.13f);
            StartCoroutine(FallPast(stray, from, new Vector3(direction.x, 0.004f, direction.y), Random.Range(0f, 0.15f)));
        }
    }

    private IEnumerator FallOnto(GameObject sprinkle, Vector3 from, float delay)
    {
        yield return new WaitForSeconds(delay);

        Transform piece = sprinkle.transform;
        Vector3 restPosition = piece.localPosition;
        Quaternion restRotation = piece.localRotation;
        Vector3 start = transform.InverseTransformPoint(from + Random.insideUnitSphere * 0.02f);
        Quaternion spin = Random.rotation;
        float bounceHeight = Random.Range(0.012f, 0.025f) / Mathf.Max(transform.lossyScale.y, 0.001f);
        
        piece.localPosition = start;
        sprinkle.SetActive(true);

        float elapsed = 0f;
        while (elapsed < FallDuration + BounceDuration)
        {
            elapsed += Time.deltaTime;
            float fall = Mathf.Clamp01(elapsed / FallDuration);
            float bounce = Mathf.Clamp01((elapsed - FallDuration) / BounceDuration);

            Vector3 position = Vector3.Lerp(start, restPosition, fall);
            position.y = Mathf.Lerp(start.y, restPosition.y, fall * fall) + Mathf.Sin(bounce * Mathf.PI) * bounceHeight;
            piece.localPosition = position;
            piece.localRotation = Quaternion.Slerp(spin, restRotation, (fall + bounce) * 0.5f);
            yield return null;
        }

        piece.localPosition = restPosition;
        piece.localRotation = restRotation;
    }

    private IEnumerator FallPast(GameObject stray, Vector3 from, Vector3 landing, float delay)
    {
        stray.SetActive(false);
        yield return new WaitForSeconds(delay);
        if (stray == null) yield break; // Thrown away in the meantime

        Transform piece = stray.transform;
        Vector3 start = piece.parent.InverseTransformPoint(from + Random.insideUnitSphere * 0.03f);
        Vector3 size = piece.localScale;
        Vector3 spinAxis = Random.onUnitSphere;
        piece.localPosition = start;
        stray.SetActive(true);

        // Fall, two smaller and smaller hops, then lie there for a moment and shrink away
        float elapsed = 0f;
        while (elapsed < 2.6f)
        {
            if (piece == null) yield break;
            
            elapsed += Time.deltaTime;
            float fall = Mathf.Clamp01(elapsed / 0.34f);
            float hopA = Mathf.Clamp01((elapsed - 0.34f) / 0.2f);
            float hopB = Mathf.Clamp01((elapsed - 0.54f) / 0.12f);

            Vector3 position = Vector3.Lerp(start, landing, fall * 0.8f + hopA * 0.14f + hopB * 0.06f);
            position.y = Mathf.Lerp(start.y, landing.y, fall * fall) + Mathf.Sin(hopA * Mathf.PI) * 0.03f + Mathf.Sin(hopB * Mathf.PI) * 0.01f;
            piece.localPosition = position;
            if (hopB < 1f) piece.Rotate(spinAxis, 700f * Time.deltaTime, Space.World);
            piece.localScale = size * Mathf.Clamp01((2.6f - elapsed) / 0.3f);
            yield return null;
        }
        Destroy(stray);
    }
}
