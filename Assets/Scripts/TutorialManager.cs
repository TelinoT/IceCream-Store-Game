using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Guides the player through day 1. It looks at what is going on in the shop right now and always points
// at the next useful step, so the player can't get it out of order by doing things their own way.
// Day 1 only teaches the basics. Every topping gets its own mini tutorial the first time a customer orders it.
public class TutorialManager : MonoBehaviour
{
    public static TutorialManager Instance;

    private enum HandMotion { None, Tap, Hold, Drag, Scrape, Circle }

    [Header("First Day")]
    [Tooltip("What the first customers of day 1 order, one after the other.")]
    public List<IceCreamRecipe> firstOrders;
    [Tooltip("All customers of day 1. The ones after the first orders are served without help.")]
    public int customersOnFirstDay = 5;
    [Tooltip("Seconds without progress before the guide steps in, for each of the first orders.")]
    public float[] helpDelays = { 0f, 3f, 6f };

    [Header("UI")]
    public CanvasGroup bubble;
    public TextMeshProUGUI messageText;
    public GameObject skipButton;
    public RectTransform hand;

    [Header("Things to Point At")]
    public RectTransform prepareButton;
    public RectTransform turnBackButton;
    public RectTransform trashButton;
    public RectTransform summaryButton;
    public RectTransform nextDayButton;
    public RectTransform syrupDoneButton;
    public ShopSign sign;

    [Header("Messages")]
    [TextArea] public string customerTalking = "Your first customer! Listen to what they want.";
    [TextArea] public string goPrepare = "Tap here to turn around and make the ice cream.";
    [TextArea] public string takeBase = "Drag a {0} onto the mat.";
    [TextArea] public string scrapeFlavor = "Scrape back and forth over the {0} until the scoop is full.";
    [TextArea] public string lookAround = "The {0} is further along the counter. Swipe the counter to look around.";
    [TextArea] public string placeScoop = "Now drop the scoop on the {0}.";
    [TextArea] public string refill = "This one is empty. Tap the plus to refill it.";
    [TextArea] public string refilling = "Refilling...";
    [TextArea] public string mistake = "That's not what they ordered. Tap the bin to start over.";
    [TextArea] public string turnBack = "Looks perfect! Turn back to the customer.";
    [TextArea] public string serve = "Tap Serve to hand it over.";
    [TextArea] public string secondCustomer = "This time the clock is ticking. The faster you serve, the bigger the tip!";
    [TextArea] public string thirdCustomer = "Three scoops! Try this one on your own.";
    [TextArea] public string onYourOwn = "You've got it! The next customers are all yours.";
    [TextArea] public string closeShop = "That's it for today. Tap the sign to close the shop.";
    [TextArea] public string nightTime = "In the evening you can collect task rewards, buy upgrades and decorate. Tap Next Day when you're ready.";
    [TextArea] public string openShop = "Good morning! Tap the sign to open the shop.";

    [Header("Mini Tutorial Messages (the rest is on each topping)")]
    [TextArea] public string newOnTheMenu = "They want something new from your menu! Take your time, this customer isn't in a hurry.";
    [TextArea] public string lookForTopping = "Swipe the counter to look around.";
    [TextArea] public string wantedAmount = "This customer wants {0}.";
    [TextArea] public string keepPlacing = "{0} of {1}! If you add too many, just drag one off again.";
    [TextArea] public string finishDrawing = "Draw as much as you like, then tap the check mark.";
    [TextArea] public string dipFirst = "The cone has to be dipped before the ice cream goes on. Tap the bin to start over.";

    public bool IsRunning { get; private set; } = false;
    
    // The very first order and orders with a new topping have no time limit, the next two on day 1 are relaxed
    public bool IsTimerOff => IsRunning ? CustomerIndex == 0 : GetNewTopping() != null;
    public float PatienceMultiplier => IsRunning && CustomerIndex < firstOrders.Count ? 2f : 1f;
    private int CustomerIndex => DayManager.Instance.CustomersServedToday;

