using UnityEngine;
using System.Collections;

public class SyrupManager : MonoBehaviour
{
    public static SyrupManager Instance;

    [Header("Camera & UI")]
    public Camera mainCam;
    public Camera topDownCamTarget; 
    public GameObject syrupUIPanel; // Assign a UI panel containing your "Done" button
    [Tooltip("The other buttons make room for the Done button")]
    public GameObject[] hiddenWhileDrawing;
    public float transitionDuration = 0.4f;
    [Tooltip("How far the camera stays above the highest scoop. Any closer and it would look inside of it.")]
    public float cameraDistance = 0.45f;

    [Header("Syrup Settings")]
    public GameObject syrupTrailPrefab; // A prefab with just a TrailRenderer component on it
    public LayerMask iceCreamLayer;     // The layer your ice cream colliders are on
    public float minDistanceBetweenPoints = 0.05f;
    [Tooltip("A bigger jump than this (e.g. from one scoop down to the next) starts a new line instead of a bridge through the air.")]
    public float maxGap = 0.02f;

    private bool isSyrupModeActive = false;
    public bool IsActive => isSyrupModeActive;
    public bool HasDrawn { get; private set; } = false;
    private SyrupLine currentLine;
    private Vector3 lastDrawPoint;
    
    // Finger positions of the current stroke
    private const float ScreenStep = 0.004f;    // How densely the ice cream is checked along the stroke (part of the screen height)
    private const float FingerJitter = 0.005f;  // Smaller finger movements are ignored
    private Vector2 lastFinger;
    private Vector2 lastDrawn;
    private bool isDrawing = false;
    private Vector3 cameraPosition;
    private float lastPointTime = -1f;
    private int pointsUntilTick = 0;

    // Camera Memory
    private Vector3 originalCamPos;
    private Quaternion originalCamRot;
    private float originalCamFOV;

    // State Memory
    private GameObject heldSyrupBottle;
    private IceCreamIngredient currentIngredient;
    
    public float surfaceOffset = 0.025f;

    void Awake()
    {
        Instance = this;
        if (syrupUIPanel != null) syrupUIPanel.SetActive(false);
    }

    public void EnterSyrupMode(GameObject bottleObj, IceCreamIngredient ingredient)
    {
        isSyrupModeActive = true;
        HasDrawn = false;
        heldSyrupBottle = bottleObj;
        currentIngredient = ingredient;
        IceCreamStack.Instance.Settle();

        // --- FIX: Hide the dragged bottle instantly! ---
        if (heldSyrupBottle != null) heldSyrupBottle.SetActive(false);

        // 1. Lock regular inputs & dragging
        MobileInputManager.Instance.enabled = false;
        CameraSwipeMover.Instance.currentInput = -1;

        // 2. Pause Customer Patience and hide the slider
        if (Buttons.Instance != null && Buttons.Instance.currentCustomer != null)
        {
            Buttons.Instance.currentCustomer.isTimerPaused = true;
        }
        if (PatienceUIManager.Instance != null)
        {
            PatienceUIManager.Instance.HideSlider();
        }

        // 3. Move Camera
        StartCoroutine(TransitionToTopDown());
    }

    private IEnumerator TransitionToTopDown()
    {
        originalCamPos = mainCam.transform.position;
        originalCamRot = mainCam.transform.rotation;
        originalCamFOV = mainCam.fieldOfView;

        cameraPosition = topDownCamTarget.transform.position;
        cameraPosition.y = GetIceCreamTop() + cameraDistance;

        float elapsed = 0f;
        while (elapsed < transitionDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = elapsed / transitionDuration;
            float easeT = 1f - Mathf.Pow(1f - t, 3f);

            mainCam.transform.position = Vector3.Lerp(originalCamPos, cameraPosition, easeT);
            mainCam.transform.rotation = Quaternion.Lerp(originalCamRot, topDownCamTarget.transform.rotation, easeT);
            mainCam.fieldOfView = Mathf.Lerp(originalCamFOV, topDownCamTarget.fieldOfView, easeT);
            yield return null;
        }

        // Lock exactly to the target
        mainCam.transform.position = cameraPosition;
        mainCam.transform.rotation = topDownCamTarget.transform.rotation;
        mainCam.fieldOfView = topDownCamTarget.fieldOfView;

        syrupUIPanel.SetActive(true);
        foreach (GameObject button in hiddenWhileDrawing) button.SetActive(false);

        // Hide the held bottle so it doesn't block our top-down view
        if (heldSyrupBottle != null) heldSyrupBottle.SetActive(false);
    }

    void Update()
    {
        // The sound stops as soon as the finger rests or leaves the ice cream
        AudioManager.Instance.SetLoop("Caramel", Time.time - lastPointTime < 0.1f);
        
        if (!isSyrupModeActive || !syrupUIPanel.activeSelf) return;

        if (Input.GetMouseButtonDown(0)) StartDrawing(Input.mousePosition);
        else if (Input.GetMouseButton(0)) DrawTo(Input.mousePosition);
        else if (Input.GetMouseButtonUp(0)) StopDrawing();
    }

    private float GetIceCreamTop()
    {
        float top = IceCreamStack.Instance.visualParent.position.y;
        foreach (Collider part in IceCreamStack.Instance.visualParent.GetComponentsInChildren<Collider>())
        {
            top = Mathf.Max(top, part.bounds.max.y);
        }
        return top;
    }

