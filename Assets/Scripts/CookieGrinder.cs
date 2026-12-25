using UnityEngine;
using System.Collections;

// Turned by drawing circles on the screen. Every bit of turning lets crumbs fall onto the ice cream.
public class CookieGrinder : MonoBehaviour
{
    [Tooltip("The part that spins while grinding")]
    public Transform crank;
    [Tooltip("Where the crumbs come out")]
    public Transform outlet;
    public GameObject[] crumbPrefabs;
    
    [Header("Settings")]
    public float turnsNeeded = 3f;
    public int crumbsPerTurn = 16;
    public float fallDuration = 0.25f;
    public LayerMask iceCreamLayer = 1 << 10;

    public GameObject CrumbParent { get; private set; }
    public bool IsDone => Mathf.Abs(turnedDegrees) >= turnsNeeded * 360f;

    private float turnedDegrees;
    private float furthestDegrees;
    private int crumbsDropped;
    private Vector2 lastDirection;

    public void Begin(Transform stackParent)
    {
        CrumbParent = new GameObject("CookieCrumbs");
        CrumbParent.transform.SetParent(stackParent, false);
    }

    public void StartStroke()
    {
        lastDirection = Vector2.zero;
    }

    // Adds up how much the finger's direction turns, so the circle can be drawn anywhere on the screen
    public void Turn(Vector2 movement)
    {
        Vector2 direction = movement.normalized;
        if (lastDirection != Vector2.zero)
        {
            float angle = Vector2.SignedAngle(lastDirection, direction);
            if (Mathf.Abs(angle) < 100f) // Swiping back and forth is not turning
            {
                turnedDegrees += angle;
                crank.Rotate(0f, -angle, 0f, Space.Self);
            }
        }
        lastDirection = direction;

        furthestDegrees = Mathf.Max(furthestDegrees, Mathf.Abs(turnedDegrees));
        int crumbsDue = Mathf.FloorToInt(furthestDegrees / 360f * crumbsPerTurn);
        if (crumbsDue / 4 > crumbsDropped / 4)
        {
            AudioManager.Instance.Play("SprinklesTake");
            Haptics.Tick();
        }
        while (crumbsDropped < crumbsDue)
        {
            crumbsDropped++;
            DropCrumb();
        }
    }

    private void DropCrumb()
    {
        // Try a few random spots around the outlet until one is above the ice cream
        for (int attempt = 0; attempt < 12; attempt++)
        {
            Vector2 spread = Random.insideUnitCircle * 0.07f;
            Vector3 origin = outlet.position + new Vector3(spread.x, 0f, spread.y);
            if (!Physics.Raycast(origin, Vector3.down, out RaycastHit hit, 1f, iceCreamLayer)) continue;

            GameObject crumb = Instantiate(crumbPrefabs[Random.Range(0, crumbPrefabs.Length)], CrumbParent.transform);
            crumb.transform.rotation = Random.rotation;
            crumb.transform.localScale *= Random.Range(0.7f, 1.2f);
            
            // The stack looks after its own crumbs, so they keep falling when the grinder is put away
            Vector3 from = CrumbParent.transform.InverseTransformPoint(outlet.position);
            Vector3 to = CrumbParent.transform.InverseTransformPoint(hit.point);
            MobileInputManager.Instance.StartCoroutine(Fall(crumb.transform, from, to, fallDuration));
            return;
        }
    }

    private static IEnumerator Fall(Transform crumb, Vector3 from, Vector3 to, float duration)
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            if (crumb == null) yield break; // Thrown away in the meantime
            
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            Vector3 position = Vector3.Lerp(from, to, t);
            position.y = Mathf.Lerp(from.y, to.y, t * t);
            crumb.localPosition = position;
            yield return null;
        }
    }
}
