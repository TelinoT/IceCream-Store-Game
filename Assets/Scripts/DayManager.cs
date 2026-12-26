using UnityEngine;
using TMPro;
using System.Collections; 

public class DayManager : MonoBehaviour
{
    public static DayManager Instance;
    
    public UpgradeUIManager upgradeManagerUI;
    
    public float transitionDuration = 2.5f;
    
    [HideInInspector] public bool isWaitingToOpen = false;
    [HideInInspector] public bool isWaitingToClose = false;
    [HideInInspector] public bool isGlidingToSign = false; // Lets the sign remember a tap made while the camera is still moving
    
    [Header("Ambient Lighting: Day")]
    public Color daySkyColor = new Color32(114, 145, 209, 255); 
    public Color dayEquatorColor = new Color32(243, 206, 187, 255);
    public Color dayGroundColor = new Color32(91, 84, 68, 255);
    
    [Header("Ambient Lighting: Night")]
    public Color nightSkyColor = new Color32(43, 45, 92, 255); 
    public Color nightEquatorColor = new Color32(96, 59, 100, 255); 
    public Color nightGroundColor = new Color32(30, 31, 54, 255);

    public bool IsMorning { get; private set; } = false; // From waking up until the sign can be flipped

    [Header("Day Settings")]
    public int currentDay = 1;
    public int baseCustomersPerDay = 5;
    public int customerVariance = 2;
    
    private int targetCustomersToday;
    private int customersServedToday;
    public int CustomersServedToday => customersServedToday;

    public GameObject dayImage;
    public GameObject nightImage;
    
    public bool isDayActive { get; private set; } = false;
    public bool isBetweenDays { get; private set; } = false; 

    [Header("Economy Tracking")]
    private int coinsAtStartOfDay;
    private int xpAtStartOfDay;

    [Header("Clock Settings")]
    public float openingHour = 9f;  
    public float closingHour = 18f; 
    public float baseClockSpeed = 0.05f; 
    public float catchUpMultiplier = 2f; 
    private float currentTimeOfDay;
    public float DayProgress => Mathf.InverseLerp(openingHour, closingHour, currentTimeOfDay); // 0 = opening, 1 = closing

    [Header("In-World UI References")]
    public TextMeshProUGUI dayText;      
    public TextMeshProUGUI progressText; 
    public TextMeshProUGUI clockText;    

    [Header("Lighting & Environment")]
    public GameObject dayLight;    
    [Tooltip("How long the day waits for the last customer to walk out")]
    public float maxGoodbyeTime = 7f;
    public GameObject nightLight;  
    public Material daySkybox;     
    public Material nightSkybox;   
    
    private float originalDayIntensity;
    private float originalNightIntensity;

    [Header("Phase 1: Summary Panel")]
    public GameObject summaryPanel;
    public RectTransform summaryPanelRect; 
    public TextMeshProUGUI summaryDayText; 
    public TextMeshProUGUI dailyEarningsText;
    public TextMeshProUGUI dailyXPText;
    public TextMeshProUGUI totalCoinsText;
    public GameObject DayTimeUI;

    [Header("Phase 2: Night Hub Panel")]
    public GameObject nightHubPanel;
    public RectTransform nightHubPanelRect;
    public DecorationUIManager shopManager;

    [Header("Camera Transition")]
    public Camera gameplayCamera;
    public Camera nightCameraTarget; 
    public Camera signCameraTarget; 
    public Transform gameplayCameraTarget;
    public float cameraTransitionDuration = 0.4f;
    public float sunriseDuration = 1.6f;

    private Vector3 originalCamPos;
    private Quaternion originalCamRot;
    private float originalCamFOV;

    private Vector2 summaryOriginalPos;
    private Vector2 nightHubOriginalPos;
    private Vector2 offScreenTop = new Vector2(0f, 1500f);
    public Vector2 offScreenRight = new Vector2(1500f, 0f); 