    private void StartDrawing(Vector2 finger)
    {
        isDrawing = true;
        currentLine = null;
        lastFinger = finger;
        lastDrawn = finger;
        AddPoint(finger);
    }

    // The finger's position only arrives once per frame, so a fast stroke is just a few points far apart.
    // This draws a round curve through them and follows the ice cream's surface all the way.
    private void DrawTo(Vector2 finger)
    {
        if (!isDrawing || (finger - lastFinger).magnitude < Screen.height * FingerJitter) return;

        Vector2 middle = (lastFinger + finger) * 0.5f;
        DrawCurve(lastDrawn, lastFinger, middle);
        lastDrawn = middle;
        lastFinger = finger;
    }

    private void StopDrawing()
    {
        if (!isDrawing) return;

        DrawCurve(lastDrawn, lastFinger, lastFinger);
        isDrawing = false;
        currentLine = null;
    }

    private void DrawCurve(Vector2 from, Vector2 bend, Vector2 to)
    {
        float length = (bend - from).magnitude + (to - bend).magnitude;
        int steps = Mathf.CeilToInt(length / (Screen.height * ScreenStep));
        for (int i = 1; i <= steps; i++)
        {
            float t = i / (float)steps;
            AddPoint(Vector2.Lerp(Vector2.Lerp(from, bend, t), Vector2.Lerp(bend, to, t), t));
        }
    }

    private void AddPoint(Vector2 screenPoint)
    {
        Ray ray = mainCam.ScreenPointToRay(screenPoint);
        if (!Physics.Raycast(ray, out RaycastHit hit, 100f, iceCreamLayer))
        {
            currentLine = null; // Next to the ice cream, the line goes on as soon as the finger is back on it
            return;
        }

        float distance = Vector3.Distance(hit.point, lastDrawPoint);
        if (currentLine == null || distance > maxGap)
        {
            GameObject trailObj = Instantiate(syrupTrailPrefab, IceCreamStack.Instance.visualParent);
            trailObj.transform.localPosition = Vector3.zero;
            trailObj.transform.localRotation = Quaternion.identity;
            currentLine = trailObj.GetComponent<SyrupLine>();
            HasDrawn = true;

            // Two points at the start, so a single tap leaves a drop
            AppendPoint(hit.point - mainCam.transform.up * 0.0005f, hit.normal);
        }
        else if (distance < minDistanceBetweenPoints) return;

        AppendPoint(hit.point, hit.normal);
        lastDrawPoint = hit.point;
    }

    private void AppendPoint(Vector3 surfacePoint, Vector3 normal)
    {
        // Push the point outward along the surface, so the line lies on top of the ice cream
        Vector3 drawPos = surfacePoint + normal * surfaceOffset;
        currentLine.AddPoint(drawPos, normal);
        
        lastPointTime = Time.time;
        if (--pointsUntilTick <= 0)
        {
            Haptics.Tick();
            pointsUntilTick = 12;
        }
    }

    // --- CALL THIS FROM YOUR UI "DONE" BUTTON ---
    public void FinishSyrupPhase()
    {
        StopDrawing();
        syrupUIPanel.SetActive(false);
        foreach (GameObject button in hiddenWhileDrawing) button.SetActive(true);
        isSyrupModeActive = false;
        lastPointTime = -1f;
        Haptics.Light();

        // Log the syrup in the recipe checker
        IceCreamStack.Instance.AddIngredient(currentIngredient, heldSyrupBottle);
        
        // (Optional: We leave the hidden bottle object alive in the list so the stack knows it's there, 
        // but it stays invisible. Only the trails are seen.)

        StartCoroutine(TransitionBack());
    }

    private IEnumerator TransitionBack()
    {
        float elapsed = 0f;
        Vector3 startPos = mainCam.transform.position;
        Quaternion startRot = mainCam.transform.rotation;
        float startFOV = mainCam.fieldOfView;

        while (elapsed < transitionDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = elapsed / transitionDuration;
            float easeT = 1f - Mathf.Pow(1f - t, 3f);

            mainCam.transform.position = Vector3.Lerp(startPos, originalCamPos, easeT);
            mainCam.transform.rotation = Quaternion.Lerp(startRot, originalCamRot, easeT);
            mainCam.fieldOfView = Mathf.Lerp(startFOV, originalCamFOV, easeT);
            yield return null;
        }

        // Restore Camera
        mainCam.transform.position = originalCamPos;
        mainCam.transform.rotation = originalCamRot;
        mainCam.fieldOfView = originalCamFOV;

        // Restore Inputs
        MobileInputManager.Instance.enabled = true;
        CameraSwipeMover.Instance.currentInput = -1; // We are still at the prep station, where swiping is flipped

        // Unpause Patience
        if (Buttons.Instance != null && Buttons.Instance.currentCustomer != null)
        {
            Buttons.Instance.currentCustomer.isTimerPaused = false;
            
            // Slide the patience UI back in!
            if (PatienceUIManager.Instance != null && Buttons.Instance.currentCustomer.IsTimerActive)
            {
                PatienceUIManager.Instance.ShowSlider(Buttons.Instance.currentCustomer.maxPatience);
            }
        }
    }
}