    private const string SkippedKey = "TutorialSkipped";
    private const string LearnedKey = "ToppingLearned_";
    private const float OnYourOwnDuration = 5f;

    private IngredientDispenser[] dispensers;
    private IceCreamIngredient newTopping;
    
    // What the guide wants to show this frame
    private string message;
    private HandMotion motion;
    private Vector2 handFrom;
    private Vector2 handTo;
    
    private string lastStep = "";
    private float stepTime = 0f;
    private float ownTime = 0f;
    private float handTime = 0f;

    void Awake()
    {
        Instance = this;
        bubble.alpha = 0f;
        bubble.blocksRaycasts = false;
        hand.gameObject.SetActive(false);
    }

    void Start()
    {
        dispensers = FindObjectsByType<IngredientDispenser>(FindObjectsInactive.Include, FindObjectsSortMode.None);
    }

    // Called by the DayManager whenever a day starts
    public bool TryBegin(int day)
    {
        if (day == 1 && PlayerPrefs.GetInt(SkippedKey, 0) == 0) IsRunning = true;
        return day == 1 && IsRunning;
    }

    public IceCreamRecipe GetNextRecipe()
    {
        return IsRunning && DayManager.Instance.currentDay == 1 && CustomerIndex < firstOrders.Count ? firstOrders[CustomerIndex] : null;
    }

    public void Skip()
    {
        AudioManager.Instance.Play("ButtonPop");
        if (!IsRunning)
        {
            if (newTopping != null) SetLearned(newTopping);
            return;
        }
        
        PlayerPrefs.SetInt(SkippedKey, 1);
        PlayerPrefs.Save();
        IsRunning = false;
    }

    void Update()
    {
        message = null;
        motion = HandMotion.None;
        newTopping = null;

        if (IsRunning) UpdateGuide();
        else UpdateToppingGuide();

        ShowBubble();
        MoveHand();
    }

    // --- DAY 1 ---

    private void UpdateGuide()
    {
        DayManager day = DayManager.Instance;

        if (day.isDayActive && day.currentDay == 1)
        {
            GuideOrder();
        }
        else if (day.isDayActive)
        {
            // Morning of day 2: opening the shop is the last thing to learn
            if (day.isWaitingToOpen) Point(openShop, sign.transform.position);
            else if (!day.isGlidingToSign) IsRunning = false;
        }
        else if (day.isWaitingToClose)
        {
            Point(closeShop, sign.transform.position);
        }
        else if (day.summaryPanel.activeInHierarchy)
        {
            Point("", summaryButton);
        }
        else if (nextDayButton.gameObject.activeInHierarchy)
        {
            Say(nightTime);
        }
    }

    private void GuideOrder()
    {
        CustomerOrder customer = Buttons.Instance.currentCustomer;
        if (customer == null)
        {
            lastStep = "";
            return;
        }

        if (CustomerIndex >= firstOrders.Count)
        {
            ownTime += Time.deltaTime;
            if (ownTime < OnYourOwnDuration) Say(onYourOwn);
            return;
        }

        string step = Buttons.Instance.IsAtPrepStation ? GuidePreparing(customer.desiredRecipe) : GuideAtCounter(customer);

        // Let the player try alone first on later orders
        if (step != lastStep)
        {
            lastStep = step;
            stepTime = 0f;
        }
        stepTime += Time.deltaTime;

        if (stepTime < helpDelays[Mathf.Min(CustomerIndex, helpDelays.Length - 1)])
        {
            motion = HandMotion.None;
            message = CustomerIndex == 1 ? secondCustomer : CustomerIndex == 2 ? thirdCustomer : null;
        }
    }