    void Awake()
    {
        if (Instance == null) Instance = this;
        LoadDay();
    }

    void Start()
    {
        if (summaryPanelRect != null) summaryOriginalPos = summaryPanelRect.anchoredPosition;
        if (nightHubPanelRect != null) nightHubOriginalPos = nightHubPanelRect.anchoredPosition;
        
        if (dayLight != null) originalDayIntensity = dayLight.GetComponent<Light>().intensity;
        if (nightLight != null) originalNightIntensity = nightLight.GetComponent<Light>().intensity;

        // Pass "true" because the game just started and we want the lights instantly set up!
        StartDay(true); 
    }

    void Update()
    {
        if (isDayActive) UpdateClock();
    }

    private void UpdateClock()
    {
        float progressRatio = (float)customersServedToday / targetCustomersToday;
        float idealTime = Mathf.Lerp(openingHour, closingHour, progressRatio);

        float currentSpeed = baseClockSpeed;
        if (currentTimeOfDay < idealTime)
        {
            float difference = idealTime - currentTimeOfDay;
            currentSpeed += (difference * catchUpMultiplier);
        }

        currentTimeOfDay += currentSpeed * Time.deltaTime;
        currentTimeOfDay = Mathf.Clamp(currentTimeOfDay, openingHour, closingHour);

        if (clockText != null)
        {
            int hours = Mathf.FloorToInt(currentTimeOfDay);
            int rawMinutes = Mathf.FloorToInt((currentTimeOfDay - hours) * 60f);
            int snappedMinutes = (rawMinutes / 15) * 15;
            clockText.text = string.Format("{0:00}:{1:00}", hours, snappedMinutes);
        }
    }

    // --- UPDATED: Added a bool so we can choose if the lights snap or fade ---
    public void StartDay(bool instantSetup = false)
    {
        targetCustomersToday = baseCustomersPerDay + Random.Range(-customerVariance, customerVariance + 1);
        targetCustomersToday += Mathf.RoundToInt(UpgradeManager.Instance.GetCurrentStatValueByID("more_customers")); // --- PERK: Word of Mouth ---
        targetCustomersToday += TownCalendar.Instance.ExtraCustomers;
        if (targetCustomersToday < 1) targetCustomersToday = 1; 
        
        if (TutorialManager.Instance != null && TutorialManager.Instance.TryBegin(currentDay)) targetCustomersToday = TutorialManager.Instance.customersOnFirstDay;
        
        if (DaySummary.Instance != null) DaySummary.Instance.BeginDay();
        FlavorNotebook.BeginDay();
        if (TipJar.Instance != null) TipJar.Instance.Empty();
        
        customersServedToday = 0;
        currentTimeOfDay = openingHour; 
        
        isDayActive = true;
        isBetweenDays = false;

        coinsAtStartOfDay = EconomyManager.Instance.coins;
        xpAtStartOfDay = EconomyManager.Instance.xp;

        UpdateProgressUI();
        if (dayText != null) dayText.text = "Day " + currentDay;

        if (summaryPanel != null) summaryPanel.SetActive(false);
        if (nightHubPanel != null) nightHubPanel.SetActive(false);
        
        if (instantSetup)
        {
            if (dayLight != null) 
            {
                dayLight.SetActive(true);
                dayLight.GetComponent<Light>().intensity = originalDayIntensity; 
            }
            if (nightLight != null) nightLight.SetActive(false);
            if (daySkybox != null) RenderSettings.skybox = daySkybox; 
            TownWeather.Instance.ShowToday();
            
            // --- FIX: Tell the game we are NOT waiting to open on Day 1! ---
            isWaitingToOpen = false;
            Time.timeScale = 1f;
            if (PackingUI.Instance.IsNeeded) StartCoroutine(PackAfterLoading()); // The game was closed in the evening
            else FindObjectOfType<CustomerManager>().SpawnFirstCustomer();
        }
        else
        {
            // GlideCameraToDay sets this once the camera has reached the sign
            isWaitingToOpen = false;
        }
        
        dayImage.SetActive(true);
        nightImage.SetActive(false);
    }
    
