using System.Collections;
using UnityEngine;

public class DecorationUIManager : MonoBehaviour
{
    [Header("Camera References")]
    public Camera gameplayCamera;
    public Camera shopCamera; 
    
    [Header("UI References")]
    public GameObject shopUI;
    public DecorationExtraUIManager decorationExtraUIManager;
    public RectTransform shopUIPanel;

    [Header("Animation Settings")]
    public float transitionDuration = 0.4f;
    
    [Tooltip("Where the UI hides when closed (e.g., Bottom of screen)")]
    public Vector2 offScreenBottom = new Vector2(0f, -1500f); 

    private Vector2 originalUIPosition;
    
    // Camera state variables
    private Vector3 originalCamPos;
    private Quaternion originalCamRot;
    private float originalCamFOV; // Added to store the FOV
    
    private Coroutine currentAnim;
    private GameObject customer;
    private bool isAnimating = false;
    private Coroutine lookRoutine;

    private void Start()
    {
        if (shopUIPanel != null)
            originalUIPosition = shopUIPanel.anchoredPosition;

        if (shopCamera != null)
            shopCamera.gameObject.SetActive(false);

        if (shopUI != null) shopUI.SetActive(false);
    }

    public void EnterShopMode()
    {
        if (isAnimating) return; 

        Time.timeScale = 0.01f; 
        
        if (PersistentUIController.Instance != null) PersistentUIController.Instance.HideUI();
        
        customer = GameObject.Find("Capsule(Clone)");
        if (customer != null) customer.SetActive(false);
        
        isAnimating = true;
        shopUI.SetActive(true);
        decorationExtraUIManager.Setup();

        if (CameraSwipeMover.Instance != null) 
            CameraSwipeMover.Instance.enabled = false;

        if (currentAnim != null) StopCoroutine(currentAnim);
        currentAnim = StartCoroutine(AnimateShopOpen());
    }

    // --- LOOKING AROUND ---

    public void LookAtShop()
    {
        StartLook(shopCamera.transform.rotation, shopCamera.fieldOfView);
    }

    // Turns to a spot and zooms in, so it's in the middle of the part of the screen that isn't covered by the cards
    public void LookAt(SpotMarker marker)
    {
        if (marker == null || marker.zoom <= 0f)
        {
            LookAtShop();
            return;
        }

        Vector3 angles = Quaternion.LookRotation(marker.position - shopCamera.transform.position).eulerAngles;
        float uncoveredCenter = 0.72f; // 0 = bottom, 1 = top of the screen
        float tilt = Mathf.Atan((uncoveredCenter - 0.5f) * 2f * Mathf.Tan(marker.zoom * 0.5f * Mathf.Deg2Rad)) * Mathf.Rad2Deg;
        StartLook(Quaternion.Euler(angles.x + tilt, angles.y, 0f), marker.zoom);
    }

    private void StartLook(Quaternion rotation, float fieldOfView)
    {
        if (isAnimating) return; // The shop is still opening or closing
        if (lookRoutine != null) StopCoroutine(lookRoutine);
        lookRoutine = StartCoroutine(LookRoutine(rotation, fieldOfView));
    }

    private IEnumerator LookRoutine(Quaternion rotation, float fieldOfView)
    {
        Quaternion startRotation = gameplayCamera.transform.rotation;
        float startFieldOfView = gameplayCamera.fieldOfView;

        float elapsed = 0f;
        while (elapsed < transitionDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float easeT = 1f - Mathf.Pow(1f - Mathf.Clamp01(elapsed / transitionDuration), 3f);
            gameplayCamera.transform.rotation = Quaternion.Slerp(startRotation, rotation, easeT);
            gameplayCamera.fieldOfView = Mathf.Lerp(startFieldOfView, fieldOfView, easeT);
            yield return null;
        }
        lookRoutine = null;
    }

