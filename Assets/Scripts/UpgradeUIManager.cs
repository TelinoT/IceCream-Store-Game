using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

public class UpgradeUIManager : MonoBehaviour
{
    [Header("UI References")]
    public GameObject upgradesPanel;
    private RectTransform upgradesPanelRect; 
    public Transform scrollViewContent;
    [Tooltip("For perks and toppings")]
    public UpgradeCard cardPrefab;
    public UpgradeCard flavorCardPrefab;
    public ShopTab[] tabs;

    [Tooltip("In a bubble above the cards, tells where a new flavor went")]
    public TMP_Text messageText;
    public float messageTime = 2.5f;
    private Coroutine messageRoutine;

    [Tooltip("A lamp above the counter, only on while shopping, because it is night")]
    public Light counterLight;
    private float counterLightIntensity;

    [Header("Camera References")]
    public Camera mainCamera;
    public Camera upgradeCameraTarget; 
    private Vector3 originalCamPos;
    private Quaternion originalCamRot;
    private float originalCamFOV;

    [Header("Animation Settings")]
    public float slideDuration = 0.4f;
    public Vector2 offScreenBottom = new Vector2(0f, -1500f);
    public float popDuration = 0.25f; // For the 3D preview bounce
    public float popOvershoot = 1.1f;

    private Vector2 originalUIPosition;
    private Coroutine currentAnim;
    private bool isAnimating = false;

    private readonly List<UpgradeCard> cards = new List<UpgradeCard>();

    private UpgradeCategory currentCategory = UpgradeCategory.Perk;
    
    private IngredientDispenser currentlyPreviewedDispenser = null;
    
    private Coroutine popAnim;
    private Vector3 savedPreviewScale;
    private Vector3 savedPreviewPosition; 

    void Start()
    {
        counterLightIntensity = counterLight.intensity;
        counterLight.intensity = 0f;

        if (upgradesPanelRect == null && upgradesPanel != null)
        {
            upgradesPanelRect = upgradesPanel.GetComponent<RectTransform>();
        }

        if (upgradesPanelRect != null)
        {
            originalUIPosition = upgradesPanelRect.anchoredPosition;
        }

        if (upgradesPanel != null) upgradesPanel.SetActive(false);
    }

    public void OpenUpgradesMenu()
    {
        if (isAnimating) return; 
        
        if (PersistentUIController.Instance != null) PersistentUIController.Instance.HideUI();

        AudioManager.Instance.Play("ButtonPop");
        upgradesPanel.SetActive(true);
        
        ShowCategory(UpgradeCategory.Perk); 

        if (currentAnim != null) StopCoroutine(currentAnim);
        currentAnim = StartCoroutine(SlideIn());
    }

    public void CloseUpgradesMenu()
    {
        if (isAnimating) return; 

        AudioManager.Instance.Play("ButtonPop");
        
        if (PersistentUIController.Instance != null) PersistentUIController.Instance.ShowUI();

        EndPreview();

        if (currentAnim != null) StopCoroutine(currentAnim);
        currentAnim = StartCoroutine(SlideOut());
    }

    public void ShowPerks() => ShowCategory(UpgradeCategory.Perk);
    public void ShowFlavors() => ShowCategory(UpgradeCategory.Flavor);
    public void ShowToppings() => ShowCategory(UpgradeCategory.Topping);

    private void ShowCategory(UpgradeCategory category)
    {
        currentCategory = category;
        AudioManager.Instance.Play("ButtonPop");
        
        EndPreview();
        
        HideMessage();
        foreach (ShopTab tab in tabs) tab.SetSelected(tab.category == category);
        PopulateUpgrades();
    }

    // --- ANIMATION COROUTINES WITH CAMERA LOGIC ---

