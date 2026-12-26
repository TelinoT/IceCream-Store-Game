using System;
using UnityEngine;
using System.Collections;
using Random = UnityEngine.Random;

public class DraggableBase : MonoBehaviour
{
    [Header("Carving Settings")]
    private float carveHeight = 1.2f; // Tweak this so it sits perfectly above your tubs
    private float activeYOffset;
    
    [Header("Hold To Grow Settings")]
    public float timeToFullGrow = 1.5f; 
    public bool isSqueezingMode = false;
    private float currentGrowTime = 0f;
    private GameObject spawnedWhippedCream;
    private CreamSwirl creamSwirl;
    private Vector3 squeezePosition;
    private int lastSqueezeFrame = -1;
    
    private ScoopShape scoopShape; // Only there while the scoop is still being taken out of the tub
    private int carveTicks = 0;
    
    public bool isShakingMode = false;
    private int shakeCount = 0;
    private int requiredShakes = 3;
    
    private Coroutine shakeCoroutine;
    private bool isFinishing = false;
    
    private IceCreamIngredient ingredient;
    private bool placed = false;

    public bool isCone = false;

    private bool onTopBase = false;

    private IceCreamStack stack;
    private Transform plateTransform;

    public float yOffset = 0.01f; // small height above surface
    
    public float yOffsetCup = 0.01f; // small height above surface
    public float yOffsetCone = 0.01f; // small height above surface
    public float thirdScoopHeight = 0.06f; // how far the third scoop sits above the first two
    
    [Header("Single Pieces")]
    public LayerMask iceCreamLayer = 1 << 10;
    [Tooltip("How far a piece sits above the ice cream's surface (negative = pushed in)")]
    public float surfaceOffset = 0f;
    [Tooltip("0 = follows the surface's direction, 1 = always stands upright")]
    [Range(0f, 1f)] public float uprightness = 0f;
    private bool isOnIceCream = false;
    
    // --- Grinding ---
    [HideInInspector] public bool isGrindingMode = false;
    private CookieGrinder grinder;
    
    // --- Dipping ---
    private const float ConeHeight = 0.144f;
    private const float ConeRimRadius = 0.045f;
    private ChocolateCoat coat;
    private bool isInChocolate = false;
    private float nextRippleTime = 0f;
    public bool IsFullyDipped => coat != null && coat.Progress >= 1f;
    
    public IceCreamIngredient Ingredient => ingredient;
    
    // Single pieces can always be moved again, a cone or cup only while it's still empty
    public bool CanPickUp => placed && (ingredient.interactionType == ToppingInteraction.PlaceFree && ingredient.type == IngredientType.Topping ||
                                        ingredient.type == IngredientType.Base && !stack.addedIngredients.Exists(i => 
                                            i.type != IngredientType.Base && i.interactionType != ToppingInteraction.DipBase));
    
    private float nudgeX = 0f;
    private float nudgeZ = 0f;

    // Heights from which to raycast downward for Y pos adjustment
    public float raycastHeightOffset = 5f;
    public float maxRaycastDistance = 10f;
    
    private Vector3 targetPos = new Vector3();
    
    private Vector3 originalScale;
    
    public void Initialize(IceCreamIngredient ingredient)
    {
        this.ingredient = ingredient;
        stack = GameObject.Find("IceCreamStack").GetComponent<IceCreamStack>();
        plateTransform = GameObject.FindWithTag("Plate")?.transform;

        CameraSwipeMover.Instance.currentInput = 1;
        
        originalScale = transform.localScale;
        
        if (ingredient.interactionType == ToppingInteraction.PlaceFree && ingredient.type == IngredientType.Topping)
        {
            // Small toppings stick exactly where the finger is, so the ice cream has to hold still
            stack.Settle();
            Physics.SyncTransforms();
        }
        
        onTopBase = false;

        if (ingredient.type == IngredientType.Flavor)
        {
            if (IceCreamStack.hasCone)
            {
                yOffset = yOffsetCone;
            }
            else
            {
                yOffset = yOffsetCup;
            }
            
            int flavorCount = stack.GetFlavorCount();
            if (flavorCount == 1)
            {
                // 2nd Scoop: Pull the drag plane down so it visually overlaps
                yOffset += (-ingredient.stackHeight + 0.05f);
                
                // Roll a random horizontal nudge to apply during the drag
                nudgeX = UnityEngine.Random.Range(-0.12f, 0.12f);
                nudgeZ = UnityEngine.Random.Range(-0.12f, 0.12f);
            }
            else if (flavorCount >= 2)
            {
                // 3rd Scoop: Push the drag plane up so it sits on top
                yOffset += thirdScoopHeight;
            }
        }
        
        activeYOffset = yOffset;
        
        //transform.localScale = Vector3.one * 1.2f;
    }
    