    public void ExitShopMode()
    {
        if (isAnimating) return;
        AudioManager.Instance.Play("ButtonPop");
        if (lookRoutine != null) StopCoroutine(lookRoutine);
        lookRoutine = null;
        
        if (PersistentUIController.Instance != null) PersistentUIController.Instance.ShowUI();

        if (currentAnim != null) StopCoroutine(currentAnim);
        currentAnim = StartCoroutine(AnimateShopClose());
    }

    private IEnumerator AnimateShopOpen()
    {
        isAnimating = true;

        // Save Gameplay Camera's starting state
        originalCamPos = gameplayCamera.transform.position;
        originalCamRot = gameplayCamera.transform.rotation;
        originalCamFOV = gameplayCamera.fieldOfView; // Save FOV

        // Snap UI to the BOTTOM of the screen before animating
        shopUIPanel.anchoredPosition = offScreenBottom;

        float elapsed = 0f;
        while (elapsed < transitionDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = elapsed / transitionDuration;
            float easeT = 1f - Mathf.Pow(1f - t, 3f); 

            // Glide Camera Position, Rotation, AND FOV
            gameplayCamera.transform.position = Vector3.Lerp(originalCamPos, shopCamera.transform.position, easeT);
            gameplayCamera.transform.rotation = Quaternion.Lerp(originalCamRot, shopCamera.transform.rotation, easeT);
            gameplayCamera.fieldOfView = Mathf.Lerp(originalCamFOV, shopCamera.fieldOfView, easeT);

            // Slide UI UP from the BOTTOM
            shopUIPanel.anchoredPosition = Vector2.Lerp(offScreenBottom, originalUIPosition, easeT);

            yield return null;
        }

        // Snap to exact final values to prevent floating point errors
        gameplayCamera.transform.position = shopCamera.transform.position;
        gameplayCamera.transform.rotation = shopCamera.transform.rotation;
        gameplayCamera.fieldOfView = shopCamera.fieldOfView;
        shopUIPanel.anchoredPosition = originalUIPosition;

        isAnimating = false;
    }

    private IEnumerator AnimateShopClose()
    {
        isAnimating = true;

        Vector3 startPosition = gameplayCamera.transform.position;
        Quaternion startRotation = gameplayCamera.transform.rotation;
        float startFieldOfView = gameplayCamera.fieldOfView;

        float elapsed = 0f;
        while (elapsed < transitionDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = elapsed / transitionDuration;
            float easeT = 1f - Mathf.Pow(1f - t, 3f);

            // Glide Camera back to Gameplay state (Position, Rotation, and FOV)
            gameplayCamera.transform.position = Vector3.Lerp(startPosition, originalCamPos, easeT);
            gameplayCamera.transform.rotation = Quaternion.Lerp(startRotation, originalCamRot, easeT);
            gameplayCamera.fieldOfView = Mathf.Lerp(startFieldOfView, originalCamFOV, easeT);

            // Slide UI DOWN towards the BOTTOM
            shopUIPanel.anchoredPosition = Vector2.Lerp(originalUIPosition, offScreenBottom, easeT);

            yield return null;
        }

        // Snap FOV back to exact original value
        gameplayCamera.fieldOfView = originalCamFOV;

        if (decorationExtraUIManager != null) decorationExtraUIManager.ExitShop();
        if (customer != null) customer.SetActive(true);
        if (shopUI != null) shopUI.SetActive(false);
        
        if (CameraSwipeMover.Instance != null) 
            CameraSwipeMover.Instance.enabled = true;

        // --- THE ONLY PART THAT CHANGED IS HERE ---
        if (DayManager.Instance != null && DayManager.Instance.isBetweenDays)
        {
            // We are between days, so open the Night Hub back up!
            DayManager.Instance.ShowNightHubPanel(); 
        }
        else
        {
            // We are just checking the shop during the day, so resume time normally
            Time.timeScale = 1f; 
        }
        // ------------------------------------------

        isAnimating = false;
    }
}