    private IEnumerator SlideIn()
    {
        isAnimating = true;
        upgradesPanelRect.anchoredPosition = offScreenBottom;

        // --- NEW: Save the exact state of the Night Hub camera ---
        if (mainCamera != null)
        {
            originalCamPos = mainCamera.transform.position;
            originalCamRot = mainCamera.transform.rotation;
            originalCamFOV = mainCamera.fieldOfView;
        }

        float elapsed = 0f;
        while (elapsed < slideDuration)
        {
            elapsed += Time.unscaledDeltaTime; 
            float t = elapsed / slideDuration;
            float easeT = 1f - Mathf.Pow(1f - t, 3f);

            upgradesPanelRect.anchoredPosition = Vector2.Lerp(offScreenBottom, originalUIPosition, easeT);
            counterLight.intensity = counterLightIntensity * easeT;
            
            // --- NEW: Glide Camera to Kitchen Aisle ---
            if (mainCamera != null && upgradeCameraTarget != null)
            {
                mainCamera.transform.position = Vector3.Lerp(originalCamPos, upgradeCameraTarget.transform.position, easeT);
                mainCamera.transform.rotation = Quaternion.Lerp(originalCamRot, upgradeCameraTarget.transform.rotation, easeT);
                mainCamera.fieldOfView = Mathf.Lerp(originalCamFOV, upgradeCameraTarget.fieldOfView, easeT);
            }

            yield return null;
        }

        upgradesPanelRect.anchoredPosition = originalUIPosition;
        
        if (mainCamera != null && upgradeCameraTarget != null)
        {
            mainCamera.transform.position = upgradeCameraTarget.transform.position;
            mainCamera.transform.rotation = upgradeCameraTarget.transform.rotation;
            mainCamera.fieldOfView = upgradeCameraTarget.fieldOfView;
        }
        
        isAnimating = false;
    }

    private IEnumerator SlideOut()
    {
        isAnimating = true;

        float elapsed = 0f;
        while (elapsed < slideDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = elapsed / slideDuration;
            float easeT = 1f - Mathf.Pow(1f - t, 3f);

            upgradesPanelRect.anchoredPosition = Vector2.Lerp(originalUIPosition, offScreenBottom, easeT);
            counterLight.intensity = counterLightIntensity * (1f - easeT);
            
            // --- NEW: Glide Camera back to Night Hub ---
            if (mainCamera != null && upgradeCameraTarget != null)
            {
                mainCamera.transform.position = Vector3.Lerp(upgradeCameraTarget.transform.position, originalCamPos, easeT);
                mainCamera.transform.rotation = Quaternion.Lerp(upgradeCameraTarget.transform.rotation, originalCamRot, easeT);
                mainCamera.fieldOfView = Mathf.Lerp(upgradeCameraTarget.fieldOfView, originalCamFOV, easeT);
            }

            yield return null;
        }

        upgradesPanelRect.anchoredPosition = offScreenBottom;
        
        if (mainCamera != null)
        {
            mainCamera.transform.position = originalCamPos;
            mainCamera.transform.rotation = originalCamRot;
            mainCamera.fieldOfView = originalCamFOV;
        }
        
        upgradesPanel.SetActive(false);
        isAnimating = false;

        if (DayManager.Instance != null)
        {
            DayManager.Instance.ShowNightHubPanel();
        }
    }
    
    private void PopulateUpgrades()
    {
        cards.Clear();
        foreach (Transform child in scrollViewContent) Destroy(child.gameObject);

        // Everything that can still be bought comes first
        foreach (UpgradeData upgrade in UpgradeManager.Instance.allUpgrades.Where(u => u.category == currentCategory).OrderBy(u => UpgradeCard.IsDone(u) ? 1 : 0))
        {
            IceCreamIngredient ingredient = FindIngredient(upgrade);
            bool isFlavor = ingredient != null && ingredient.type == IngredientType.Flavor;

            UpgradeCard card = Instantiate(isFlavor ? flavorCardPrefab : cardPrefab, scrollViewContent);
            card.Setup(upgrade, ingredient);
            card.cardButton.onClick.AddListener(() => PreviewUpgrade(upgrade));
            card.buyButton.button.onClick.AddListener(() => Buy(upgrade, card));
            cards.Add(card);
        }
        scrollViewContent.GetComponentInParent<ScrollRect>().horizontalNormalizedPosition = 0f;
    }