    public void SetCarveProgress(float percentage)
    {
        if (ingredient.type == IngredientType.Flavor)
        {
            CurlUp(percentage);
        }
        
        // --- NEW: Height Logic ---
        if (percentage >= 1f)
        {
            // Carving is done, drop to the correct stack height for the plate
            activeYOffset = yOffset;
        }
        else
        {
            // Still carving, stay elevated safely above the tubs
            activeYOffset = carveHeight;
        }
    }

    // The ice cream rolls up under the scoop and turns into a ball at the end
    private void CurlUp(float percentage)
    {
        if (percentage < 1f)
        {
            if (scoopShape == null) scoopShape = CreateScoopShape();
            if (scoopShape != null) scoopShape.SetProgress(percentage);
            
            int ticks = Mathf.FloorToInt(percentage * 8f);
            if (ticks > carveTicks) Haptics.Tick();
            carveTicks = ticks;
        }
        else if (scoopShape != null)
        {
            scoopShape.ShowBall();
            scoopShape = null;
            Haptics.Light();
        }
    }

    private ScoopShape CreateScoopShape()
    {
        if (ingredient.bubble == null) return ScoopCurl.Create(transform);

        GumBubble bubble = Instantiate(ingredient.bubble);
        bubble.Begin(transform);
        return bubble;
    }

    public void MoveTo(Vector2 screenPosition)
    {
        if (placed) return;

        Ray ray = Camera.main.ScreenPointToRay(screenPosition);
        
        if (isCone && TryDip(ray)) return;
        if (ingredient.interactionType == ToppingInteraction.PlaceFree && ingredient.type == IngredientType.Topping && TryStickToIceCream(ray)) return;
        
        // --- CHANGED: We now use the dynamic activeYOffset instead of the static yOffset ---
        Plane dragPlane = new Plane(Vector3.up, new Vector3(0, activeYOffset, 0));

        if (dragPlane.Raycast(ray, out float enter))
        {
            Vector3 targetPos = ray.GetPoint(enter);

            // 1. Apply your X Limits (Counter/Table boundaries)
            if (targetPos.x > -2f) targetPos.x = -2f;
            if (targetPos.x < -3f) targetPos.x = -3f;

            // 2. Apply Coordinates
            float finalX = targetPos.x; 
            float finalY = activeYOffset; // --- CHANGED ---
            float finalZ = targetPos.z;

            // 3. Update Position
            transform.position = new Vector3(finalX, finalY, finalZ);
            // A cone coming out of the chocolate turns upright smoothly
            transform.rotation = isCone ? Quaternion.Slerp(transform.rotation, Quaternion.identity, 15f * Time.deltaTime) : Quaternion.identity;
        }
    }
    
    private bool TryStickToIceCream(Ray ray)
    {
        isOnIceCream = Physics.Raycast(ray, out RaycastHit hit, 10f, iceCreamLayer) && hit.transform.IsChildOf(stack.visualParent);
        if (!isOnIceCream) return false;

        Vector3 direction = Vector3.Slerp(hit.normal, Vector3.up, uprightness);
        transform.rotation = Quaternion.FromToRotation(Vector3.up, direction);
        transform.position = hit.point + direction * surfaceOffset;
        return true;
    }
    
