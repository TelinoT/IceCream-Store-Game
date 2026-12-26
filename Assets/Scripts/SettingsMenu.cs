using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI; // Required for handling Sliders

public class SettingsMenu : MonoBehaviour
{
    [Header("UI References")]
    public Slider sensitivitySlider;
    public Slider soundSlider;
    public Slider musicSlider;

    [Header("Switches")]
    public SettingSwitch soundSwitch;
    public SettingSwitch typingSwitch;
    public SettingSwitch vibrationSwitch;

    [Header("Wipe Save")]
    public Button wipeButton;
    public GameObject wipeQuestion; // Covers the whole menu until the player answers
    public Transform wipePaper;
    public Button wipeYesButton;
    public Button wipeNoButton;
    [Tooltip("Hides the shop while the new game starts")]
    public CanvasGroup wipeCover;

    // Keys for saving data
    private const string SensitivityKey = "CamSensitivity";
    private const float DefaultSensitivity = 0.2f;

    private float lastSample;

    void Start()
    {
        // 1. Load the saved value (or use default if first time playing)
        float savedValue = PlayerPrefs.GetFloat(SensitivityKey, DefaultSensitivity);

        // 2. Update the Slider UI to match
        if (sensitivitySlider != null)
        {
            sensitivitySlider.value = savedValue;
            
            // Add a listener so the code runs every time the slider moves
            sensitivitySlider.onValueChanged.AddListener(OnSensitivityChanged);
        }

        // 3. Apply the value to the Camera immediately
        ApplySensitivity(savedValue);

        // The audio manager loads and saves its own volumes
        soundSlider.value = AudioManager.Instance.SoundVolume;
        soundSlider.onValueChanged.AddListener(OnSoundChanged);
        musicSlider.value = AudioManager.Instance.MusicVolume;
        musicSlider.onValueChanged.AddListener(value => AudioManager.Instance.MusicVolume = value);

        soundSwitch.Setup(AudioManager.Instance.IsOn, isOn => AudioManager.Instance.IsOn = isOn);
        typingSwitch.Setup(DialogueTypewriter.IsOn, isOn => DialogueTypewriter.IsOn = isOn);
        vibrationSwitch.Setup(Haptics.IsOn, isOn => Haptics.IsOn = isOn);

        wipeButton.onClick.AddListener(AskToWipe);
        wipeNoButton.onClick.AddListener(() => wipeQuestion.SetActive(false));
        wipeYesButton.onClick.AddListener(() => StartCoroutine(WipeSave()));
    }

    private void AskToWipe()
    {
        wipeQuestion.SetActive(true);
        StartCoroutine(PanelMotion.Pop(wipePaper));
    }

    private IEnumerator WipeSave()
    {
        wipeCover.gameObject.SetActive(true); // Also blocks every further tap
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.4f)
        {
            wipeCover.alpha = 1f - Mathf.Pow(1f - t, 3f);
            yield return null;
        }
        wipeCover.alpha = 1f;
        yield return null;

        // Some things save when they are turned off, so everything has to be off before the save is deleted
        foreach (GameObject obj in gameObject.scene.GetRootGameObjects())
            if (obj != transform.root.gameObject) obj.SetActive(false);

        float sensitivity = PlayerPrefs.GetFloat(SensitivityKey, DefaultSensitivity);
        float sound = AudioManager.Instance.SoundVolume, music = AudioManager.Instance.MusicVolume;
        bool isSoundOn = AudioManager.Instance.IsOn, isTypingOn = DialogueTypewriter.IsOn, isVibrationOn = Haptics.IsOn;
        PlayerPrefs.DeleteAll();
        PlayerPrefs.SetFloat(SensitivityKey, sensitivity);
        AudioManager.Instance.SoundVolume = sound; // Saves itself
        AudioManager.Instance.MusicVolume = music;
        AudioManager.Instance.IsOn = isSoundOn;
        DialogueTypewriter.IsOn = isTypingOn;
        Haptics.IsOn = isVibrationOn;

        FlavorNotebook.Forget();
        CustomerOrder.ForgetStreak();
        Destroy(AudioManager.Instance.gameObject); // The new shop brings its own
        Time.timeScale = 1f;
        SceneManager.LoadScene(gameObject.scene.buildIndex);
    }

    // Called automatically when Slider moves
    public void OnSensitivityChanged(float newValue)
    {
        ApplySensitivity(newValue);
        
        // Save immediately
        PlayerPrefs.SetFloat(SensitivityKey, newValue);
        PlayerPrefs.Save();
    }

    // Lets the player hear how loud it is now
    private void OnSoundChanged(float newValue)
    {
        AudioManager.Instance.SoundVolume = newValue;
        if (Time.unscaledTime - lastSample < 0.15f) return;
        lastSample = Time.unscaledTime;
        AudioManager.Instance.Play("ButtonPop");
    }

    void ApplySensitivity(float value)
    {
        if (CameraSwipeMover.Instance != null)
        {
            CameraSwipeMover.Instance.SetSensitivityFactor(value);
        }
    }
}
