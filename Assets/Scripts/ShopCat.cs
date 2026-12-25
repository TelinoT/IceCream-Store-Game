using UnityEngine;

// The shop cat naps on the counter. Stroke it with the finger and it purrs, lifts its head and gets hearts.
public class ShopCat : MonoBehaviour
{
    public static ShopCat Instance;

    [Header("Parts")]
    public Transform body;
    public Transform head;
    public Transform tail;
    public GameObject sleepingEyes;
    public GameObject happyEyes;
    public ParticleSystem hearts;
    public ParticleSystem sleepBubbles;

    [Header("Petting")]
    [Tooltip("How far to stroke for one heart, as a share of the screen's height")]
    public float strokePerHeart = 0.22f;
    [Tooltip("How long it stays awake after the last stroke")]
    public float awakeTime = 2.5f;

    private Collider touchArea;
    private bool isPetting = false;
    private Vector2 lastFinger;
    private float stroke = 0f;
    private float lastStrokeTime = -100f;
    private float awake = 0f; // 0 = asleep, 1 = enjoys it
    private float lean = 0f;
    private float purring = 0f;

    private Quaternion headRotation;
    private Vector3 headPosition;
    private Quaternion tailRotation;
    private Vector3 bodyScale;

    void Awake()
    {
        Instance = this;
        touchArea = GetComponent<Collider>();
        headRotation = head.localRotation;
        headPosition = head.localPosition;
        tailRotation = tail.localRotation;
        bodyScale = body.localScale;
        ShowEyes(false);
    }

    void OnDisable()
    {
        if (AudioManager.Instance != null) AudioManager.Instance.SetLoop("Purr", false);
    }

    public bool TryStartPetting(Ray ray, Vector2 finger)
    {
        isPetting = touchArea.Raycast(ray, out _, 10f);
        lastFinger = finger;
        return isPetting;
    }

    public void Stroke(Ray ray, Vector2 finger)
    {
        if (!isPetting) return;

        float distance = Vector2.Distance(finger, lastFinger) / Screen.height;
        float sideways = (finger.x - lastFinger.x) / Screen.height;
        lastFinger = finger;
        if (distance < 0.001f || !touchArea.Raycast(ray, out _, 10f)) return;

        lastStrokeTime = Time.time;
        lean = Mathf.Clamp(lean + sideways * 60f, -9f, 9f);
        
        stroke += distance;
        if (stroke < strokePerHeart) return;

        stroke = 0f;
        hearts.Emit(1);
        Haptics.Soft();
    }

    public void StopPetting()
    {
        isPetting = false;
    }

    private void ShowEyes(bool areHappy)
    {
        sleepingEyes.SetActive(!areHappy);
        happyEyes.SetActive(areHappy);
    }

    void Update()
    {
        float sinceStroke = Time.time - lastStrokeTime;
        bool isAwake = sinceStroke < awakeTime;
        awake = Mathf.MoveTowards(awake, isAwake ? 1f : 0f, Time.deltaTime * (isAwake ? 4f : 1.2f));
        lean = Mathf.Lerp(lean, 0f, 3f * Time.deltaTime);
        purring = Mathf.MoveTowards(purring, sinceStroke < 1.2f ? 1f : 0f, Time.deltaTime * 3f);

        AudioManager.Instance.SetLoop("Purr", sinceStroke < 1.2f);
        if (happyEyes.activeSelf != awake > 0.4f) ShowEyes(awake > 0.4f);

        ParticleSystem.EmissionModule bubbles = sleepBubbles.emission;
        bubbles.enabled = awake <= 0f;

        // Slow breathing while asleep, a fast little tremble while purring
        float breath = Mathf.Sin(Time.time * Mathf.Lerp(1.6f, 2.6f, awake));
        float tremble = Mathf.Sin(Time.time * 75f) * 0.004f * purring;
        body.localScale = Vector3.Scale(bodyScale, new Vector3(1f + breath * 0.008f, 1f + breath * 0.022f + tremble, 1f + breath * 0.012f));

        float lift = Mathf.SmoothStep(0f, 1f, awake);
        head.localPosition = headPosition + Vector3.up * (lift * 0.012f + breath * 0.0012f);
        head.localRotation = headRotation * Quaternion.Euler(-lift * 14f, 0f, lean + lift * Mathf.Sin(Time.time * 2.2f) * 4f);

        // The tail twitches now and then, and sways when the cat is happy
        float twitch = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Time.time * 0.7f)), 24f) * Mathf.Sin(Time.time * 14f) * 5f;
        float swayAngle = Mathf.Sin(Time.time * 3.5f) * 9f * lift;
        tail.localRotation = tailRotation * Quaternion.Euler(0f, twitch + swayAngle, 0f);
    }
}