    // Held over the bowl, the cone flips over and sinks in until its rim is coated
    private bool TryDip(Ray ray)
    {
        ChocolateBowl bowl = ChocolateBowl.Instance;
        Plane dragPlane = new Plane(Vector3.up, new Vector3(0, yOffset, 0));
        
        bool isAbove = bowl != null && bowl.isActiveAndEnabled && dragPlane.Raycast(ray, out float enter) && bowl.IsAbove(ray.GetPoint(enter));
        if (isAbove && !isInChocolate)
        {
            AudioManager.Instance.Play("Dip");
            Haptics.Soft();
            nextRippleTime = Time.time + 0.15f;
        }
        else if (!isAbove && isInChocolate)
        {
            bowl.ripples.Splash(transform.position, 0.8f);
            if (coat != null && coat.Progress > 0.1f) StartCoroutine(DripOff(bowl.ripples));
        }
        isInChocolate = isAbove;
        if (!isAbove) return false;

        if (coat == null) coat = ChocolateCoat.Create(transform, bowl.chocolateMaterial);

        float depth = Mathf.Lerp(0.015f, 0.05f, coat.Progress);
        Vector3 target = bowl.surface.position + Vector3.up * (ConeHeight - depth);
        transform.position = Vector3.Lerp(transform.position, target, 14f * Time.deltaTime);
        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(180f, 0f, 0f), 14f * Time.deltaTime);

        if (Time.time >= nextRippleTime)
        {
            Vector2 wiggle = UnityEngine.Random.insideUnitCircle * 0.02f;
            bowl.ripples.Splash(bowl.surface.position + new Vector3(wiggle.x, 0f, wiggle.y), IsFullyDipped ? 0.4f : 1f);
            nextRippleTime = Time.time + 0.45f;
        }

