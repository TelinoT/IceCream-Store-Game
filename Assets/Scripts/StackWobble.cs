using UnityEngine;

// Lets the whole ice cream squish and sway when something lands on it
public class StackWobble : MonoBehaviour
{
    public float duration = 0.7f;
    public float squish = 0.13f;
    public float sway = 3.5f;

    private float elapsed = -1f;
    private float strength;
    private Vector2 swayDirection;
    private Quaternion restRotation;

    public void Land(float newStrength)
    {
        Settle();
        restRotation = transform.localRotation;
        strength = newStrength;
        elapsed = 0f;
        swayDirection = Random.insideUnitCircle.normalized;
    }

    // Straightens the ice cream right away, so new parts are attached without being distorted
    public void Settle()
    {
        if (elapsed < 0f) return;
        elapsed = -1f;
        transform.localScale = Vector3.one;
        transform.localRotation = restRotation;
    }

    void LateUpdate()
    {
        if (elapsed < 0f) return;

        elapsed += Time.deltaTime;
        if (elapsed >= duration)
        {
            Settle();
            return;
        }

        float fade = Mathf.Pow(1f - elapsed / duration, 2f) * strength;
        float bounce = Mathf.Cos(elapsed * 26f) * squish * fade;
        float tilt = Mathf.Sin(elapsed * 19f) * sway * fade;
        transform.localScale = new Vector3(1f + bounce * 0.5f, 1f - bounce, 1f + bounce * 0.5f);
        transform.localRotation = restRotation * Quaternion.Euler(tilt * swayDirection.x, 0f, tilt * swayDirection.y);
    }
}