    private string GuideAtCounter(CustomerOrder customer)
    {
        if (customer.IsTalking)
        {
            Say(customerTalking);
            return "talking";
        }
        if (IceCreamStack.Instance.MatchesRecipe(customer.desiredRecipe))
        {
            Point(serve, Buttons.Instance.serveUICanvas.transform.position);
            return "serve";
        }

        Point(goPrepare, prepareButton);
        return "prepare";
    }

    private string GuidePreparing(IceCreamRecipe recipe)
    {
        IceCreamStack stack = IceCreamStack.Instance;
        DraggableBase held = MobileInputManager.Instance.CurrentItem;
        IceCreamIngredient heldIngredient = held != null ? held.Ingredient : null;
        Vector3 plate = stack.visualParent.position;
        string baseName = recipe.baseCone.ingredientName;

        if (stack.MatchesRecipe(recipe))
        {
            Point(turnBack, turnBackButton);
            return "turnBack";
        }

        List<IceCreamIngredient> missing = new List<IceCreamIngredient>(recipe.flavors);
        bool isWrong = false;
        foreach (IceCreamIngredient added in stack.addedIngredients)
        {
            if (added.type == IngredientType.Base) isWrong |= added != recipe.baseCone;
            else isWrong |= !missing.Remove(added);
        }
        if (isWrong)
        {
            Point(mistake, trashButton);
            return "mistake" + stack.addedIngredients.Count;
        }

        if (!stack.HasBase())
        {
            IngredientDispenser bases = GetDispenser(recipe.baseCone);
            if (bases != null) Drag(string.Format(takeBase, baseName), heldIngredient == recipe.baseCone ? held.transform.position : Center(bases), plate);
            return "base";
        }

        // Go on with the scoop in the player's hand, if it's one they need
        IceCreamIngredient flavor = missing.Contains(heldIngredient) ? heldIngredient : missing[0];
        if (heldIngredient == flavor && !MobileInputManager.Instance.IsCarving)
        {
            Drag(string.Format(placeScoop, baseName), held.transform.position, plate);
            return "place" + missing.Count;
        }

        IngredientDispenser tub = GetDispenser(flavor);
        if (tub == null) return "";
        
        // Some tubs are outside of the view until the player swipes
        if (LookAt(tub))
        {
            Say(string.Format(lookAround, flavor.ingredientName));
            return "look" + missing.Count;
        }
        
        if (tub.IsRefilling)
        {
            Say(refilling);
            return "refilling";
        }
        if (tub.IsEmpty)
        {
            Point(refill, tub.refillButton.transform.position);
            return "refill";
        }

        Say(string.Format(scrapeFlavor, flavor.ingredientName));
        motion = HandMotion.Scrape;
        handFrom = ToScreen(Center(tub));
        return "scrape" + missing.Count;
    }

    // --- NEW TOPPINGS ---

    private IceCreamIngredient GetNewTopping()
    {
        CustomerOrder customer = Buttons.Instance.currentCustomer;
        if (customer == null || customer.desiredRecipe == null) return null;

        // Dipping comes first, because it has to happen before anything is on the cone
        List<IceCreamIngredient> toppings = customer.desiredRecipe.toppings;
        IceCreamIngredient dip = toppings.Find(t => IsNew(t) && t.interactionType == ToppingInteraction.DipBase);
        return dip != null ? dip : toppings.Find(IsNew);
    }

    private bool IsNew(IceCreamIngredient topping)
    {
        return !string.IsNullOrEmpty(topping.firstTimeHint) && PlayerPrefs.GetInt(LearnedKey + topping.name, 0) == 0;
    }

    private void SetLearned(IceCreamIngredient topping)
    {
        PlayerPrefs.SetInt(LearnedKey + topping.name, 1);
        PlayerPrefs.Save();
    }