    private void Buy(UpgradeData upgrade, UpgradeCard card)
    {
        if (!UpgradeManager.Instance.TryBuyUpgrade(upgrade))
        {
            AudioManager.Instance.Play("Fail");
            return;
        }

        FlavorShelf.Instance.Refresh(); // Maybe there is a new place now
        TownNote note = FindFirstObjectByType<TownNote>();
        if (note != null) note.Refresh(); // The fifth flavor makes the town interesting
        if (PurchaseEffects.Instance != null) PurchaseEffects.Instance.Play((RectTransform)card.buyButton.transform, card.body);

        EndPreview();

        // With a full counter, a new flavor goes into the freezer first
        IngredientDispenser newDispenser = FindDispenser(upgrade);
        if (newDispenser != null && newDispenser.gameObject.activeInHierarchy) newDispenser.DropIn();
        else if (upgrade.category == UpgradeCategory.Flavor && upgrade.isOneTimeUnlock) ShowMessage($"{upgrade.displayName} is in the freezer until morning!");

        // Every card, since the others may be too expensive now
        foreach (UpgradeCard other in cards) other.Refresh();
    }

    // --- MESSAGE ABOVE THE CARDS ---

    private void ShowMessage(string message)
    {
        HideMessage();
        messageText.text = message;
        messageRoutine = StartCoroutine(MessageRoutine());
    }

    private void HideMessage()
    {
        if (messageRoutine != null) StopCoroutine(messageRoutine);
        messageRoutine = null;
        messageText.transform.parent.gameObject.SetActive(false);
    }

    private IEnumerator MessageRoutine()
    {
        Transform bubble = messageText.transform.parent;
        bubble.gameObject.SetActive(true);
        yield return PanelMotion.Pop(bubble);
        yield return new WaitForSecondsRealtime(messageTime);
        bubble.gameObject.SetActive(false);
        messageRoutine = null;
    }

    private IceCreamIngredient FindIngredient(UpgradeData upgrade)
    {
        IngredientDispenser dispenser = FindDispenser(upgrade);
        if (dispenser != null) return dispenser.ingredient;
        
        // Some toppings have no box, like the chocolate for dipping
        CustomerSpawner spawner = FindFirstObjectByType<CustomerSpawner>();
        return spawner != null ? spawner.availableToppings.Find(t => t.unlockID == upgrade.upgradeID) : null;
    }

    private IngredientDispenser FindDispenser(UpgradeData upgrade)
    {
        IngredientDispenser[] allDispensers = FindObjectsOfType<IngredientDispenser>(true);
        return allDispensers.FirstOrDefault(d => d.ingredient != null && d.ingredient.unlockID == upgrade.upgradeID);
    }

    // --- NEW: The Preview System ---
    private void EndPreview()
    {
        if (currentlyPreviewedDispenser == null) return;

        if (popAnim != null) StopCoroutine(popAnim);
        currentlyPreviewedDispenser.transform.localScale = savedPreviewScale;
        currentlyPreviewedDispenser.transform.localPosition = savedPreviewPosition;
        currentlyPreviewedDispenser.CheckUnlockState();
        currentlyPreviewedDispenser = null;
        FlavorShelf.Instance.EndPreview();
    }

    private void PreviewUpgrade(UpgradeData upgrade)
    {
        AudioManager.Instance.Play("ButtonPop");

        EndPreview();

        IngredientDispenser targetDispenser = FindDispenser(upgrade);

        if (targetDispenser != null)
        {
            targetDispenser.FinishDrop();
            if (upgrade.category == UpgradeCategory.Flavor) FlavorShelf.Instance.Preview(targetDispenser);
            currentlyPreviewedDispenser = targetDispenser;
            savedPreviewScale = targetDispenser.transform.localScale;
            savedPreviewPosition = targetDispenser.transform.localPosition; // --- NEW ---
            
            targetDispenser.gameObject.SetActive(true);

            if (popAnim != null) StopCoroutine(popAnim);
            
            // --- CHANGED: Call your new coroutine ---
            popAnim = StartCoroutine(CleanScalePop(targetDispenser.transform, savedPreviewScale, savedPreviewPosition)); 
        }
    }

    private IEnumerator CleanScalePop(Transform target, Vector3 baseScale, Vector3 basePosition)
    {
        float duration = 0.3f; 
        float elapsed = 0f;
        Vector3 peakScale = baseScale * 1.15f; 

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime; 
            float t = elapsed / duration;
            float curve = Mathf.Sin(t * Mathf.PI);

            target.localScale = Vector3.Lerp(baseScale, peakScale, curve);
            
            // Force the position to stay anchored exactly where it belongs
            target.localPosition = basePosition; 
            
            yield return null;
        }
        
        target.localScale = baseScale;
        target.localPosition = basePosition; 
    }
}