        if (!IsFullyDipped && Vector3.Distance(transform.position, target) < 0.03f)
        {
            coat.SetProgress(coat.Progress + Time.deltaTime / bowl.dipDuration);
            if (IsFullyDipped) 
            {
                AudioManager.Instance.Play("ButtonPop");
                Haptics.Light();
                JellyBounce jelly = bowl.GetComponentInChildren<JellyBounce>();
                if (jelly != null) jelly.PlayBounce();
            }
        }
        return true;
    }
    
    // A few drops run off the rim after the cone was lifted out
    private IEnumerator DripOff(ChocolateRipples ripples)
    {
        for (int i = 0; i < 4; i++)
        {
            yield return new WaitForSeconds(Random.Range(0.08f, 0.2f));
            float angle = Random.Range(0f, Mathf.PI * 2f);
            Vector3 rim = new Vector3(Mathf.Cos(angle) * ConeRimRadius, ConeHeight - 0.03f, Mathf.Sin(angle) * ConeRimRadius);
            ripples.Drip(transform.TransformPoint(Vector3.Scale(rim, Inverse(transform.lossyScale))));
        }
    }

    private static Vector3 Inverse(Vector3 v) => new Vector3(1f / v.x, 1f / v.y, 1f / v.z);
    
    public void PickUp()
    {
        stack.Settle();
        
        if (ingredient.type == IngredientType.Base)
        {
            if (coat != null) stack.RemoveIngredient(coat.gameObject);
            if (isCone) IceCreamStack.hasCone = false;
        }
        stack.RemoveIngredient(gameObject);

        placed = false;
        transform.SetParent(null);
        CameraSwipeMover.Instance.currentInput = 1;
    }
    
    /*

    // Call this every frame while dragging
    public void MoveTo(Vector3 screenPosition)
    {
        if (placed) return;

        // 1) Raycast from camera through mouse position to get a stable X,Z point on a horizontal plane or floor
        Ray ray = Camera.main.ScreenPointToRay(screenPosition);
        Plane groundPlane = new Plane(Vector3.up, Vector3.zero); // horizontal plane at Y=0 (adjust if your floor is different)

        if (groundPlane.Raycast(ray, out float enter))
        {
            Vector3 targetPos = ray.GetPoint(enter);

            // 2) Now from target X,Z, raycast down from high above to find actual surface height below
            float rayStartHeight = 10f;  // start high enough above all surfaces
            Vector3 rayStartPos = new Vector3(targetPos.x, rayStartHeight, targetPos.z);
            Ray downRay = new Ray(rayStartPos, Vector3.down);

            // 3) Clamp X movement to keep it in range
            if (targetPos.x > -2.5f)
            {
                targetPos.x = -2.5f;
            }

            if (targetPos.x < -3.5f)
            {
                targetPos.x = -3.5f;
            }

            // 4) Scale Z movement to reduce sensitivity
            float movementScaleZ = 0.1f; // Lower = less left/right movement
            float scaledZ = transform.position.z + (targetPos.z - transform.position.z) * movementScaleZ;

            // 5) Compute final position (with +0.5f offset on X as in original)
            float finalX = targetPos.x + 0.5f;
            float finalY = yOffset;
            float finalZ = scaledZ;

            if (Physics.Raycast(downRay, out RaycastHit hit, 20f))
            {
                transform.position = new Vector3(finalX, finalY, finalZ);
            }
            else
            {
                transform.position = new Vector3(finalX, finalY, finalZ);
            }

            // 6) Maintain fixed rotation
            transform.rotation = Quaternion.identity;

            // Optional: debug Z
            //Debug.Log(finalZ);
        }
    }
    
    void LateUpdate()
    {
        if (placed) return;

        // Raycast downward from above the current X,Z position to find surface Y
        Vector3 rayOrigin = new Vector3(transform.position.x, transform.position.y + raycastHeightOffset, transform.position.z);

        // Make sure rotation stays fixed (optional: set to zero or initial rotation)
        transform.rotation = Quaternion.identity; // or save initial rotation if needed
    }

*/
    public void TryPlace()
    {
        CameraSwipeMover.Instance.currentInput = -1;
        
        if (placed) return;
        
        //transform.localScale = Vector3.one;

        if (ingredient.type == IngredientType.Base)
        {
            if (plateTransform != null)
            {
                float distance = Vector3.Distance(transform.position, plateTransform.position);
                if (distance < 0.5f && !isInChocolate)
                {
                    PlaceOnPlate();
                    return;
                }
            }
        }

        if (ingredient.type == IngredientType.Flavor)
        {
            // A scoop that wasn't finished doesn't count
            if (scoopShape == null && (onTopBase || IsAboveBase()))
            {
                PlaceOnPlate();
                return;
            }
        }

        if (ingredient.type == IngredientType.Topping && ingredient.interactionType == ToppingInteraction.PlaceFree)
        {
            if (isOnIceCream)
            {
                PlaceOnPlate();
                return;
            }
        }
        else if (ingredient.type == IngredientType.Topping)
        {
            if (plateTransform != null)
            {
                float distance = Vector3.Distance(transform.position, plateTransform.position);
                if (distance < 0.5f)
                {
                    // --- CHANGED: Route the logic based on the specific topping's needs! ---
                    switch (ingredient.interactionType)
                    {
                        case ToppingInteraction.Shaker:
                            EnterShakerMode();
                            break;
    
                        case ToppingInteraction.InstantDrop:
                            PlaceToppings(); 
                            break;

                        case ToppingInteraction.TracePath:
                            SyrupManager.Instance.EnterSyrupMode(this.gameObject, ingredient);
                            break;
                            
                        case ToppingInteraction.HoldToGrow:
                            EnterSqueezeMode();
                            break;
                            
                        case ToppingInteraction.Grind:
                            EnterGrindMode();
                            break;
                    }
                
                    return;
                }
            }
        }

        // Destroy if not placed on plate
        Destroy(gameObject);
    }

    // The third scoop is held too high to touch the cone or cup, so being above it counts too
    private bool IsAboveBase()
    {
        if (activeYOffset != yOffset) return false; // Still carving

        Bounds scoop = GetComponentInChildren<Collider>().bounds;
        foreach (GameObject obj in stack.addedObjects)
        {
            if (obj == null) continue;
            foreach (Collider col in obj.GetComponentsInChildren<Collider>())
            {
                if (!col.CompareTag("Base")) continue;

                Bounds area = col.bounds;
                if (scoop.min.x <= area.max.x && scoop.max.x >= area.min.x &&
                    scoop.min.z <= area.max.z && scoop.max.z >= area.min.z) return true;
            }
        }
        return false;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.gameObject.tag == "Base")
        {
            onTopBase = true;
        }
    }
    
    private void OnTriggerExit(Collider other)
    {
        if (other.gameObject.tag == "Base")
        {
            onTopBase = false;
        }
    }

    private void PlaceToppings()
    {
        placed = true;

        if (IceCreamStack.Instance != null)
        {
            IceCreamStack.Instance.RevealSprinkles(1f, transform.position);
        }

        transform.SetParent(stack.visualParent);
        transform.localScale = originalScale;

        stack.AddIngredient(ingredient, this.gameObject);
        
        //AudioManager.Instance.Play("BaseDrop");
    }

    private void PlaceOnPlate()
    {
        if (isCone)
        {
            IceCreamStack.hasCone = true;
        }

        if (ingredient.type == IngredientType.Base)
        {
            AudioManager.Instance.Play("BaseDrop");
            transform.rotation = Quaternion.identity;
        }
        
        placed = true;
        stack.Settle();

        // Snap exactly to plate position
        //transform.position = plateTransform.position + Vector3.up * yOffset;

        transform.SetParent(stack.visualParent);
        
        transform.localScale = originalScale;

        stack.AddIngredient(ingredient, this.gameObject);

        if (isCone && IsFullyDipped)
        {
            stack.AddIngredient(ChocolateBowl.Instance.Ingredient, coat.gameObject);
        }

        if (ingredient.type != IngredientType.Base)
        {
            // Every scoop on top sounds a bit higher
            int scoopsBelow = ingredient.type == IngredientType.Flavor ? stack.GetFlavorCount() - 1 : 0;
            AudioManager.Instance.Play("ScoopPlace", 1f + scoopsBelow * 0.12f);
        }
        
        JellyBounce jelly = GetComponent<JellyBounce>();
        if (jelly != null) jelly.PlayBounce();
        
        if (ingredient.type == IngredientType.Flavor) stack.Land(1f);
        else if (ingredient.type == IngredientType.Topping) stack.Land(0.35f);
        
        if (ingredient.type == IngredientType.Topping) Haptics.Light();
        else Haptics.Medium();
    }
    
    private void EnterGrindMode()
    {
        isGrindingMode = true;
        stack.Settle();

        // Float right above the highest point of the ice cream
        Vector3 center = stack.addedObjects[0].transform.position;
        float top = center.y;
        foreach (Renderer r in stack.visualParent.GetComponentsInChildren<Renderer>()) top = Mathf.Max(top, r.bounds.max.y);
        transform.position = new Vector3(center.x, top + 0.06f, center.z);
        
        grinder = GetComponent<CookieGrinder>();
        grinder.Begin(stack.visualParent);
    }

    public void StartGrindStroke() => grinder.StartStroke();

    public void PerformGrind(Vector2 movement)
    {
        if (isFinishing) return;

        grinder.Turn(movement);
        if (grinder.IsDone)
        {
            isFinishing = true;
            Invoke(nameof(FinishGrinding), 0.3f);
        }
    }

    private void FinishGrinding()
    {
        placed = true;
        stack.AddIngredient(ingredient, grinder.CrumbParent);
        AudioManager.Instance.Play("SprinklesDrop");
        Destroy(gameObject);
    }

    // Puts a tool away before it's finished, e.g. when the ice cream is thrown away
    public void CancelInteraction()
    {
        CancelInvoke();
        if (isShakingMode) stack.RemoveIngredient(gameObject);
        if (spawnedWhippedCream != null) Destroy(spawnedWhippedCream);
        if (grinder != null) Destroy(grinder.CrumbParent);
        Destroy(gameObject);
    }

    private void EnterShakerMode()
    {
        isShakingMode = true;
        
        // 1. Calculate how tall the current ice cream stack is 
        // (Assuming each flavor scoop adds roughly 0.45f in height)
        float currentIceCreamHeight = 0f;
        if (stack != null)
        {
            // We multiply the number of scoops by an estimated scoop height
            currentIceCreamHeight = stack.GetFlavorCount() * 0.025f;
        }
        
        Vector3 screenRight = Camera.main.transform.right;
        screenRight.y = 0f; // Keep it perfectly flat so it doesn't mess with our height
        screenRight.Normalize();

        // 2. Float just slightly (0.4f) above the top of the ice cream stack
        transform.position = plateTransform.position + Vector3.up * (currentIceCreamHeight + 0.5f) + (screenRight * 0.05f);
        
        transform.localRotation = Quaternion.Euler(-55f, 0f, 0f);
        
        // Tell the stack it has toppings, but don't delete the jar yet
        stack.AddIngredient(ingredient, this.gameObject); 
    }

    public void PerformShake()
    {
        // Don't allow more taps if it's currently doing its final exit animation
        if (isFinishing) return;

        shakeCount++;
        float progress = (float)shakeCount / requiredShakes;

        IceCreamStack.Instance.RevealSprinkles(progress, transform.position);
        Haptics.Light();
        AudioManager.Instance.Play("SprinklesTake"); 

        // --- CHANGED: Trigger the smooth shake animation ---
        if (shakeCoroutine != null) StopCoroutine(shakeCoroutine);
        shakeCoroutine = StartCoroutine(SmoothShakeRoutine());

        if (shakeCount >= requiredShakes)
        {
            isFinishing = true;
            // Delay the destruction by 0.2 seconds so the final shake animation actually finishes!
            Invoke("FinishTopping", 0.2f); 
        }
    }
    
    private IEnumerator SmoothShakeRoutine()
    {
        float duration = 0.15f; 
        float elapsed = 0f;
        
        // The resting tilt
        Quaternion baseRot = Quaternion.Euler(-55f, 0f, 0f);
        // The downward flick of the wrist
        Quaternion shakeRot = Quaternion.Euler(-95f, 0f, 0f); 

        // 1. Flick downwards
        while (elapsed < duration / 2f)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / (duration / 2f);
            transform.localRotation = Quaternion.Lerp(baseRot, shakeRot, t);
            yield return null;
        }
        
        // 2. Snap smoothly back to resting position
        elapsed = 0f;
        while (elapsed < duration / 2f)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / (duration / 2f);
            transform.localRotation = Quaternion.Lerp(shakeRot, baseRot, t);
            yield return null;
        }

        // Lock it perfectly back to 35 degrees
        transform.localRotation = baseRot;
    }

    private void FinishTopping()
    {
        placed = true;
        AudioManager.Instance.Play("SprinklesDrop");
        TaskManager.Instance.ReportProgress(TaskGoalType.AddSprinkles, 1);
        Destroy(gameObject);
    }
    
