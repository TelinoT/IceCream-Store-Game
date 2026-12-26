using System.Text.RegularExpressions;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CustomerOrder : MonoBehaviour
{
    public IceCreamRecipe desiredRecipe;
    public TextMeshProUGUI speechText; 
    [Tooltip("For the parts of an order")]
    public Color orderColor = new Color32(217, 105, 95, 255);
    
    [Header("VIP Settings")]
    public bool isVIP = false;
    public VIPCharacterData vipData;
    public VIPEncounter currentEncounter;
    [HideInInspector] public CustomerWalker companion; // Someone who came along
    
    [Header("VIP Speech Bubble UI")]
    public TextMeshProUGUI nameText;
    public GameObject optionsContainer; 
    public Button optionA_Button;
    public TextMeshProUGUI optionA_Text;
    public Button optionB_Button;
    public TextMeshProUGUI optionB_Text;
    
    [Header("Patience & Tipping")]
    public float maxPatience = 30f;     
    public int maxTip = 3;              
    public Gradient patienceColorGradient; 

    [Header("Out of Patience Dialogue")]
    public string[] outOfPatienceLines = new string[]
    {
        "Sorry, I really have to go now.",
        "This is taking too long, I'm leaving.",
        "Never mind, I'll go somewhere else."
    };

    [Header("Perks")]
    [Tooltip("How often one customer can be cheered up by petting the cat")]
    public int maxCatHearts = 3;
    [Tooltip("Seconds that a second chance adds")]
    public float secondChanceTime = 8f;
    [Tooltip("Decorations for each extra dollar of tip")]
    public int decorationsPerTip = 5;
    [Tooltip("How many customers count as early")]
    public int earlyCustomers = 3;
    public string secondChanceLine = "Okay, okay, I'll wait a bit longer.";

    [Header("Flavors Picked by the Player")]
    [Tooltip("Share of the tip if nothing fits what they had in mind")]
    [Range(0f, 1f)] public float wrongPickTip = 0.35f;
    [Tooltip("Extra tip for one of the flavors everybody wants today")]
    public int favoriteTip = 2;
    public string[] goodPickLines = { "Ooh, good choice!", "That's exactly what I like!", "How did you know?" };
    public string[] mixedPickLines = { "Huh, I like that together.", "Oh, that's a funny mix. I like it!" };
    public string[] poorPickLines = { "Hmm, not really what I meant, but it's nice too.", "Oh. Okay, I'll try it!" };

    [Header("Serving")]
    [Tooltip("Where the ice cream slides to, seen from the customer")]
    public Vector3 handOverOffset = new Vector3(-0.5f, 0f, -0.12f);
    public float slideTime = 0.45f;

    private static int rightOrdersInARow = 0;
    public static void ForgetStreak() => rightOrdersInARow = 0;
    private static CustomerOrder talkingCustomer;
    
    // True while a speech bubble is open at the counter
    public static bool IsAnyoneTalking => talkingCustomer != null;

    private float currentPatience;
    private int catHearts = 0;
    private bool hadSecondChance = false;
    private bool orderHandled = false;
    private bool vipReadyToOrder = false;
    private bool hasArrived = false;
    private GameObject speechBubble;
    private CustomerWalker walker;
    private CustomerWalker speaker; // Who says the current line
    private GameObject servedIceCream;
    
    // VIPs can only be served once their conversation is over and they have actually ordered
    public bool CanBeServed => hasArrived && !orderHandled && (!isVIP || vipReadyToOrder);
    
    public bool IsTalking => !hasArrived || typewriter == null || typewriter.isTyping;
    
    private bool isTimerActive = false;
    public bool IsTimerActive => isTimerActive;
    [HideInInspector] public bool isTimerPaused = false;
    private DialogueTypewriter typewriter;
    
    void Start()
    {
        float patienceBonus = UpgradeManager.Instance.GetCurrentStatValueByID("max_patience");
        currentPatience = maxPatience + patienceBonus;
        
        // Toppings that take longer to put on give the player more time
        if (desiredRecipe != null)
        {
            foreach (IceCreamIngredient topping in desiredRecipe.toppings) currentPatience += topping.extraPatience;
        }
        if (TutorialManager.Instance != null) currentPatience *= TutorialManager.Instance.PatienceMultiplier;
        maxPatience = currentPatience;
        
        int tipBonus = Mathf.RoundToInt(UpgradeManager.Instance.GetCurrentStatValueByID("max_tip_up"));
        maxTip += tipBonus;

        // --- PERK: Pretty Shop ---
        int prettyShop = Mathf.RoundToInt(UpgradeManager.Instance.GetCurrentStatValueByID("pretty_shop"));
        if (prettyShop > 0) maxTip += Mathf.Min(prettyShop, ShopDecorator.Instance.PlacedCount / decorationsPerTip);
        
        typewriter = speechText.GetComponent<DialogueTypewriter>();
        if (optionsContainer != null) optionsContainer.SetActive(false);

        walker = GetComponent<CustomerWalker>();
        speaker = walker;
        speechBubble = transform.Find("SpeechBubble").gameObject;
        speechBubble.SetActive(false);
        StartCoroutine(ArriveAndTalk());
    }

    private IEnumerator ArriveAndTalk()
    {
        if (companion != null) StartCoroutine(companion.WalkIn(0.5f));
        yield return walker.WalkIn();
        
        hasArrived = true;
        typewriter.Voice = walker.Voice;
        speechBubble.SetActive(true);
        talkingCustomer = this;
        AudioManager.Instance.Play("Talking", walker.Voice * 1.15f);
        if (Buttons.Instance != null) Buttons.Instance.UpdateServeUI();

        if (isVIP && currentEncounter != null)
        {
            StartCoroutine(nameHim());            
            StartCoroutine(PlayVIPDialogue());
        }
        else
        {
            string line = desiredRecipe.orderLines.Length > 0 ? desiredRecipe.orderLines[Random.Range(0, desiredRecipe.orderLines.Length)] : "I'd like an ice cream!";
            StartCoroutine(PlayOrderDialogue(line));
            if (desiredRecipe.missingFlavor != null) FlavorNotebook.Notice(desiredRecipe.missingFlavor, false);
        }
    }

    private IEnumerator nameHim()
    {
        yield return new WaitForSeconds(0.01f);
        if (nameText != null) nameText.text = VisitorName;
    }

    private string VisitorName => string.IsNullOrEmpty(currentEncounter.visitorName) ? vipData.characterName : currentEncounter.visitorName;

    // "Bruno: Hello!" shows Bruno's name while he talks
    private void SayStoryLine(string line)
    {
        line = VIPManager.Instance.FillInStory(vipData, line);
        int colon = line.IndexOf(": ");
        if (companion != null && colon > 0 && colon < 12)
        {
            string speaker = line.Substring(0, colon);
            line = line.Substring(colon + 2);
            nameText.text = speaker;
            this.speaker = speaker == VisitorName ? walker : companion;
            this.speaker.Nod();
            typewriter.Voice = this.speaker.Voice;
        }
        typewriter.ShowDialogue(line);
    }

    // The last choice decides what is ordered now, so both answers have to be on the counter
    public void PrepareInvention(int encounterIndex)
    {
        desiredRecipe = VIPManager.Instance.BuildInvention(vipData, encounterIndex);
        IceCreamRecipe possible = ScriptableObject.CreateInstance<IceCreamRecipe>();
        possible.flavors = new List<IceCreamIngredient>(desiredRecipe.flavors);
        foreach (IceCreamIngredient option in new[] { currentEncounter.optionA_Ingredient, currentEncounter.optionB_Ingredient })
        {
            if (option != null && option.type == IngredientType.Flavor && !possible.flavors.Contains(option)) possible.flavors.Add(option);
        }
        FlavorShelf.Instance.MakeRoomFor(possible);
    }

    private void OrderInvention()
    {
        desiredRecipe = VIPManager.Instance.BuildInvention(vipData, vipData.encounters.IndexOf(currentEncounter));
        desiredRecipe.orderLines = new[] { currentEncounter.inventionOrderLine.Replace("{order}", CustomerSpawner.Describe(desiredRecipe)) };
        desiredRecipe.correctResponseLines = new[] { currentEncounter.inventionRightLine };
        desiredRecipe.wrongResponseLines = new[] { currentEncounter.inventionWrongLine };
    }
    
    // --- UPDATED: The Auto-Flowing In-Bubble Dialogue with Fades ---
    private IEnumerator PlayVIPDialogue()
    {
        // 1. Play Intro lines sequentially
        bool hasOptions = !string.IsNullOrEmpty(currentEncounter.optionA_Text);
        for (int i = 0; i < currentEncounter.introLines.Count; i++)
        {
            SayStoryLine(currentEncounter.introLines[i]);
            
            // Wait for typing to finish OR for a screen tap to skip it
            while (typewriter.isTyping)
            {
                if (Input.GetMouseButtonDown(0))
                {
                    typewriter.SkipTyping();
                    yield return null; // Wait one frame so this click doesn't also skip the next line
                    break;
                }
                yield return null;
            }

            // The choices follow the last line right away, no extra tap needed
            if (hasOptions && i == currentEncounter.introLines.Count - 1) break;

            // Wait until the player clicks anywhere to proceed to the next line
            yield return new WaitUntil(() => Input.GetMouseButtonDown(0));
            yield return null; // Wait one frame so this tap doesn't skip the next line's typing
        }

        // 2. Show Options with a Smooth Fade
        if (hasOptions)
        {
            optionsContainer.SetActive(true);
            
            CanvasGroup cg = optionsContainer.GetComponent<CanvasGroup>();
            if (cg == null) cg = optionsContainer.AddComponent<CanvasGroup>();
            
            cg.alpha = 0f; 
            
            optionA_Text.text = currentEncounter.optionA_Text;
            optionB_Text.text = currentEncounter.optionB_Text;

            bool choiceMade = false;
            bool choseA = false;

            optionA_Button.onClick.RemoveAllListeners();
            optionA_Button.onClick.AddListener(() => { choiceMade = true; choseA = true; });

            optionB_Button.onClick.RemoveAllListeners();
            optionB_Button.onClick.AddListener(() => { choiceMade = true; choseA = false; });

            yield return StartCoroutine(FadeCanvasGroup(cg, 0f, 1f, 0.4f));

            // Wait for the player to click a UI button
            yield return new WaitUntil(() => choiceMade);
            
            AudioManager.Instance.Play("ButtonPop");

            yield return StartCoroutine(FadeCanvasGroup(cg, 1f, 0f, 0.2f));
            optionsContainer.SetActive(false);

            // Wait one frame so the UI button click doesn't accidentally skip the first response line!
            yield return null;

            // 3. Play Response lines sequentially
            VIPManager.Instance.SaveChoice(vipData, choseA);
            List<string> responses = choseA ? currentEncounter.responseA_Lines : currentEncounter.responseB_Lines;
            foreach (string line in responses)
            {
                SayStoryLine(line);
                
                // Wait for typing to finish OR for a screen tap to skip it
                while (typewriter.isTyping)
                {
                    if (Input.GetMouseButtonDown(0))
                    {
                        typewriter.SkipTyping();
                        yield return null; 
                        break;
                    }
                    yield return null;
                }

                // Wait until the player clicks anywhere to proceed to the next line
                yield return new WaitUntil(() => Input.GetMouseButtonDown(0));
                yield return null; // Same here: don't skip the next line's typing
            }
        }

        // 4. Finish Dialogue
        FinishDialoguePhase();
    }

    // --- NEW: The Smooth Fade Helper ---
    private IEnumerator FadeCanvasGroup(CanvasGroup cg, float startAlpha, float endAlpha, float duration)
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            
            // Add a slight ease-out curve for extra juice
            float easeT = 1f - Mathf.Pow(1f - t, 3f); 
            
            cg.alpha = Mathf.Lerp(startAlpha, endAlpha, easeT);
            yield return null;
        }
        cg.alpha = endAlpha;
    }
    
    private void FinishDialoguePhase()
    {
        if (currentEncounter.ordersInvention) OrderInvention();
        VIPManager.Instance.AssignVIPTask(vipData);
        
        if (!currentEncounter.requiresOrder)
        {
            EconomyManager.Instance.AddReward(0, 15);
            AudioManager.Instance.Play("Success");
            StartCoroutine(HappyHop());
            StartCoroutine(LeaveWithoutOrder());
        }
        else
        {
            speechText.transform.parent.gameObject.SetActive(true);
            
            vipReadyToOrder = true;
            if (Buttons.Instance != null) Buttons.Instance.UpdateServeUI();
            
            string line = desiredRecipe.orderLines.Length > 0 ? desiredRecipe.orderLines[Random.Range(0, desiredRecipe.orderLines.Length)] : "I'll take my usual!";
            
            // Use the new skippable routine instead of just showing the text!
            StartCoroutine(PlayOrderDialogue(line));
        }
    }
    
    private IEnumerator LeaveWithoutOrder()
    {
        orderHandled = true;
        yield return new WaitForSeconds(2.5f);
        DayManager.Instance.CustomerServed();
        WalkAway(null);
    }

    private IEnumerator StartPatienceTimer()
    {
        // Nobody gets impatient while the tutorial explains the basics
        if (TutorialManager.Instance != null && TutorialManager.Instance.IsTimerOff) yield break;
        
        float extraDelay = UpgradeManager.Instance.GetCurrentStatValueByID("initial_delay");
        yield return new WaitForSeconds(1f + extraDelay);

        if (orderHandled) yield break;

        isTimerActive = true;

        if (PatienceUIManager.Instance != null)
        {
            PatienceUIManager.Instance.ShowSlider(maxPatience);
        }
    }

    void Update()
    {
        bool isSpeaking = hasArrived && typewriter.isTyping;
        walker.IsSpeaking = isSpeaking && speaker != companion;
        if (companion != null) companion.IsSpeaking = isSpeaking && speaker == companion;

        if (orderHandled || !isTimerActive || isTimerPaused) return;
        
        currentPatience -= Time.deltaTime;
        walker.IsImpatient = currentPatience < maxPatience * 0.35f;

        if (PatienceUIManager.Instance != null)
        {
            float patiencePercentage = currentPatience / maxPatience;
            Color newColor = patienceColorGradient.Evaluate(patiencePercentage);
            PatienceUIManager.Instance.UpdateSlider(currentPatience, newColor);
        }

        if (currentPatience <= 0 && !TrySecondChance())
        {
            StartCoroutine(LeaveAngry());
        }
    }

    // --- PERK: Second Chance ---
    private bool TrySecondChance()
    {
        if (hadSecondChance) return false;
        hadSecondChance = true;
        if (Random.Range(0f, 100f) >= UpgradeManager.Instance.GetCurrentStatValueByID("second_chance")) return false;

        currentPatience = Mathf.Min(secondChanceTime, maxPatience);
        typewriter.ShowDialogue(secondChanceLine);
        AudioManager.Instance.Play("Talking", walker.Voice * 1.15f);
        Haptics.Medium();
        return true;
    }

    // --- PERK: Cat's Luck ---
    public void WatchCat()
    {
        float seconds = UpgradeManager.Instance.GetCurrentStatValueByID("cat_luck");
        if (seconds <= 0f || !isTimerActive || catHearts >= maxCatHearts) return;

        catHearts++;
        RestorePatience(seconds);
    }

    public void ReceiveOrder(IceCreamStack stack)
    {
        if (!CanBeServed) return;
        orderHandled = true;
        walker.IsImpatient = false;
        
        if (Buttons.Instance != null)
        {
            Buttons.Instance.currentCustomer = null; 
            if (Buttons.Instance.serveUICanvas != null)
            {
                Buttons.Instance.serveUICanvas.SetActive(false);
            }
        }
        
        StartCoroutine(HandleOrderWithDelay(stack));
    }

    private IEnumerator HandleOrderWithDelay(IceCreamStack stack)
    {
        if (PatienceUIManager.Instance != null) PatienceUIManager.Instance.HideSlider();
        
        TaskManager.Instance.ReportProgress(IceCreamStack.hasCone ? TaskGoalType.ServeCones : TaskGoalType.ServeCups, 1);

        bool correct = stack.MatchesRecipe(desiredRecipe);
        TaskManager.Instance.ReportProgress(TaskGoalType.ServeCustomers, 1);

        if (correct) TaskManager.Instance.ReportProgress(TaskGoalType.SellPerfectIceCream, 1);
        
        float pickedWell = AddPickedFlavors(stack);
        
        IceCreamRecipe perfectOrder = correct ? desiredRecipe : null;

        if (DaySummary.Instance != null) DaySummary.Instance.ReportCustomer(correct, perfectOrder);

        // The ice cream slides over the counter. The plate is free for the next one right away.
        servedIceCream = stack.TakeAway();
        if (correct && isVIP && currentEncounter.servedWith != null && servedIceCream != null) Instantiate(currentEncounter.servedWith, servedIceCream.transform);
        stack.ResetStack();
        yield return SlideOver();
        
        if (correct)
        {
            if (isVIP) VIPManager.Instance.SaveGoodOrder(vipData, currentEncounter);
            Haptics.Success();
            float patiencePercentage = currentPatience / maxPatience;
            int earnedTip = Mathf.FloorToInt(patiencePercentage * maxTip * Mathf.Lerp(wrongPickTip, 1f, pickedWell));
            if (NoticeFavorites()) earnedTip += favoriteTip + Mathf.RoundToInt(UpgradeManager.Instance.GetCurrentStatValueByID("favorite_tip")); // --- PERK: Talk of the Town ---
            int perkBonus = Mathf.RoundToInt(UpgradeManager.Instance.GetCurrentStatValueByID("base_price_up"));
            int totalCash = desiredRecipe.price + earnedTip + perkBonus;
            
            // --- PERKS: Early Bird, Hot Streak ---
            if (DayManager.Instance.CustomersServedToday < earlyCustomers) totalCash += Mathf.RoundToInt(UpgradeManager.Instance.GetCurrentStatValueByID("early_bird"));
            int streakBonus = Mathf.Min(rightOrdersInARow, Mathf.RoundToInt(UpgradeManager.Instance.GetCurrentStatValueByID("hot_streak")));
            rightOrdersInARow++;
            totalCash += streakBonus;
            totalCash += FlavorMastery.Sell(desiredRecipe.flavors);
            ReportTasks(patiencePercentage, earnedTip);
            
            float doubleChance = UpgradeManager.Instance.GetCurrentStatValueByID("double_pay");
            bool isDouble = Random.Range(0f, 100f) < doubleChance;
            if (isDouble) totalCash *= 2;
            if (DaySummary.Instance != null) DaySummary.Instance.ReportTip(isDouble ? earnedTip * 2 : earnedTip);
            
            float fastLearner = 1f + UpgradeManager.Instance.GetCurrentStatValueByID("fast_learner") / 100f;
            int earnedXP = Mathf.RoundToInt((5 + Mathf.FloorToInt(patiencePercentage * 10f)) * fastLearner);

            EconomyManager.Instance.AddReward(totalCash, earnedXP);
            MoneyDisplay.Instance.Receive(totalCash, transform.position + Vector3.up * 0.2f);
            if (earnedTip > 0 && TipJar.Instance != null) TipJar.Instance.AddTip(earnedTip, transform.position + new Vector3(-0.25f, 0.2f, 0f));

            if (desiredRecipe.correctResponseLines.Length > 0)
            {
                string line = desiredRecipe.correctResponseLines[Random.Range(0, desiredRecipe.correctResponseLines.Length)];
                typewriter.ShowDialogue(line);
            }
            
            AudioManager.Instance.Play("Success", 1f + Mathf.Min(rightOrdersInARow - 1, 5) * 0.03f); // Climbs with every right order
            if (isVIP) CameraLean.Instance.Focus(CameraLean.Instance.customerLean, 2f);
            StartCoroutine(HappyHop());
            walker.Cheer();
            if (companion != null) companion.Cheer();
            if (ShopCat.Instance != null) ShopCat.Instance.SendHearts(transform.position + Vector3.up * 0.75f, 3);

            yield return new WaitForSeconds(0.9f);
            if (servedIceCream != null)
            {
                CustomerWalker eater = companion != null && currentEncounter.companionEats ? companion : walker;
                yield return eater.Take(servedIceCream);
                yield return eater.Taste();
            }
            yield return new WaitForSeconds(0.3f);
        }
        else
        {
            BreakStreak();
            if (desiredRecipe.wrongResponseLines.Length > 0)
            {
                string line = desiredRecipe.wrongResponseLines[Random.Range(0, desiredRecipe.wrongResponseLines.Length)];
                typewriter.ShowDialogue(line);            
            }
            AudioManager.Instance.Play("Fail");
            Haptics.Error();
            walker.Disagree();
            yield return new WaitForSeconds(0.5f);
            yield return PushBack();
            yield return new WaitForSeconds(1.8f);
        }

        GameObject boughtIceCream = correct ? servedIceCream : null;
        if (correct) servedIceCream = null; // It belongs to the guest now
        DayManager.Instance.CustomerServed();
        WalkAway(boughtIceCream);
    }

    // From here on the order contains what the player picked. Returns how many of the picks fit, 0 to 1.
    private float AddPickedFlavors(IceCreamStack stack)
    {
        if (desiredRecipe.freeScoops == 0) return 1f;

        List<IceCreamIngredient> picked = stack.GetChosenFlavors(desiredRecipe);
        desiredRecipe.flavors.AddRange(picked);
        desiredRecipe.freeScoops = 0;
        foreach (IceCreamIngredient flavor in picked) desiredRecipe.price += flavor.price;

        int fitting = picked.FindAll(f => f.group == desiredRecipe.freeGroup).Count;
        desiredRecipe.correctResponseLines = fitting == picked.Count ? goodPickLines : fitting > 0 ? mixedPickLines : poorPickLines;
        return picked.Count > 0 ? (float)fitting / picked.Count : 0f;
    }

    // Writes down what worked. Returns true if there was a favorite of the day in it.
    private bool NoticeFavorites()
    {
        bool hasFavorite = false;
        foreach (IceCreamIngredient flavor in desiredRecipe.flavors) hasFavorite |= FlavorNotebook.Notice(flavor, true);
        return hasFavorite;
    }

    private IEnumerator SlideOver()
    {
        if (servedIceCream == null) yield break;

        AudioManager.Instance.Play("Slide");
        Haptics.Soft();
        walker.LookAt(servedIceCream.transform);
        if (companion != null) companion.LookAt(servedIceCream.transform);
        Transform iceCream = servedIceCream.transform;
        Vector3 start = iceCream.position;
        Vector3 end = transform.position + handOverOffset;
        end.y = start.y;

        for (float t = 0f; t < 1f; t += Time.deltaTime / slideTime)
        {
            float easeT = 1f - Mathf.Pow(1f - t, 3f);
            iceCream.position = Vector3.Lerp(start, end, easeT);
            // Leans back while it is fast, and swings forward when it stops
            iceCream.rotation = Quaternion.AngleAxis(Mathf.Sin(t * Mathf.PI * 2f) * 9f, Vector3.Cross(end - start, Vector3.up));
            yield return null;
        }
        iceCream.SetPositionAndRotation(end, Quaternion.identity);
    }

    // The wrong ice cream goes back
    private IEnumerator PushBack()
    {
        if (servedIceCream == null) yield break;

        AudioManager.Instance.Play("Slide", 0.85f);
        Transform iceCream = servedIceCream.transform;
        Vector3 start = iceCream.position;
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.7f)
        {
            iceCream.position = start + new Vector3(-0.35f, 0f, -0.25f) * (1f - Mathf.Pow(1f - t, 3f));
            iceCream.localScale = Vector3.one * (1f - Mathf.Pow(t, 6f));
            yield return null;
        }
        Destroy(servedIceCream);
    }

    void OnDestroy()
    {
        if (servedIceCream != null) Destroy(servedIceCream);
    }

    private void ReportTasks(float patienceLeft, int tip)
    {
        TaskManager tasks = TaskManager.Instance;
        tasks.ReportProgress(TaskGoalType.ServeInARow, 1);
        tasks.ReportProgress(TaskGoalType.ServeScoops, desiredRecipe.flavors.Count);
        if (desiredRecipe.flavors.Count >= 3) tasks.ReportProgress(TaskGoalType.ServeTripleScoops, 1);
        if (patienceLeft > 0.5f) tasks.ReportProgress(TaskGoalType.ServeFast, 1);
        if (tip > 0) tasks.ReportProgress(TaskGoalType.EarnTips, tip);

        foreach (IceCreamIngredient flavor in desiredRecipe.flavors) tasks.ReportProgress(TaskGoalType.ServeIngredient, 1, flavor);
        foreach (IceCreamIngredient topping in new HashSet<IceCreamIngredient>(desiredRecipe.toppings))
        {
            tasks.ReportProgress(TaskGoalType.ServeIngredient, 1, topping);
            tasks.ReportProgress(TaskGoalType.ServeToppings, 1);
        }
    }

    private void BreakStreak()
    {
        rightOrdersInARow = 0;
        TaskManager.Instance.ReportMistake();
    }

    private IEnumerator LeaveAngry()
    {
        orderHandled = true;
        BreakStreak();
        if (DaySummary.Instance != null) DaySummary.Instance.ReportCustomer(false, null);
        Haptics.Error();
        
        if (Buttons.Instance != null && Buttons.Instance.IsAtPrepStation)
        {
            Buttons.Instance.RotateCamera180(); 
            yield return new WaitForSeconds(0.3f);
        }

        if (PatienceUIManager.Instance != null) 
        {
            PatienceUIManager.Instance.HideSlider();
            PatienceUIManager.Instance.SwitchServeUI(); 
        }

        if (outOfPatienceLines.Length > 0)
        {
            string line = outOfPatienceLines[Random.Range(0, outOfPatienceLines.Length)];
            typewriter.ShowDialogue(line);
        }
        
        AudioManager.Instance.Play("Fail");
        walker.Disagree();

        yield return new WaitForSeconds(3f);
        DayManager.Instance.CustomerServed(); 
        WalkAway(null);
    }

    // From here on they are only a guest
    private void WalkAway(GameObject boughtIceCream)
    {
        speechBubble.SetActive(false);
        talkingCustomer = null;
        if (companion != null) GuestManager.Instance.SendOffTogether(walker, companion, boughtIceCream, currentEncounter.companionEats);
        else GuestManager.Instance.SendOff(walker, boughtIceCream);
        Destroy(this);
    }
    
    // Two soft bounces, the second one is smaller
    IEnumerator HappyHop()
    {
        float yStart = transform.position.y;
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.7f)
        {
            float height = t < 0.55f ? 0.085f * Mathf.Sin(t / 0.55f * Mathf.PI) : 0.045f * Mathf.Sin((t - 0.55f) / 0.45f * Mathf.PI);
            transform.position = new Vector3(transform.position.x, yStart + height, transform.position.z);
            yield return null;
        }
        transform.position = new Vector3(transform.position.x, yStart, transform.position.z);
    }

    public void RestorePatience(float amount)
    {
        if (orderHandled) return;
        currentPatience += amount;
        if (currentPatience > maxPatience) currentPatience = maxPatience;
    }
    
    // What belongs on the ice cream gets a color, so nobody has to search for it. Flavors are written like on their cards.
    private string MarkOrder(string line)
    {
        List<string> flavors = desiredRecipe.flavors.ConvertAll(f => f.ingredientName);
        if (!string.IsNullOrEmpty(desiredRecipe.recipeName)) flavors.Add(desiredRecipe.recipeName);

        List<string> words = new List<string>(flavors);
        foreach (IceCreamIngredient part in new List<IceCreamIngredient>(desiredRecipe.toppings) { desiredRecipe.baseCone })
        {
            if (part == null) continue;
            words.Add(part.ingredientName);
            if (!string.IsNullOrEmpty(part.singularName)) words.Add(part.singularName);
        }
        if (desiredRecipe.freeScoops > 0) words.Add("something " + CustomerSpawner.Instance.groupWords[(int)desiredRecipe.freeGroup]);
        words.Sort((a, b) => b.Length.CompareTo(a.Length));

        const string Amount = @"\b(?:one|two|three|four|five|six)";
        string pattern = $@"(?:{Amount} )?\b(?:{string.Join("|", words.ConvertAll(Regex.Escape))})\b|{Amount} scoops?\b|\bone(?= of\b)";
        string color = ColorUtility.ToHtmlStringRGB(orderColor);

        return Regex.Replace(line, pattern, match =>
        {
            string text = match.Value;
            bool startsSentence = match.Index == 0 || ".!?\"".IndexOf(line[Mathf.Max(0, match.Index - 2)]) >= 0;
            if (!flavors.Exists(text.EndsWith)) text = startsSentence ? text[0] + text.Substring(1).ToLower() : text.ToLower();
            return $"<color=#{color}>{text}</color>";
        }, RegexOptions.IgnoreCase);
    }

    private IEnumerator PlayOrderDialogue(string line)
    {
        line = MarkOrder(line);
        typewriter.ShowDialogue(line);
        
        // Wait for typing to finish OR for a screen tap to skip it
        while (typewriter.isTyping)
        {
            if (Input.GetMouseButtonDown(0))
            {
                typewriter.SkipTyping();
                yield return null; 
                break;
            }
            yield return null;
        }

        if (!DialogueTypewriter.IsOn) yield return new WaitForSeconds(typewriter.TypingTime); // Reading takes just as long without the typing

        // Only start the timer AFTER they finish talking!
        StartCoroutine(StartPatienceTimer());
    }
}