    private IEnumerator PackAfterLoading()
    {
        DayTimeUI.SetActive(false);
        yield return null; // The camera and the input set themselves up first
        CameraSwipeMover.Instance.enabled = false;
        MobileInputManager.Instance.enabled = false;
        Time.timeScale = 0f;
        yield return PackingUI.Instance.Run(gameplayCamera);
        yield return MorningOpeningSequence();
    }

    public void ConfirmShopOpened()
    {
        isWaitingToOpen = false;
        StartCoroutine(MorningOpeningSequence());
    }

    public void CustomerServed()
    {
        if (!isDayActive) return;

        customersServedToday++;
        UpdateProgressUI();

        if (customersServedToday >= targetCustomersToday)
        {
            currentTimeOfDay = closingHour;
            UpdateClock(); 
            EndShift();
        }
        else
        {
            FindObjectOfType<CustomerManager>().SpawnNextCustomer();
        }
    }

    private void UpdateProgressUI()
    {
        if (progressText != null) progressText.text = $"Orders: {customersServedToday} / {targetCustomersToday}";
    }

    public void EndShift()
    {
        isDayActive = false;
        isBetweenDays = true; 
        
        // The player may still be standing at the prep station when the last customer leaves
        if (Buttons.Instance != null) Buttons.Instance.ReturnToCounter();
        
        DayTimeUI.SetActive(false); 
        AudioManager.Instance.Play("Success"); 
        
        // The day is done and saved from here on, even if the game is closed before the sign is flipped
        currentDay++;
        SaveDay();
        TaskManager.Instance.GenerateTomorrowTasks();
        
        // Start gliding to the window!
        StartCoroutine(GlideToSignForClose());
    }

    // NEW METHOD: Called by the ShopSign when it finishes flipping to "Closed"
    public void ConfirmShopClosed()
    {
        isWaitingToClose = false;
        if (GuestManager.Instance != null) GuestManager.Instance.SendEveryoneHome();
        
        int dailyCoins = EconomyManager.Instance.coins - coinsAtStartOfDay;
        int dailyXP = EconomyManager.Instance.xp - xpAtStartOfDay;
        int totalBank = EconomyManager.Instance.coins;

        if (summaryDayText != null) summaryDayText.text = "Day " + (currentDay - 1); // EndShift already moved on to the next day
        
        if (summaryPanel != null) 
        {
            summaryPanel.SetActive(true);
            if (summaryPanelRect != null) StartCoroutine(SlidePanelIn(summaryPanelRect, offScreenTop, summaryOriginalPos));
            
            StartCoroutine(TickUpStats(dailyCoins, dailyXP, totalBank));
            if (DaySummary.Instance != null) DaySummary.Instance.Show();
        }
    }

    private IEnumerator TickUpStats(int targetCoins, int targetXP, int finalBank)
    {
        float duration = 1.0f; 
        float elapsed = 0f;
        
        int startingBank = finalBank - targetCoins;

        if (dailyEarningsText != null) dailyEarningsText.text = "+ " + Money.Text(0);
        if (dailyXPText != null) dailyXPText.text = "+ 0 XP";
        if (totalCoinsText != null) totalCoinsText.text = "Bank: " + Money.Text(startingBank);

        yield return new WaitForSecondsRealtime(0.2f);

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = elapsed / duration;
            float easeT = 1f - Mathf.Pow(1f - t, 3f); 

            int currentCoins = Mathf.RoundToInt(Mathf.Lerp(0, targetCoins, easeT));
            int currentXP = Mathf.RoundToInt(Mathf.Lerp(0, targetXP, easeT));
            int currentBank = Mathf.RoundToInt(Mathf.Lerp(startingBank, finalBank, easeT));

            if (dailyEarningsText != null) dailyEarningsText.text = "+ " + Money.Text(currentCoins);
            if (dailyXPText != null) dailyXPText.text = "+ " + currentXP + " XP";
            if (totalCoinsText != null) totalCoinsText.text = "Bank: " + Money.Text(currentBank);

            yield return null;
        }

