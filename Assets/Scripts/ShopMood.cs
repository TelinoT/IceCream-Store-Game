using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

// The mood of the shop: golden sun in the afternoon, warm lamps in the evening, the sounds of the street and the music
public class ShopMood : MonoBehaviour
{
    public static ShopMood Instance;

    [Header("Sun")]
    public Light sun;
    public Color daySun = new Color(1f, 0.894f, 0.71f);
    public Color lateSun = new Color(1f, 0.74f, 0.48f);
    public Renderer[] sunbeams;
    public ParticleSystem dust;

    [Header("Lamps")]
    [Tooltip("The glowing parts of the ceiling lamps, they are switched on one after the other")]
    public Renderer[] ceilingLamps;
    [Tooltip("Only shine in the evening")]
    public Light[] eveningLights;
    [Tooltip("Colors that are only used in the evening")]
    public Volume eveningColors;
    public Color lampsOff = new Color(0.32f, 0.3f, 0.34f);

    [Header("Morning")]
    public float morningLength = 3.2f;
    [Tooltip("How long it stays dark in the morning")]
    public float sunriseDelay = 1.3f;

    private float evening = 0f; // 0 = day, 1 = evening
    private bool isEvening = false;
    private float morningGlow = 0f; // The lamps shine until the sun is up
    private bool isMorning = false;
    private float[] lampLevels;
    private bool[] lampsAreOn;
    private float[] eveningBrightness;
    private Color beamColor;
    private MaterialPropertyBlock block;
    private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

    void Awake()
    {
        Instance = this;
        block = new MaterialPropertyBlock();
        
        lampLevels = new float[ceilingLamps.Length];
        lampsAreOn = new bool[ceilingLamps.Length];
        for (int i = 0; i < lampLevels.Length; i++)
        {
            lampLevels[i] = 1f;
            lampsAreOn[i] = true;
        }

        eveningBrightness = new float[eveningLights.Length];
        for (int i = 0; i < eveningLights.Length; i++) eveningBrightness[i] = eveningLights[i].intensity;
        
        if (sunbeams.Length > 0) beamColor = sunbeams[0].sharedMaterial.GetColor(BaseColor);
        ShowLights();
    }

    void Start()
    {
        PlaySounds();
    }

    void OnDisable()
    {
        if (AudioManager.Instance == null) return;
        AudioManager.Instance.SetLoop("Street", false);
        AudioManager.Instance.SetLoop("Crickets", false);
    }

    public void SetEvening(bool isOn)
    {
        isEvening = isOn;
        PlaySounds();
    }

    private void PlaySounds()
    {
        AudioManager.Instance.SetLoop("Street", !isEvening, 0.25f);
        AudioManager.Instance.SetLoop("Crickets", isEvening, 0.25f);
        AudioManager.Instance.PlayMusic(isEvening ? "EveningMusic" : "BackgroundMusic");
    }

    // The shop wakes up: the lamps go on one after the other and the cat stretches. A tap skips it.
    public IEnumerator Morning(Transform cam, Transform view)
    {
        Vector3 startPosition = cam.position;
        Quaternion startRotation = cam.rotation;
        for (int i = 0; i < lampsAreOn.Length; i++) lampsAreOn[i] = false;
        isMorning = true;

        int lampsSwitched = 0;
        bool hasStretched = false;
        for (float t = 0f; t < morningLength; t += Time.unscaledDeltaTime)
        {
            float easeT = 1f - Mathf.Pow(1f - Mathf.Clamp01(t / 0.9f), 3f);
            cam.SetPositionAndRotation(Vector3.Lerp(startPosition, view.position, easeT), Quaternion.Slerp(startRotation, view.rotation, easeT));

            if (lampsSwitched < lampsAreOn.Length && t > 0.7f + lampsSwitched * 0.35f) SwitchLamp(lampsSwitched++);
            if (!hasStretched && t > 1.4f)
            {
                hasStretched = true;
                ShopCat.Instance.Stretch();
            }
            
            if (t > 0.3f && Input.GetMouseButtonDown(0)) break;
            yield return null;
        }
        while (lampsSwitched < lampsAreOn.Length) SwitchLamp(lampsSwitched++);
        isMorning = false;
    }

    private void SwitchLamp(int index)
    {
        lampsAreOn[index] = true;
        AudioManager.Instance.Play("LampClick");
        Haptics.Tick();
    }

    void Update()
    {
        evening = Mathf.MoveTowards(evening, isEvening ? 1f : 0f, Time.unscaledDeltaTime / 1.2f);
        for (int i = 0; i < lampLevels.Length; i++)
        {
            lampLevels[i] = Mathf.MoveTowards(lampLevels[i], lampsAreOn[i] ? 1f : 0f, Time.unscaledDeltaTime * 7f);
        }
        morningGlow = Mathf.MoveTowards(morningGlow, isMorning ? 1f : 0f, Time.unscaledDeltaTime * (isMorning ? 10f : 0.7f));
        ShowLights();
    }

    private void ShowLights()
    {
        for (int i = 0; i < ceilingLamps.Length; i++)
        {
            block.SetColor(BaseColor, Color.Lerp(lampsOff, Color.white, lampLevels[i]));
            ceilingLamps[i].SetPropertyBlock(block);
        }

        float easeT = Mathf.SmoothStep(0f, 1f, evening);
        for (int i = 0; i < eveningLights.Length; i++)
        {
            float morning = morningGlow * lampLevels[Mathf.Min(i, lampLevels.Length - 1)];
            eveningLights[i].intensity = eveningBrightness[i] * Mathf.Max(easeT, morning);
            eveningLights[i].enabled = eveningLights[i].intensity > 0f;
        }
        eveningColors.weight = easeT;

        // The sun turns golden in the second half of the day
        float late = DayManager.Instance != null ? Mathf.SmoothStep(0f, 1f, (DayManager.Instance.DayProgress - 0.45f) / 0.5f) : 0f;
        Color weather = TownWeather.Instance != null ? TownWeather.Instance.SunTint : Color.white;
        sun.color = Color.Lerp(daySun, lateSun, late) * weather;

        block.SetColor(BaseColor, beamColor * Color.Lerp(Color.white, new Color(1.15f, 0.8f, 0.5f), late) * (1f - easeT) * Mathf.Clamp01(weather.r * 2f - 1f));
        foreach (Renderer beam in sunbeams)
        {
            beam.SetPropertyBlock(block);
            beam.enabled = easeT < 1f;
        }

        ParticleSystem.EmissionModule emission = dust.emission;
        emission.enabled = !isEvening;
    }
}
