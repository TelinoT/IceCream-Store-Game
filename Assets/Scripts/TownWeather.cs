using UnityEngine;

// What the player sees and hears of the day in town: rain behind the windows, a different light and flags for big events
public class TownWeather : MonoBehaviour
{
    public static TownWeather Instance;

    public ParticleSystem rain;
    [Tooltip("Hangs in the shop on festival days")]
    public GameObject bunting;
    [Tooltip("The decoration that looks the same, so there are never two of them")]
    public GameObject boughtBunting;
    public Color rainySky = new Color(0.36f, 0.39f, 0.45f, 0.5f);

    public Color SunTint { get; private set; } = Color.white;

    private Material rainySkybox;

    void Awake()
    {
        Instance = this;
        bunting.SetActive(false);
    }

    void OnDisable()
    {
        if (AudioManager.Instance != null) AudioManager.Instance.SetLoop("Rain", false);
    }

    void OnDestroy()
    {
        if (rainySkybox != null) Destroy(rainySkybox);
    }

    // Called in the morning, after the sky has been set
    public void ShowToday()
    {
        TownCalendar town = TownCalendar.Instance;
        bool isOn = town.IsOn;
        bool isRaining = isOn && town.Weather.isRaining;
        SunTint = isOn ? town.Weather.sunTint : Color.white;
        bunting.SetActive(isOn && town.Event != null && town.Event.hasBunting && !boughtBunting.activeInHierarchy);

        AudioManager.Instance.SetLoop("Rain", isRaining, 0.5f);
        if (!isRaining)
        {
            rain.Stop();
            return;
        }

        rain.Play();
        if (rainySkybox == null) rainySkybox = new Material(RenderSettings.skybox);
        rainySkybox.SetColor("_Tint", rainySky);
        RenderSettings.skybox = rainySkybox;
    }

    public void EndDay()
    {
        SunTint = Color.white;
        rain.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        AudioManager.Instance.SetLoop("Rain", false, 0.5f);
        bunting.SetActive(false);
    }
}