    private void UpdateToppingGuide()
    {
        CustomerOrder customer = Buttons.Instance.currentCustomer;
        if (customer == null || !customer.CanBeServed) return; // Story characters talk before they order
        
        newTopping = GetNewTopping();
        if (newTopping == null) return;

        if (!Buttons.Instance.IsAtPrepStation)
        {
            if (!customer.IsTalking) Say(newOnTheMenu);
            return;
        }

        IceCreamRecipe recipe = customer.desiredRecipe;
        IceCreamStack stack = IceCreamStack.Instance;
        DraggableBase held = MobileInputManager.Instance.CurrentItem;
        bool isHeld = held != null && held.Ingredient == newTopping;
        int placed = stack.CountOf(newTopping);
        int wanted = recipe.toppings.FindAll(t => t == newTopping).Count;

        // The sprinkle jar counts as placed while it's still being shaken
        if (placed >= wanted && !isHeld)
        {
            SetLearned(newTopping);
            return;
        }

        if (newTopping.interactionType == ToppingInteraction.DipBase)
        {
            GuideDipping(recipe, stack, held);
            return;
        }

        if (SyrupManager.Instance.IsActive)
        {
            if (newTopping.interactionType != ToppingInteraction.TracePath) return;

            if (SyrupManager.Instance.HasDrawn) Point(finishDrawing, syrupDoneButton);
            else Gesture(HandMotion.Scrape, stack);
            return;
        }

        // Scoops are nothing new, so wait until they are all on
        if (stack.GetFlavorCount() < recipe.flavors.Count) return;

        if (isHeld && held.isShakingMode) Gesture(HandMotion.Tap, stack);
        else if (isHeld && held.isSqueezingMode) Gesture(HandMotion.Hold, stack);
        else if (isHeld && held.isGrindingMode) Gesture(HandMotion.Circle, stack);
        else
        {
            string text = newTopping.firstTimeHint;
            if (newTopping.interactionType == ToppingInteraction.PlaceFree)
            {
                text = placed == 0 ? $"{text} {string.Format(wantedAmount, wanted)}" : string.Format(keepPlacing, placed, wanted);
            }
            
            IngredientDispenser dispenser = GetDispenser(newTopping);
            if (isHeld) Drag(text, held.transform.position, TopOf(stack));
            else if (dispenser != null && !LookAt(dispenser)) Drag(text, Center(dispenser), TopOf(stack));
        }
    }

    private void GuideDipping(IceCreamRecipe recipe, IceCreamStack stack, DraggableBase held)
    {
        ChocolateBowl bowl = ChocolateBowl.Instance;
        if (bowl == null) return;
        
        Vector3 chocolate = bowl.surface.position;

        if (held != null && held.isCone)
        {
            if (held.IsFullyDipped) Drag(newTopping.firstTimeUseHint, held.transform.position, stack.visualParent.position);
            else Drag(newTopping.firstTimeHint, held.transform.position, chocolate);
        }
        else if (!stack.HasBase())
        {
            IngredientDispenser cones = GetDispenser(recipe.baseCone);
            if (cones != null && !LookAt(cones)) Drag(newTopping.firstTimeHint, Center(cones), chocolate);
        }
        else if (stack.addedIngredients[0] == recipe.baseCone && stack.addedIngredients.Count == 1)
        {
            // Forgot to dip it, but an empty cone can still be picked up
            Drag(newTopping.firstTimeHint, stack.addedObjects[0].transform.position, chocolate);
        }
        else
        {
            Point(dipFirst, trashButton);
        }
    }

    private void Gesture(HandMotion gesture, IceCreamStack stack)
    {
        Say(newTopping.firstTimeUseHint);
        motion = gesture;
        handFrom = ToScreen(TopOf(stack));
    }

    private Vector3 TopOf(IceCreamStack stack)
    {
        int lastScoop = stack.addedIngredients.FindLastIndex(i => i.type == IngredientType.Flavor);
        return lastScoop >= 0 ? stack.addedObjects[lastScoop].transform.position : stack.visualParent.position;
    }

    // --- HELPERS ---

