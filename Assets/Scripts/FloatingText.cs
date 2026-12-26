using UnityEngine;
using TMPro;

// A little price tag that rises where the money lands
public class FloatingText : MonoBehaviour
{
    [Header("Animation Settings")]
    public float lifetime = 1.2f;
    public float floatDistance = 1.5f;

    [Header("Tag")]
    public CanvasGroup group;
    public RectTransform paper;
    public float padding = 0.5f;

    private TextMeshProUGUI tmp;
    private float timer;
    private Vector3 startPos;
    private Vector3 initialScale;

    void Awake()
    {
        tmp = GetComponentInChildren<TextMeshProUGUI>();
        initialScale = transform.localScale;
        group.alpha = 0f; // Not a scale of zero, that would blur the letters
    }

    void Start()
    {
        startPos = transform.position;
        transform.rotation = Camera.main.transform.rotation;
    }

    void Update()
    {
        timer += Time.unscaledDeltaTime; // Finish even when the game pauses at the end of the day
        float progress = timer / lifetime;

        if (progress >= 1f)
        {
            Destroy(gameObject);
            return;
        }

        // Rises quickly and settles, without any wobble
        float rise = 1f - Mathf.Pow(1f - progress, 3f);
        transform.position = startPos + Vector3.up * (rise * floatDistance);

        float appear = 1f - Mathf.Pow(1f - Mathf.Clamp01(timer / 0.22f), 3f);
        transform.localScale = initialScale * Mathf.Lerp(0.7f, 1f, appear);
        group.alpha = appear * (1f - Mathf.SmoothStep(0f, 1f, (progress - 0.7f) / 0.3f));
    }

    public void MakeSmall(float size, float distance, float time)
    {
        initialScale *= size;
        floatDistance = distance;
        lifetime = time;
    }

    public void SetText(string text)
    {
        tmp.text = text;
        tmp.ForceMeshUpdate();
        paper.sizeDelta = new Vector2(tmp.textBounds.size.x + padding, paper.sizeDelta.y);
    }
}