private void EnterSqueezeMode()
    {
        isSqueezingMode = true;
        stack.Settle();
        
        float currentIceCreamHeight = 0f;
        float centerX = 0f;
        float centerZ = 0f;

        if (stack != null && stack.addedObjects.Count > 0)
        {
            // 1. Get X and Z from the Base (always index 0)
            if (stack.addedObjects[0] != null)
            {
                centerX = stack.addedObjects[0].transform.localPosition.x;
                centerZ = stack.addedObjects[0].transform.localPosition.z;
            }

            // 2. Find the physically highest object in the stack
            float highestY = -999f;
            IceCreamIngredient topIngredient = null;
            
            for (int i = 0; i < stack.addedObjects.Count; i++)
            {
                if (stack.addedObjects[i] != null)
                {
                    // This safely checks the type without risking an out-of-bounds crash
                    if (i < stack.addedIngredients.Count && stack.addedIngredients[i] != null && stack.addedIngredients[i].type == IngredientType.Topping)
                    {
                        continue; 
                    }
            
                    // Now float objY stays neatly inside the main flow, just like you had it!
                    float objY = stack.addedObjects[i].transform.localPosition.y;
            
                    if (objY > highestY)
                    {
                        highestY = objY;
                        if (i < stack.addedIngredients.Count) 
                        {
                            topIngredient = stack.addedIngredients[i];
                        }
                    }
                }
            }
            
            float heightOffset = (topIngredient != null) ? topIngredient.stackHeight : 0.45f;
            currentIceCreamHeight = highestY + heightOffset + ingredient.stackHeight;

            if (IceCreamStack.hasCone)
            {
                currentIceCreamHeight += 0.05f;
            }
        }
        
        // 3. Spawn the whipped cream FIRST and parent it to the stack
        spawnedWhippedCream = Instantiate(ingredient.prefab, stack.visualParent);
        
        Vector3 creamLocalPos = new Vector3(centerX, currentIceCreamHeight, centerZ);
        spawnedWhippedCream.transform.localPosition = creamLocalPos;
        
        // The swirl takes the place of the finished model
        MeshRenderer creamModel = spawnedWhippedCream.GetComponentInChildren<MeshRenderer>();
        creamModel.enabled = false;
        creamSwirl = CreamSwirl.Create(spawnedWhippedCream.transform, creamModel.sharedMaterial, ingredient.paletteUV, creamModel.gameObject.layer);
        
        // --- THE FIX: Closer Placement & Auto-Aiming ---
        Vector3 viewRight = Camera.main.transform.right;
        Vector3 viewForward = Camera.main.transform.forward;
        
        // 4. Position: Brought much closer (0.15f) and raised up (0.25f) so it points downward!
        transform.position = spawnedWhippedCream.transform.position + (viewRight * 0.15f) + (Vector3.up * 0.25f) - (viewForward * 0.05f);
        
        // 5. Rotation: Auto-Aim the nozzle!
        // Get the mathematical direction from the can's new position straight to the cream
        Vector3 directionToCream = spawnedWhippedCream.transform.position - transform.position;
        
        // Quaternion.LookRotation takes (Forward Direction, Upwards Direction). 
        // We force the Z-axis (front) to face the camera, and the Y-axis (nozzle) to face the cream!
        transform.rotation = Quaternion.LookRotation(-viewForward, directionToCream);
        
        transform.rotation = Quaternion.Euler(transform.rotation.eulerAngles.x, 135, transform.rotation.eulerAngles.z);
        squeezePosition = transform.position;
    }

    void Update()
    {
        if (!isSqueezingMode) return;
        
        // Hisses and shakes only while the finger is down
        bool isSpraying = !isFinishing && Time.frameCount - lastSqueezeFrame <= 1;
        AudioManager.Instance.SetLoop("CreamHiss", isSpraying);
        if (!isSpraying) transform.position = squeezePosition;
    }

    void OnDestroy()
    {
        if (isSqueezingMode && AudioManager.Instance != null) AudioManager.Instance.SetLoop("CreamHiss", false);
    }

    public void PerformSqueeze(float deltaTime)
    {
        if (isFinishing || !isSqueezingMode) return;

        lastSqueezeFrame = Time.frameCount;
        int tick = Mathf.FloorToInt(currentGrowTime / 0.12f);
        currentGrowTime += deltaTime;
        if (Mathf.FloorToInt(currentGrowTime / 0.12f) > tick) Haptics.Tick();
        
        float progress = Mathf.Clamp01(currentGrowTime / timeToFullGrow);
        creamSwirl.SetProgress(progress);
        
        // The can circles along with the cream and trembles
        transform.position = squeezePosition + creamSwirl.Tip + Random.insideUnitSphere * 0.004f;

        if (progress >= 1f)
        {
            isFinishing = true;
            Invoke("FinishSqueezing", 0.1f); 
        }
    }

    private void FinishSqueezing()
    {
        placed = true;
        
        // Log the final whipped cream into the recipe logic
        stack.AddIngredient(ingredient, spawnedWhippedCream);
        
        AudioManager.Instance.Play("BaseDrop"); 
        stack.Land(0.4f);
        Haptics.Light();
        TaskManager.Instance.ReportProgress(TaskGoalType.AddSprinkles, 1); 
        
        // Delete the spray can model
        Destroy(gameObject);
    }
}
