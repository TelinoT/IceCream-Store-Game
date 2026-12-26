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
    public GameObject openEyes;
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

    [Header("Watching")]
    [Tooltip("How often it opens its eyes when a customer comes in")]
    [Range(0f, 1f)] public float watchChance = 0.65f;
    public float watchTime = 5f;
    [Tooltip("How far it can turn its head")]
    public float maxHeadTurn = 62f;

    private Transform watched;
    private float watchUntil = 0f;
    private float watching = 0f; // 0 = asleep, 1 = looks at the customer
    private float headTurn = 0f;
    private float stretching = 0f; // 0 to 1 while it stretches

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
        ShowEyes();
        
        ParticleSystem.MainModule bubbles = sleepBubbles.main;
        bubbles.useUnscaledTime = true;
    }

    // Opens its eyes and follows a customer for a while
    public void Watch(Transform customer)
    {
        if (Random.value > watchChance) return;
        watched = customer;
        watchUntil = Time.unscaledTime + watchTime;
    }

    public void Stretch()
    {
        AudioManager.Instance.Play("Meow");
        stretching = 0.001f;
    }

    // Hearts for happy customers too
    public void SendHearts(Vector3 position, int amount)
    {
        ParticleSystem copy = Instantiate(hearts, position, hearts.transform.rotation);
        copy.Emit(amount);
        Destroy(copy.gameObject, 4f);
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

        lastStrokeTime = Time.unscaledTime;
        lean = Mathf.Clamp(lean + sideways * 60f, -9f, 9f);
        
        stroke += distance;
        if (stroke < strokePerHeart) return;

        stroke = 0f;
        hearts.Emit(1);
        Haptics.Soft();
        TaskManager.Instance.ReportProgress(TaskGoalType.PetCat, 1);

        CustomerOrder customer = Buttons.Instance.currentCustomer;
        if (customer != null) customer.WatchCat();
    }

    public void StopPetting()
    {
        isPetting = false;
    }

    private void ShowEyes()
    {
        bool areHappy = awake > 0.4f || (stretching > 0f && stretching < 1f);
        bool areOpen = !areHappy && watching > 0.35f && Mathf.Repeat(Time.unscaledTime, 2.7f) > 0.12f; // Blinks
        sleepingEyes.SetActive(!areHappy && !areOpen);
        happyEyes.SetActive(areHappy);
        openEyes.SetActive(areOpen);
    }

    // It keeps breathing at night, while the game is paused
    void Update()
    {
        float sinceStroke = Time.unscaledTime - lastStrokeTime;
        bool isAwake = sinceStroke < awakeTime;
        awake = Mathf.MoveTowards(awake, isAwake ? 1f : 0f, Time.unscaledDeltaTime * (isAwake ? 4f : 1.2f));
        lean = Mathf.Lerp(lean, 0f, 3f * Time.unscaledDeltaTime);
        purring = Mathf.MoveTowards(purring, sinceStroke < 1.2f ? 1f : 0f, Time.unscaledDeltaTime * 3f);

        AudioManager.Instance.SetLoop("Purr", sinceStroke < 1.2f);

        bool isWatching = watched != null && Time.unscaledTime < watchUntil;
        watching = Mathf.MoveTowards(watching, isWatching ? 1f : 0f, Time.unscaledDeltaTime * 2f);
        float turn = 0f;
        if (isWatching)
        {
            Vector3 direction = transform.InverseTransformDirection(watched.position - head.position);
            turn = Mathf.Clamp(Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg, -maxHeadTurn, maxHeadTurn);
        }
        headTurn = Mathf.Lerp(headTurn, turn * (1f - awake), 1f - Mathf.Exp(-4f * Time.unscaledDeltaTime));

        if (stretching > 0f) stretching += Time.unscaledDeltaTime / 1.5f;
        if (stretching >= 1f) stretching = 0f;
        float stretch = Mathf.Sin(stretching * Mathf.PI);
        stretch *= stretch;
        ShowEyes();

        ParticleSystem.EmissionModule bubbles = sleepBubbles.emission;
        bubbles.enabled = awake <= 0f && watching <= 0f && stretching <= 0f;

        // Slow breathing while asleep, a fast little tremble while purring
        float breath = Mathf.Sin(Time.unscaledTime * Mathf.Lerp(1.6f, 2.6f, awake));
        float tremble = Mathf.Sin(Time.unscaledTime * 75f) * 0.004f * purring;
        body.localScale = Vector3.Scale(bodyScale, new Vector3(1f + breath * 0.008f, 1f + breath * 0.022f + tremble - stretch * 0.1f, 1f + breath * 0.012f + stretch * 0.13f));

        float lift = Mathf.SmoothStep(0f, 1f, Mathf.Max(awake, watching * 0.8f));
        head.localPosition = headPosition + Vector3.up * (lift * 0.012f + breath * 0.0012f + stretch * 0.022f);
        head.localRotation = Quaternion.Euler(0f, headTurn, 0f) * headRotation * Quaternion.Euler(-lift * 14f - stretch * 22f, 0f, lean + lift * Mathf.Sin(Time.unscaledTime * 2.2f) * 4f);

        // The tail twitches now and then, and sways when the cat is happy
        float twitch = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Time.unscaledTime * 0.7f)), 24f) * Mathf.Sin(Time.unscaledTime * 14f) * 5f;
        float swayAngle = Mathf.Sin(Time.unscaledTime * 3.5f) * 9f * lift;
        tail.localRotation = tailRotation * Quaternion.Euler(0f, twitch + swayAngle, 0f);
    }
}