        if (dailyEarningsText != null) dailyEarningsText.text = "+ " + Money.Text(targetCoins);
        if (dailyXPText != null) dailyXPText.text = "+ " + targetXP + " XP";
        if (totalCoinsText != null) totalCoinsText.text = "Bank: " + Money.Text(finalBank);
    }

    public void TransitionToNight()
    {
        AudioManager.Instance.Play("ButtonPop");
        
        if (summaryPanel != null) summaryPanel.SetActive(false);
        if (DaySummary.Instance != null) DaySummary.Instance.Hide();
        
        GameObject[] leftoverTexts = GameObject.FindGameObjectsWithTag("FloatingText");
        foreach (GameObject textObj in leftoverTexts)
        {
            Destroy(textObj);
        }

        StartCoroutine(FadeLightingToNight());
        StartCoroutine(GlideCameraToNight());
        ShowNightHubPanel();
    }

    private IEnumerator FadeLightingToNight()
    {
        if (ShopMood.Instance != null) ShopMood.Instance.SetEvening(true);
        if (dayLight == null || nightLight == null) yield break;

        Light dLight = dayLight.GetComponent<Light>();
        Light nLight = nightLight.GetComponent<Light>();

        dayLight.SetActive(true);
        nightLight.SetActive(true);
        nLight.intensity = 0f; 
        
        StartCoroutine(LerpAmbientLighting(daySkyColor, nightSkyColor, dayEquatorColor, nightEquatorColor, dayGroundColor, nightGroundColor));

        if (nightSkybox != null) RenderSettings.skybox = nightSkybox;
        TownWeather.Instance.EndDay();

        float elapsed = 0f;
        while (elapsed < cameraTransitionDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = elapsed / cameraTransitionDuration;
            float easeT = 1f - Mathf.Pow(1f - t, 3f);

            dLight.intensity = Mathf.Lerp(originalDayIntensity, 0f, easeT);
            nLight.intensity = Mathf.Lerp(0f, originalNightIntensity, easeT);

            yield return null;
        }

        dLight.intensity = 0f;
        nLight.intensity = originalNightIntensity;
        dayLight.SetActive(false);
        
        dayImage.SetActive(false);
        nightImage.SetActive(true);
        
        SetTimeToNight();
    }

    public void ShowNightHubPanel()
    {
        if (nightHubPanel != null) 
        {
            nightHubPanel.SetActive(true);
            if (nightHubPanelRect != null) StartCoroutine(SlidePanelIn(nightHubPanelRect, offScreenRight, nightHubOriginalPos));
        }
    }

    public void OpenShopFromNightHub()
    {
        AudioManager.Instance.Play("ButtonPop");
        if (nightHubPanel != null) nightHubPanel.SetActive(false);
        if (shopManager != null) shopManager.EnterShopMode();
    }

    public void CloseNightHubPanel()
    {
        if (nightHubPanel != null) nightHubPanel.SetActive(false);
    }
    
    public void OpenUpgradesFromNightHub()
    {
        AudioManager.Instance.Play("ButtonPop");
        if (nightHubPanel != null) nightHubPanel.SetActive(false);
        if (upgradeManagerUI != null) upgradeManagerUI.OpenUpgradesMenu();
    }

    private IEnumerator GlideCameraToNight()
    {
        if (gameplayCamera == null || nightCameraTarget == null) yield break;

        if (CameraSwipeMover.Instance != null) 
            CameraSwipeMover.Instance.enabled = false;

        // --- FIX: Start from CURRENT position (at the sign), NOT originalCamPos! ---
        Vector3 startPos = gameplayCamera.transform.position;
        Quaternion startRot = gameplayCamera.transform.rotation;
        float startFOV = gameplayCamera.fieldOfView;

        float elapsed = 0f;
        while (elapsed < cameraTransitionDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = elapsed / cameraTransitionDuration;
            float easeT = 1f - Mathf.Pow(1f - t, 3f); 

            gameplayCamera.transform.position = Vector3.Lerp(startPos, nightCameraTarget.transform.position, easeT);
            gameplayCamera.transform.rotation = Quaternion.Lerp(startRot, nightCameraTarget.transform.rotation, easeT);
            gameplayCamera.fieldOfView = Mathf.Lerp(startFOV, nightCameraTarget.fieldOfView, easeT);

            yield return null;
        }

        gameplayCamera.transform.position = nightCameraTarget.transform.position;
        gameplayCamera.transform.rotation = nightCameraTarget.transform.rotation;
        gameplayCamera.fieldOfView = nightCameraTarget.fieldOfView;
    }

    private IEnumerator SlidePanelIn(RectTransform targetRect, Vector2 startPos, Vector2 finalPos)
    {
        targetRect.localScale = Vector3.one;
        targetRect.anchoredPosition = startPos; 
        
        float elapsed = 0f;
        float duration = 0.4f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = elapsed / duration;
            float easeT = 1f - Mathf.Pow(1f - t, 3f); 
            
            targetRect.anchoredPosition = Vector2.Lerp(startPos, finalPos, easeT);
            yield return null;
        }
        
        targetRect.anchoredPosition = finalPos;
    }

    // --- UPDATED: Completely revamped StartNextDay ---
    public void StartNextDay()
    {
        AudioManager.Instance.Play("ButtonPop");
        
        if (nightHubPanel != null) nightHubPanel.SetActive(false);

        IceCreamStack.Instance.ResetStack(); 
        
        TaskManager.Instance.RolloverToNewDay();
        
        // Start the day immediately, but pass FALSE so it doesn't instantly snap the lights!
        StartDay(false); 

        // Trigger the beautiful morning sunrise transitions!
        StartCoroutine(FadeLightingToDay());
        StartCoroutine(GlideCameraToDay());
        
        if (VIPManager.Instance != null) VIPManager.Instance.ResetDailyVIPLimit();
    }

    // --- NEW: Sunrise Lighting Coroutine ---
    private IEnumerator FadeLightingToDay()
    {
        if (ShopMood.Instance != null) ShopMood.Instance.SetEvening(false);
        if (dayLight == null || nightLight == null) yield break;

        // The lamps are switched on before the sun comes up
        if (ShopMood.Instance != null) yield return new WaitForSecondsRealtime(ShopMood.Instance.sunriseDelay);

        Light dLight = dayLight.GetComponent<Light>();
        Light nLight = nightLight.GetComponent<Light>();

        dayLight.SetActive(true);
        nightLight.SetActive(true);
        dLight.intensity = 0f; 
        
        StartCoroutine(LerpAmbientLighting(nightSkyColor, daySkyColor, nightEquatorColor, dayEquatorColor, nightGroundColor, dayGroundColor));

        // Swap to the beautiful morning skybox immediately
        if (daySkybox != null) RenderSettings.skybox = daySkybox;
        TownWeather.Instance.ShowToday();

        float elapsed = 0f;
        while (elapsed < sunriseDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = elapsed / sunriseDuration;
            float easeT = 1f - Mathf.Pow(1f - t, 3f);

            // Moon goes down, Sun comes up!
            dLight.intensity = Mathf.Lerp(0f, originalDayIntensity, easeT);
            nLight.intensity = Mathf.Lerp(originalNightIntensity, 0f, easeT);

            yield return null;
        }

        dLight.intensity = originalDayIntensity;
        nLight.intensity = 0f;
        nightLight.SetActive(false);
        
        dayImage.SetActive(true);
        nightImage.SetActive(false);
    }

    // --- NEW: Glide Camera Back Coroutine ---
    private IEnumerator GlideCameraToDay()
    {
        if (gameplayCamera == null || signCameraTarget == null) yield break;
        
        isGlidingToSign = true;
        
        if (CameraSwipeMover.Instance != null) 
            CameraSwipeMover.Instance.enabled = false;
        if (MobileInputManager.Instance != null) 
            MobileInputManager.Instance.enabled = false;

        IsMorning = true;
        bool hasToPack = PackingUI.Instance.IsNeeded;
        if (hasToPack) isGlidingToSign = false; // Taps are for the counter now
        if (ShopMood.Instance != null) yield return ShopMood.Instance.Morning(gameplayCamera.transform, gameplayCameraTarget);

        if (hasToPack)
        {
            yield return PackingUI.Instance.Run(gameplayCamera);
            isGlidingToSign = true;
        }

        // Start from CURRENT position (in the Night Hub)
        Vector3 startPos = gameplayCamera.transform.position;
        Quaternion startRot = gameplayCamera.transform.rotation;
        float startFOV = gameplayCamera.fieldOfView;

        float elapsed = 0f;
        while (elapsed < cameraTransitionDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = elapsed / cameraTransitionDuration;
            float easeT = 1f - Mathf.Pow(1f - t, 3f); 

            gameplayCamera.transform.position = Vector3.Lerp(startPos, signCameraTarget.transform.position, easeT);
            gameplayCamera.transform.rotation = Quaternion.Lerp(startRot, signCameraTarget.transform.rotation, easeT);
            gameplayCamera.fieldOfView = Mathf.Lerp(startFOV, signCameraTarget.fieldOfView, easeT);

            yield return null;
        }

        gameplayCamera.transform.position = signCameraTarget.transform.position;
        gameplayCamera.transform.rotation = signCameraTarget.transform.rotation;
        gameplayCamera.fieldOfView = signCameraTarget.fieldOfView;
        
        isGlidingToSign = false;
        isWaitingToOpen = true; 
        IsMorning = false;
    }

    private void SaveDay()
    {
        PlayerPrefs.SetInt("CurrentDay", currentDay);
        PlayerPrefs.Save();
    }

    private void LoadDay()
    {
        currentDay = PlayerPrefs.GetInt("CurrentDay", 1);
    }

    public void SetTimeToNight()
    {
        clockText.text = "20:00";
    }
    
    private IEnumerator LerpAmbientLighting(Color startSky, Color endSky, Color startEq, Color endEq, Color startGnd, Color endGnd)
    {
        Debug.Log("starting the lerp");
        float elapsed = 0f;

        while (elapsed < transitionDuration)
        {
            // --- FIX: Use unscaledDeltaTime so it runs even if Time.timeScale is 0 ---
            elapsed += Time.unscaledDeltaTime;
            
            // Calculate what percentage of the transition is complete (0.0 to 1.0)
            float t = elapsed / transitionDuration; 

            // Lerp all three colors simultaneously
            RenderSettings.ambientSkyColor = Color.Lerp(startSky, endSky, t);
            RenderSettings.ambientEquatorColor = Color.Lerp(startEq, endEq, t);
            RenderSettings.ambientGroundColor = Color.Lerp(startGnd, endGnd, t);

            // Wait until the next frame before continuing the loop
            yield return null; 
        }

        // Lock in the exact final colors just in case the math slightly overshoots
        RenderSettings.ambientSkyColor = endSky;
        RenderSettings.ambientEquatorColor = endEq;
        RenderSettings.ambientGroundColor = endGnd;
        Debug.Log("ending the lerp");
    }
    
    private IEnumerator MorningOpeningSequence()
    {
        Vector3 startPos = gameplayCamera.transform.position;
        Quaternion startRot = gameplayCamera.transform.rotation;
        float startFOV = gameplayCamera.fieldOfView;

        // Use the explicit gameplay target if assigned, otherwise fall back to originalCamPos
        Vector3 targetPos = gameplayCameraTarget != null ? gameplayCameraTarget.position : originalCamPos;
        Quaternion targetRot = gameplayCameraTarget != null ? gameplayCameraTarget.rotation : originalCamRot;
        float targetFOV = gameplayCameraTarget != null ? (gameplayCameraTarget.GetComponent<Camera>() != null ? gameplayCameraTarget.GetComponent<Camera>().fieldOfView : originalCamFOV) : originalCamFOV;

        float elapsed = 0f;
        while (elapsed < cameraTransitionDuration + 1f)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = elapsed / cameraTransitionDuration;
            float easeT = 1f - Mathf.Pow(1f - t, 3f); 

            // Glide precisely back to the counter position
            gameplayCamera.transform.position = Vector3.Lerp(startPos, targetPos, easeT);
            gameplayCamera.transform.rotation = Quaternion.Lerp(startRot, targetRot, easeT);
            gameplayCamera.fieldOfView = Mathf.Lerp(startFOV, targetFOV, easeT);

            yield return null;
        }
        
        gameplayCamera.transform.position = targetPos;
        gameplayCamera.transform.rotation = targetRot;
        gameplayCamera.fieldOfView = targetFOV;

        if (CameraSwipeMover.Instance != null) 
            CameraSwipeMover.Instance.enabled = true;
        
        if (CameraSwipeMover.Instance != null) 
            CameraSwipeMover.Instance.enabled = true;
        if (MobileInputManager.Instance != null) 
            MobileInputManager.Instance.enabled = true;

        DayTimeUI.SetActive(true); // Hidden while looking at the sign

        Time.timeScale = 1f;
        yield return new WaitForSeconds(1f); // 1-second breather before rush!

        FindObjectOfType<CustomerManager>().SpawnFirstCustomer();
    }
    
    private IEnumerator GlideToSignForClose()
    {
        if (gameplayCamera == null || signCameraTarget == null) yield break;
        
        if (CameraSwipeMover.Instance != null) 
            CameraSwipeMover.Instance.enabled = false;
        if (MobileInputManager.Instance != null) 
            MobileInputManager.Instance.enabled = false;

        isGlidingToSign = true;

        // The last customer says goodbye first, a tap skips the wait
        yield return null;
        for (float t = 0f; t < maxGoodbyeTime && GuestManager.Instance != null && GuestManager.Instance.IsAnyoneWalking; t += Time.unscaledDeltaTime)
        {
            if (t > 0.5f && Input.GetMouseButtonDown(0)) break;
            yield return null;
        }
        Time.timeScale = 0f;

        // Start from wherever the camera currently is
        Vector3 startPos = gameplayCamera.transform.position;
        Quaternion startRot = gameplayCamera.transform.rotation;
        float startFOV = gameplayCamera.fieldOfView;

        if (CameraSwipeMover.Instance != null) 
            CameraSwipeMover.Instance.enabled = false;

        float elapsed = 0f;
        while (elapsed < cameraTransitionDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = elapsed / cameraTransitionDuration;
            float easeT = 1f - Mathf.Pow(1f - t, 3f); 

            gameplayCamera.transform.position = Vector3.Lerp(startPos, signCameraTarget.transform.position, easeT);
            gameplayCamera.transform.rotation = Quaternion.Lerp(startRot, signCameraTarget.transform.rotation, easeT);
            gameplayCamera.fieldOfView = Mathf.Lerp(startFOV, signCameraTarget.fieldOfView, easeT);

            yield return null;
        }

        gameplayCamera.transform.position = signCameraTarget.transform.position;
        gameplayCamera.transform.rotation = signCameraTarget.transform.rotation;
        gameplayCamera.fieldOfView = signCameraTarget.fieldOfView;

        isGlidingToSign = false;
        isWaitingToClose = true;
    }
}