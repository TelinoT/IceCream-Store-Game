using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class IngredientDispenser : MonoBehaviour
{
    [Header("Base Settings")]
    public IceCreamIngredient ingredient;
    public GameObject draggableBasePrefab;
    public bool isCookie;
    public bool hideWhileDragging = false; 
    
    [Header("Visuals")]
    public GameObject visualModel; // Used for hiding during drag AND sinking when empty

    [Header("Depletion Settings")]
    public bool usesDepletion = false; // Check this ONLY for Ice Cream Flavors!
    public int maxScoops = 8;
    public float emptyYOffset = -0.4f; // How far down (in local space) it sinks
    public float refillDuration = 2.0f;
    public float sinkDuration = 0.25f;
    public float depletionCurve = 0.7f;

    [Header("Refill UI")]
    public GameObject refillCanvas;
    public GameObject refillButton;
    public GameObject progressBarContainer;
    private Slider progressSlider;

    private int currentScoops;
    private Vector3 originalLocalPos;
    private Vector3 emptyLocalPos;
    
    private Coroutine sinkCoroutine; // Tracks the animation so fast scooping doesn't glitch

    // Public properties for the Input Manager to read
    public bool IsEmpty => usesDepletion && currentScoops <= 0;
    public bool IsRefilling { get; private set; } = false;
    public bool IsUnlocked => string.IsNullOrEmpty(ingredient.unlockID) || UpgradeManager.Instance.GetUpgradeLevel(ingredient.unlockID) >= 1;

    // --- PERKS: Bigger Tubs, Quick Refill ---
    private int MaxScoops => maxScoops + Mathf.RoundToInt(UpgradeManager.Instance.GetCurrentStatValueByID("tub_size"));
    private float RefillDuration => refillDuration * (1f - UpgradeManager.Instance.GetCurrentStatValueByID("quick_refill") / 100f);

    public void SetVisuals(bool state)
    {
        if (hideWhileDragging && visualModel != null)
        {
            visualModel.SetActive(state);
        }
    }
    
    void Start()
    {
        CheckUnlockState();

        if (progressBarContainer != null)
        {
            progressSlider = progressBarContainer.GetComponent<Slider>();
        }
        
        if (usesDepletion)
        {
            currentScoops = MaxScoops;
            
            if (visualModel != null)
            {
                originalLocalPos = visualModel.transform.localPosition;
                emptyLocalPos = originalLocalPos + new Vector3(0f, emptyYOffset, 0f);
            }
            
            LoadScoops();
            
            if (visualModel != null)
            {
                // --- FIX: Use the new curve helper! ---
                float fillRatio = GetVisualFillRatio(currentScoops);
                visualModel.transform.localPosition = Vector3.Lerp(emptyLocalPos, originalLocalPos, fillRatio);
            }

            if (refillCanvas != null) refillCanvas.SetActive(false);
            
            if (currentScoops <= 0)
            {
                ShowRefillUI();
            }
        }
    }
    
    public void CheckUnlockState()
    {
        if (ingredient == null) return;

        bool isOnCounter = ingredient.type != IngredientType.Flavor || FlavorShelf.Instance == null || FlavorShelf.Instance.IsOnCounter(ingredient);
        gameObject.SetActive(IsUnlocked && isOnCounter);
    }

    // The refill can't go on while the tub is put away
    void OnDisable()
    {
        if (IsRefilling) FinishRefill();
    }
    
    // --- NEW IN THE SHOP: falls onto the counter and bounces ---
    private const float DropHeight = 0.55f;
    private const float DropTime = 0.32f;
    private const float SquashTime = 0.45f;
    
    private Coroutine dropRoutine;
    private Vector3 dropPosition;
    private Vector3 dropScale;

    public void DropIn()
    {
        FinishDrop();
        dropPosition = transform.localPosition;
        dropScale = transform.localScale;
        dropRoutine = StartCoroutine(DropRoutine());
    }

    // Back into the freezer: hops up and shrinks away
    public void HopOut()
    {
        FinishDrop();
        dropPosition = transform.localPosition;
        dropScale = transform.localScale;
        dropRoutine = StartCoroutine(HopOutRoutine());
    }

    private IEnumerator HopOutRoutine()
    {
        Vector3 up = transform.parent != null ? transform.parent.InverseTransformVector(Vector3.up) : Vector3.up;
        float elapsed = 0f;
        while (elapsed < DropTime)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / DropTime);
            transform.localPosition = dropPosition + up * 0.3f * (1f - Mathf.Pow(1f - t, 2f));
            transform.localScale = dropScale * Mathf.Max(0.01f, 1f + 0.15f * Mathf.Sin(t * Mathf.PI) - t * t);
            yield return null;
        }
        FinishDrop();
        CheckUnlockState();
    }

    // Puts it into its place at once
    public void FinishDrop()
    {
        if (dropRoutine == null) return;

        StopCoroutine(dropRoutine);
        dropRoutine = null;
        transform.localPosition = dropPosition;
        transform.localScale = dropScale;
    }

    private IEnumerator DropRoutine()
    {
        // Unscaled, because shopping happens while the game is paused at night
        Vector3 up = transform.parent != null ? transform.parent.InverseTransformVector(Vector3.up) : Vector3.up;
        float elapsed = 0f;
        while (elapsed < DropTime)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / DropTime);
            transform.localPosition = dropPosition + up * DropHeight * (1f - t * t);
            transform.localScale = Vector3.Scale(dropScale, new Vector3(0.94f, 1.1f, 0.94f));
            yield return null;
        }

        AudioManager.Instance.Play("BaseDrop");
        Haptics.Medium();
        yield return SquashRoutine(up, 1f);
        FinishDrop();
    }

    // Squash, then one small hop while it swings back into shape
    private IEnumerator SquashRoutine(Vector3 up, float strength)
    {
        float elapsed = 0f;
        while (elapsed < SquashTime)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / SquashTime);
            float squash = Mathf.Cos(t * Mathf.PI * 3f) * 0.3f * strength * Mathf.Pow(1f - t, 2f);
            float hop = Mathf.Sin(Mathf.Clamp01((t - 0.15f) / 0.5f) * Mathf.PI) * 0.05f * strength;
            transform.localPosition = dropPosition + up * hop;
            transform.localScale = Vector3.Scale(dropScale, new Vector3(1f + squash * 0.5f, 1f - squash, 1f + squash * 0.5f));
            yield return null;
        }
    }

    private IEnumerator FullAgainRoutine()
    {
        Vector3 up = transform.parent != null ? transform.parent.InverseTransformVector(Vector3.up) : Vector3.up;
        yield return SquashRoutine(up, 0.6f);
        FinishDrop();
    }

    public DraggableBase SpawnIngredient()
    {
        // Safety check to prevent spawning if empty!
        if (IsEmpty || IsRefilling) return null;

        Vector3 spawnPos = this.transform.position;

        GameObject newBaseObj = Instantiate(draggableBasePrefab, spawnPos, Quaternion.identity);
        if (ingredient.type == IngredientType.Base) ServingWare.Dress(newBaseObj, ingredient);
        DraggableBase newBase = newBaseObj.GetComponent<DraggableBase>();

        if (ingredient.type == IngredientType.Flavor)
        {
            AudioManager.Instance.Play("ScoopPickUp");
        }
        if (isCookie)
        {
            AudioManager.Instance.Play("ConeGrab");
        }
        if (!isCookie && ingredient.type == IngredientType.Base)
        {
            AudioManager.Instance.Play("CupGrab");
        }
        if (ingredient.type == IngredientType.Topping)
        {
            AudioManager.Instance.Play("SprinklesTake");
        }
        
        newBase.Initialize(ingredient);
        
        return newBase;
    }

    // --- DEPLETION & REFILL LOGIC ---

    public void ConsumeScoop()
    {
        if (!usesDepletion || IsEmpty || IsRefilling) return;

        currentScoops--;
        SaveScoops(); // Save the new count immediately!

        // Stop the old animation if the player is carving lightning fast, and start a new one!
        if (sinkCoroutine != null) StopCoroutine(sinkCoroutine);
        sinkCoroutine = StartCoroutine(SmoothSinkRoutine());

        if (currentScoops <= 0)
        {
            ShowRefillUI();
        }
    }

    private void UpdateVisualHeight()
    {
        if (visualModel == null) return;
        
        float fillRatio = (float)currentScoops / MaxScoops;
        visualModel.transform.localPosition = Vector3.Lerp(emptyLocalPos, originalLocalPos, fillRatio);
    }

    private void ShowRefillUI()
    {
        if (refillCanvas != null)
        {
            refillCanvas.SetActive(true);
            if (refillButton != null) refillButton.SetActive(true);
            if (progressBarContainer != null) progressBarContainer.SetActive(false);
        }
    }

    public void StartRefill()
    {
        if (!IsEmpty || IsRefilling) return;
        StartCoroutine(RefillRoutine());
    }

    private IEnumerator RefillRoutine()
    {
        IsRefilling = true;
        AudioManager.Instance.Play("ButtonPop"); 
        
        // Swap to Progress Bar
        if (refillButton != null) refillButton.SetActive(false);
        if (progressBarContainer != null) 
        {
            progressBarContainer.SetActive(true);
            if (progressSlider != null) progressSlider.value = 0f;
        }

        float duration = RefillDuration;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime; 
            float t = elapsed / duration;

            if (progressSlider != null) progressSlider.value = t;
            
            if (visualModel != null)
            {
                visualModel.transform.localPosition = Vector3.Lerp(emptyLocalPos, originalLocalPos, t);
            }

            yield return null;
        }

        FinishRefill();
        AudioManager.Instance.Play("Success"); 
        Haptics.Medium();
        
        FinishDrop();
        dropPosition = transform.localPosition;
        dropScale = transform.localScale;
        dropRoutine = StartCoroutine(FullAgainRoutine());
    }

    private void FinishRefill()
    {
        // Lock in final values
        currentScoops = MaxScoops;
        
        SaveScoops(); // --- FIX 2: Save the fact that we just refilled! ---
        
        if (visualModel != null) visualModel.transform.localPosition = originalLocalPos;
        if (refillCanvas != null) refillCanvas.SetActive(false);
        IsRefilling = false;
    }
    
    private IEnumerator SmoothSinkRoutine()
    {
        if (visualModel == null) yield break;

        // --- FIX: Use the new curve helper! ---
        float fillRatio = GetVisualFillRatio(currentScoops);
        Vector3 targetPos = Vector3.Lerp(emptyLocalPos, originalLocalPos, fillRatio);
        Vector3 startPos = visualModel.transform.localPosition;

        float elapsed = 0f;
        while (elapsed < sinkDuration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / sinkDuration;
            
            float easeT = 1f - Mathf.Pow(1f - t, 3f);

            visualModel.transform.localPosition = Vector3.Lerp(startPos, targetPos, easeT);
            yield return null;
        }

        visualModel.transform.localPosition = targetPos;
    }
    
    private string GetSaveKey()
    {
        // Creates a unique key per flavor, like "ScoopsLeft_Vanilla" or "ScoopsLeft_Strawberry"
        if (ingredient != null)
        {
            return "ScoopsLeft_" + ingredient.name;
        }
        return "ScoopsLeft_UnknownDispenser"; 
    }

    private void SaveScoops()
    {
        PlayerPrefs.SetInt(GetSaveKey(), currentScoops);
        PlayerPrefs.Save();
    }

    private void LoadScoops()
    {
        // Loads the saved amount, but defaults to 'maxScoops' if they've never played before!
        currentScoops = PlayerPrefs.GetInt(GetSaveKey(), MaxScoops);
    }
    
    private float GetVisualFillRatio(int scoops)
    {
        // Get the linear percentage (e.g., 4 / 8 = 0.5)
        float linearRatio = (float)scoops / MaxScoops;
        
        // Apply the curve! (Using 0.5 acts like a Square Root)
        return Mathf.Pow(linearRatio, depletionCurve);
    }
}