    private void Say(string text)
    {
        message = text;
    }

    private void Point(string text, RectTransform target)
    {
        Say(text);
        motion = HandMotion.Tap;
        handFrom = target.position; // The overlay canvas already uses screen positions
    }

    private void Point(string text, Vector3 worldPosition)
    {
        Say(text);
        motion = HandMotion.Tap;
        handFrom = ToScreen(worldPosition);
    }

    private void Drag(string text, Vector3 from, Vector3 to)
    {
        Say(text);
        motion = HandMotion.Drag;
        handFrom = ToScreen(from);
        handTo = ToScreen(to);
    }

    // Shows a swipe if the player has to move the counter first
    private bool LookAt(IngredientDispenser dispenser)
    {
        float x = Camera.main.WorldToViewportPoint(Center(dispenser)).x;
        if (x > 0.05f && x < 0.95f) return false;

        float direction = x < 0.5f ? 1f : -1f;
        Say(lookForTopping);
        motion = HandMotion.Drag;
        handFrom = new Vector2(Screen.width * (0.5f - 0.15f * direction), Screen.height * 0.3f);
        handTo = new Vector2(Screen.width * (0.5f + 0.15f * direction), Screen.height * 0.3f);
        return true;
    }

    private Vector2 ToScreen(Vector3 worldPosition)
    {
        Vector2 point = Camera.main.WorldToScreenPoint(worldPosition);
        float margin = Screen.height * 0.08f;
        return new Vector2(Mathf.Clamp(point.x, margin, Screen.width - margin), Mathf.Clamp(point.y, margin, Screen.height - margin));
    }

    private Vector3 Center(IngredientDispenser dispenser)
    {
        // The tubs are deep, so their top is what the player sees
        Bounds bounds = dispenser.GetComponent<Collider>().bounds;
        return dispenser.usesDepletion ? new Vector3(bounds.center.x, bounds.max.y, bounds.center.z) : bounds.center;
    }

    private IngredientDispenser GetDispenser(IceCreamIngredient ingredient)
    {
        foreach (IngredientDispenser dispenser in dispensers)
        {
            if (dispenser.ingredient == ingredient) return dispenser;
        }
        return null;
    }

    private void ShowBubble()
    {
        bool isVisible = !string.IsNullOrEmpty(message);
        if (isVisible && messageText.text != message) messageText.text = message;

        bubble.alpha = Mathf.MoveTowards(bubble.alpha, isVisible ? 1f : 0f, Time.unscaledDeltaTime * 6f);
        bubble.blocksRaycasts = isVisible;
    }

    private void MoveHand()
    {
        hand.gameObject.SetActive(motion != HandMotion.None);
        if (motion == HandMotion.None)
        {
            handTime = 0f;
            return;
        }

        handTime += Time.unscaledDeltaTime;
        Vector2 position = handFrom;
        float scale = 1f;

        if (motion == HandMotion.Tap)
        {
            scale = 1f - 0.15f * Mathf.Abs(Mathf.Sin(handTime * 4f));
        }
        else if (motion == HandMotion.Hold)
        {
            scale = 0.85f + 0.03f * Mathf.Sin(handTime * 6f);
        }
        else if (motion == HandMotion.Circle)
        {
            position += new Vector2(Mathf.Cos(handTime * 5f), -Mathf.Sin(handTime * 5f)) * Screen.height * 0.12f;
        }
        else if (motion == HandMotion.Scrape)
        {
            position.x += Mathf.Sin(handTime * 7f) * Screen.height * 0.07f;
        }
        else
        {
            // Rest a moment at both ends, so it's clear where the drag starts and where it goes
            float t = Mathf.Clamp01((handTime % 1.8f - 0.25f) / 1.1f);
            position = Vector2.Lerp(handFrom, handTo, t * t * (3f - 2f * t));
        }

        hand.position = position;
        hand.localScale = Vector3.one * scale;
    }
}
