using UnityEngine;

public class MobileInputManager : MonoBehaviour
{
    public static MobileInputManager Instance;

    [Header("References")]
    public Camera mainCam;
    public CameraSwipeMover cameraMover;

    [Header("Settings")]
    public LayerMask dispenserLayer; 
    public float edgeScrollSpeed = 10f;
    public float edgeBoundary = 100f;

    [Header("Carving Settings (Flavors Only)")]
    [Tooltip("How far to scrape for a full scoop, as a share of the screen's short side. Feels the same on every device.")]
    public float carveDistance = 0.6f; 
    
    [Tooltip("How thick the 'fat finger' raycast is in 3D space. 0.5 is a good starting point.")]
    public float colliderForgivenessRadius = 0.5f;

    private const int MaxSinglePieces = 6;

    private DraggableBase currentItem;
    private bool isDraggingItem = false;
    private bool isCarving = false; 
    private bool isPettingCat = false;
    private Vector2 lastTouchPos;
    
    private float currentCarveDistance = 0f;  
    private float bubbleProgress = 0f;
    private bool isTappingCrust = false;
    
    // --- RESTORED: We remember the exact 3D collider we are carving ---
    private Collider activeDispenserCollider; 

    public DraggableBase CurrentItem => currentItem;
    public bool IsCarving => isCarving;

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        if (mainCam == null) mainCam = Camera.main;
        if (cameraMover == null) cameraMover = CameraSwipeMover.Instance;
    }

    void Update()
    {
        // A tool that finished its work is back on the counter right away
        if (currentItem == null && activeDispenserCollider != null)
        {
            ShowActiveDispenser();
            activeDispenserCollider = null;
        }
        
        if (Input.GetMouseButtonDown(0))
        {
            HandleTouchStart(Input.mousePosition);
        }
        else if (Input.GetMouseButton(0))
        {
            HandleTouchMove(Input.mousePosition);
            
            // --- THE SQUEEZE LOGIC ---
            // This only runs if the can is already floating and locked in Squeeze Mode
            if (currentItem != null && currentItem.isSqueezingMode)
            {
                currentItem.PerformSqueeze(Time.deltaTime);
            }
        }
        else if (Input.GetMouseButtonUp(0))
        {
            HandleTouchEnd();
        }
    }

    void HandleTouchStart(Vector2 screenPos)
    {
        if (currentItem != null && currentItem.isShakingMode)
        {
            currentItem.PerformShake();
            return;
        }
        
        if (currentItem != null && currentItem.isSqueezingMode)
        {
            return; 
        }

        lastTouchPos = screenPos;
        
        if (currentItem != null && currentItem.isGrindingMode)
        {
            currentItem.StartGrindStroke();
            return;
        }

        Ray ray = mainCam.ScreenPointToRay(screenPos);
        RaycastHit hit;

        isPettingCat = currentItem == null && ShopCat.Instance != null && ShopCat.Instance.TryStartPetting(ray, screenPos);
        if (isPettingCat) return;

        // The initial click can still be a precise, thin raycast
        if (Physics.Raycast(ray, out hit, 100f, dispenserLayer))
        {
            IngredientDispenser dispenser = hit.collider.GetComponent<IngredientDispenser>();
            if (dispenser != null)
            {
                if (dispenser.IsEmpty || dispenser.IsRefilling) return;
                
                // The chocolate bowl isn't picked up, cones get dipped into it
                if (dispenser.ingredient.interactionType == ToppingInteraction.DipBase) return;
                
                // Each topping goes on once, only single pieces can be added several times
                int maxAmount = dispenser.ingredient.interactionType == ToppingInteraction.PlaceFree ? MaxSinglePieces : 1;
                if (dispenser.ingredient.type == IngredientType.Topping &&
                    IceCreamStack.Instance.CountOf(dispenser.ingredient) >= maxAmount)
                {
                    AudioManager.Instance.Play("Fail");
                    return;
                }
                
                bool needsBase = !IceCreamStack.Instance.HasBase();
                bool isBase = dispenser.ingredient.type == IngredientType.Base;
                
                if ((needsBase && isBase) || (!needsBase && !isBase))
                {
                    if (dispenser.ingredient.type == IngredientType.Flavor)
                    {
                        // Some tubs have a crust that has to be cracked first
                        isTappingCrust = dispenser.TryGetComponent(out SugarCrust crust) && crust.Tap(hit.point);
                        if (isTappingCrust) return;
                        
                        StartCarvingItem(dispenser, screenPos);
                    }
                    else
                    {
                        StartDraggingItem(dispenser, screenPos);
                    }
                    return; 
                }
            }
            
            // Something that was already put down can be moved again
            DraggableBase placedItem = hit.collider.GetComponentInParent<DraggableBase>();
            if (placedItem != null && placedItem.CanPickUp)
            {
                placedItem.PickUp();
                currentItem = placedItem;
                isDraggingItem = true;
                isCarving = false;
                activeDispenserCollider = null;
                currentItem.MoveTo(screenPos);
                return;
            }
        }

        isDraggingItem = false;
        isCarving = false;
        lastTouchPos = screenPos;
    }

    void HandleTouchMove(Vector2 screenPos)
    {
        if (isPettingCat)
        {
            ShopCat.Instance.Stroke(mainCam.ScreenPointToRay(screenPos), screenPos);
            lastTouchPos = screenPos;
            return;
        }
        
        if (isTappingCrust) return;
        
        // 1. Lock movement entirely if we are using a tool (Shaker or Spray Can)
        if (currentItem != null && currentItem.isShakingMode) return;
        if (currentItem != null && currentItem.isSqueezingMode) return; 
        if (currentItem != null && currentItem.isGrindingMode)
        {
            // Wait for a small distance, so the direction of the movement is reliable
            Vector2 movement = screenPos - lastTouchPos;
            if (movement.magnitude < Mathf.Min(Screen.width, Screen.height) * 0.015f) return;
            
            currentItem.PerformGrind(movement);
            lastTouchPos = screenPos;
            return;
        }
        
        // 2. Handle Carving
        if (isCarving && currentItem != null)
        {
            Ray ray = mainCam.ScreenPointToRay(screenPos);
            bool isStillOverDispenser = false;
            
            RaycastHit[] hits = Physics.SphereCastAll(ray, colliderForgivenessRadius, 100f, dispenserLayer);
            foreach (RaycastHit hit in hits)
            {
                if (hit.collider == activeDispenserCollider)
                {
                    isStillOverDispenser = true;
                    break;
                }
            }

            if (!isStillOverDispenser)
            {
                CancelDrag();
                return;
            }

            float smoothness = 1f - UpgradeManager.Instance.GetCurrentStatValueByID("smooth_scoops") / 100f; // --- PERK: Smooth Scoops ---
            float progress;
            if (currentItem.Ingredient.bubble != null)
            {
                // Bubblegum only needs a held finger, the bubble grows by itself
                bubbleProgress += Time.deltaTime / (currentItem.Ingredient.bubble.blowTime * smoothness);
                progress = Mathf.Clamp01(bubbleProgress);
            }
            else
            {
                currentCarveDistance += Vector2.Distance(lastTouchPos, screenPos);
                progress = Mathf.Clamp01(currentCarveDistance / (carveDistance * smoothness * Mathf.Min(Screen.width, Screen.height)));
            }

            currentItem.SetCarveProgress(progress);
            currentItem.MoveTo(screenPos); 

            if (progress >= 1f)
            {
                if (activeDispenserCollider != null)
                {
                    IngredientDispenser activeDisp = activeDispenserCollider.GetComponent<IngredientDispenser>();
                    if (activeDisp != null) activeDisp.ConsumeScoop();
                    if (activeDispenserCollider.TryGetComponent(out SugarCrust crust)) crust.ScoopTaken();
                }
                
                isCarving = false;
                isDraggingItem = true;
                activeDispenserCollider = null; 
                
                AudioManager.Instance.Play("ButtonPop"); 
                
                JellyBounce jelly = currentItem.GetComponent<JellyBounce>();
                if (jelly != null) jelly.PlayBounce();
            }
        }
        // 3. Handle Dragging (This is where the Whipped Cream goes)
        else if (isDraggingItem && currentItem != null)
        {
            currentItem.MoveTo(screenPos);
            HandleEdgeScrolling(screenPos);
        }
        // 4. Handle Camera Panning (Only if not holding anything)
        else
        {
            float deltaX = screenPos.x - lastTouchPos.x;
            if (cameraMover != null)
                cameraMover.ManualMove(deltaX);
        }
        
        lastTouchPos = screenPos;
    }

    void HandleTouchEnd()
    {
        if (isTappingCrust)
        {
            isTappingCrust = false;
            return;
        }
        
        if (isPettingCat)
        {
            isPettingCat = false;
            ShopCat.Instance.StopPetting();
            return;
        }
        
        // 1. If we are shaking or squeezing, return early so we don't clear the item!
        if (currentItem != null && currentItem.isShakingMode)
        {
            return; 
        }
        
        if (currentItem != null && (currentItem.isSqueezingMode || currentItem.isGrindingMode))
        {
            return; 
        }

        // 2. Try to drop the item on the plate
        if ((isCarving || isDraggingItem) && currentItem != null)
        {
            currentItem.TryPlace();
        }
        
        // 3. Stop here if it entered a special mode
        if (currentItem != null && (currentItem.isSqueezingMode || currentItem.isShakingMode || currentItem.isGrindingMode))
        {
            isDraggingItem = false;
            isCarving = false;
            return; 
        }

        // 4. Cleanup
        ShowActiveDispenser();
        
        isDraggingItem = false;
        isCarving = false;
        activeDispenserCollider = null;
        currentItem = null;
    }

    void StartCarvingItem(IngredientDispenser dispenser, Vector2 screenPos)
    {
        currentItem = dispenser.SpawnIngredient();
        if (currentItem != null)
        {
            isCarving = true;
            isDraggingItem = false;
            
            currentCarveDistance = 0f; 
            bubbleProgress = 0f;
            
            // --- RESTORED: Save the actual 3D collider ---
            activeDispenserCollider = dispenser.GetComponent<Collider>(); 

            currentItem.SetCarveProgress(0f);
            currentItem.MoveTo(screenPos);
            
            lastTouchPos = screenPos; 
        }
    }

    void StartDraggingItem(IngredientDispenser dispenser, Vector2 screenPos)
    {
        currentItem = dispenser.SpawnIngredient();
        if (currentItem != null)
        {
            isDraggingItem = true;
            isCarving = false;
            
            // --- FIX: Remember the collider and hide the dispenser immediately ---
            activeDispenserCollider = dispenser.GetComponent<Collider>();
            dispenser.SetVisuals(false); 

            currentItem.SetCarveProgress(1f); 
            currentItem.MoveTo(screenPos);
            
            lastTouchPos = screenPos;
        }
    }

    void HandleEdgeScrolling(Vector2 screenPos)
    {
        float scrollDir = 0;

        if (screenPos.x < edgeBoundary)
            scrollDir = -1f; 
        else if (screenPos.x > Screen.width - edgeBoundary)
            scrollDir = 1f; 

        if (scrollDir != 0 && cameraMover != null)
        {
            float speed = edgeScrollSpeed * Time.deltaTime * 50f;
            cameraMover.ManualMove(scrollDir * speed);
            
            if (isDraggingItem && currentItem != null)
                currentItem.MoveTo(screenPos);
        }
    }

    private void ShowActiveDispenser()
    {
        if (activeDispenserCollider == null) return;

        IngredientDispenser activeDisp = activeDispenserCollider.GetComponent<IngredientDispenser>();
        if (activeDisp != null) activeDisp.SetVisuals(true);
    }

    // Puts away a tool that floats above the ice cream
    public void CancelTool(bool includeShaker)
    {
        if (currentItem == null) return;
        if (!currentItem.isSqueezingMode && !currentItem.isGrindingMode && !(includeShaker && currentItem.isShakingMode)) return;

        currentItem.CancelInteraction();
        currentItem = null;
        isDraggingItem = false;
        isCarving = false;
    }

    public void CancelDrag()
    {
        if ((isDraggingItem || isCarving) && currentItem != null)
        {
            currentItem.TryPlace(); 
            
            // --- FIX: Turn the dispenser visuals back on if the drag is canceled ---
            ShowActiveDispenser();

            currentItem = null;
            isDraggingItem = false;
            isCarving = false;
            activeDispenserCollider = null;
        }
    }
}