using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Every morning the player decides which flavors come out of the freezer and onto the counter.
// Drag a card onto the counter, or tap it. Tubs on the counter can be dragged around, back into the freezer, or tapped.
public class PackingUI : MonoBehaviour
{
    public static PackingUI Instance;

    [Header("UI")]
    public GameObject panel;
    public RectTransform freezer;
    public Transform cardParent;
    public FlavorCard cardPrefab;
    public Image dragged;
    public TMP_Text counterText;
    public RectTransform counterPill;
    public Button readyButton;
    public RectTransform topRow;

    [Header("Camera")]
    public Camera view;
    public float glideTime = 0.6f;

    [Header("Counter")]
    public Color matHighlight = new Color(1f, 0.85f, 0.45f);

    public bool IsOpen { get; private set; } = false;
    public bool CanPack => IsOpen && isReady;
    public bool HasSwapped { get; private set; } = false; // For the tutorial
    public IReadOnlyList<FlavorCard> Cards => cards;

    private const string PackedKey = "Town_PackedDay";
    private const float DragDistance = 0.025f; // Share of the screen height, less is a tap

    private readonly List<FlavorCard> cards = new List<FlavorCard>();
    private bool isReady = false;
    private bool isDone = false;
    private IngredientDispenser held;
    private bool isFromCounter = false;
    private bool isDragging = false;
    private Vector2 pressPosition;
    private int highlighted = -1;
    private Vector2 freezerPosition;
    private Vector2 topPosition;
    private Vector2 pillPosition;
    private Coroutine pillShake;
    private MaterialPropertyBlock block;

    void Awake()
    {
        Instance = this;
        block = new MaterialPropertyBlock();
        freezerPosition = freezer.anchoredPosition;
        topPosition = topRow.anchoredPosition;
        pillPosition = counterPill.anchoredPosition;
        dragged.gameObject.SetActive(false);
        panel.SetActive(false);
    }

    // The counter only has to be packed if there is something to choose
    public bool IsNeeded => TownCalendar.Instance.IsOn && FlavorShelf.Instance.OwnedCount > FlavorShelf.Instance.Capacity
                            && PlayerPrefs.GetInt(PackedKey, 0) != DayManager.Instance.currentDay;

    public IEnumerator Run(Camera cam)
    {
        IsOpen = true;
        isDone = isReady = HasSwapped = false;
        panel.SetActive(true);
        BuildCards();
        Refresh();

        if (PersistentUIController.Instance != null) PersistentUIController.Instance.HideUI();
        StartCoroutine(PanelMotion.Slide(topRow, topPosition + Vector2.up * 500f, topPosition, glideTime));
        StartCoroutine(PanelMotion.Slide(freezer, freezerPosition + Vector2.down * 700f, freezerPosition, glideTime));
        for (int i = 0; i < cards.Count; i++) StartCoroutine(PanelMotion.Pop(cards[i].body, 0.25f + i * 0.035f, 0.3f));

        Vector3 startPosition = cam.transform.position;
        Quaternion startRotation = cam.transform.rotation;
        float startView = cam.fieldOfView;
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / glideTime)
        {
            float easeT = 1f - Mathf.Pow(1f - t, 3f);
            cam.transform.SetPositionAndRotation(Vector3.Lerp(startPosition, view.transform.position, easeT), Quaternion.Slerp(startRotation, view.transform.rotation, easeT));
            cam.fieldOfView = Mathf.Lerp(startView, view.fieldOfView, easeT);
            yield return null;
        }
        cam.transform.SetPositionAndRotation(view.transform.position, view.transform.rotation);
        cam.fieldOfView = view.fieldOfView;

        isReady = true;
        yield return new WaitUntil(() => isDone);
        isReady = false;

        PlayerPrefs.SetInt(PackedKey, DayManager.Instance.currentDay);
        PlayerPrefs.Save();
        if (PersistentUIController.Instance != null) PersistentUIController.Instance.ShowUI();
        StartCoroutine(PanelMotion.Slide(topRow, topPosition, topPosition + Vector2.up * 500f, 0.3f));
        yield return PanelMotion.Slide(freezer, freezerPosition, freezerPosition + Vector2.down * 700f, 0.3f);
        panel.SetActive(false);
        IsOpen = false;
    }

    // The button in the corner
    public void Done()
    {
        if (!isReady || isDone) return;
        AudioManager.Instance.Play("Success");
        Haptics.Success();
        isDone = true;
        TutorialManager.Instance.PackingIsDone();
    }

    private void BuildCards()
    {
        foreach (FlavorCard card in cards) Destroy(card.gameObject);
        cards.Clear();
        NotebookUI notebook = NotebookUI.Instance;
        foreach (IngredientDispenser tub in FlavorShelf.Instance.tubs)
        {
            if (!tub.IsUnlocked) continue;
            FlavorCard card = Instantiate(cardPrefab, cardParent);
            int group = (int)tub.ingredient.group;
            card.Show(tub, notebook.groupTitles[group], notebook.groupColors[group]);
            cards.Add(card);
        }
    }

    private void Refresh()
    {
        FlavorShelf shelf = FlavorShelf.Instance;
        foreach (FlavorCard card in cards) card.Refresh();
        counterText.text = $"On the counter: {shelf.Count} / {shelf.Capacity}";
        readyButton.interactable = shelf.Count >= shelf.minFlavors;
    }

    // --- DRAGGING ---

    void Update()
    {
        if (!isReady || isDone || NoticeBoardUI.Instance.IsOpen || NotebookUI.Instance.IsOpen)
        {
            if (held != null) LetGo();
            return;
        }

        if (Input.GetMouseButtonDown(0)) Press(Input.mousePosition);
        else if (held != null && Input.GetMouseButton(0)) Move(Input.mousePosition);
        else if (held != null) Release(Input.mousePosition);
    }

    private void Press(Vector2 finger)
    {
        FlavorCard card = cards.Find(c => RectTransformUtility.RectangleContainsScreenPoint(c.body, finger));
        if (card != null)
        {
            held = card.Tub;
            isFromCounter = false;
        }
        else if (!IsOverUI(finger) && Physics.Raycast(Camera.main.ScreenPointToRay(finger), out RaycastHit hit, 20f) && hit.collider.TryGetComponent(out IngredientDispenser tub)
                 && tub.ingredient.type == IngredientType.Flavor)
        {
            held = tub;
            isFromCounter = true;
        }
        pressPosition = finger;
        isDragging = false;
    }

    private void Move(Vector2 finger)
    {
        if (!isDragging && Vector2.Distance(finger, pressPosition) > Screen.height * DragDistance)
        {
            isDragging = true;
            dragged.sprite = held.ingredient.icon;
            dragged.gameObject.SetActive(true);
            StartCoroutine(PanelMotion.Pop(dragged.transform, 0f, 0.2f));
            AudioManager.Instance.Play("ButtonPop", 1.1f);
            Haptics.Light();
        }
        if (!isDragging) return;

        dragged.transform.position = finger + Vector2.up * Screen.height * 0.04f; // Not hidden under the finger
        Highlight(IsOverFreezer(finger) ? -1 : NearestPlace(finger));
    }

    private void Release(Vector2 finger)
    {
        FlavorShelf shelf = FlavorShelf.Instance;
        IngredientDispenser tub = held;
        bool wasDragging = isDragging;
        bool wasFromCounter = isFromCounter;
        LetGo();

        if (!wasDragging) Toggle(tub);
        else if (IsOverFreezer(finger))
        {
            if (wasFromCounter) PutAway(tub);
        }
        else
        {
            int place = NearestPlace(finger);
            IngredientDispenser other = shelf.TubAt(place);
            if (other == tub) return;
            HasSwapped |= other != null && !shelf.IsOnCounter(tub.ingredient);
            shelf.PlaceAt(tub, place);
            Land(tub);
        }
    }

    private void Toggle(IngredientDispenser tub)
    {
        FlavorShelf shelf = FlavorShelf.Instance;
        if (shelf.IsOnCounter(tub.ingredient)) PutAway(tub);
        else if (shelf.PutOut(tub)) Land(tub);
        else
        {
            AudioManager.Instance.Play("Fail");
            Haptics.Error();
            counterText.text = "Full! Drag it onto a tub to swap.";
            if (pillShake != null) StopCoroutine(pillShake);
            counterPill.anchoredPosition = pillPosition;
            pillShake = StartCoroutine(PanelMotion.Shake(counterPill));
        }
    }

    private void Land(IngredientDispenser tub)
    {
        tub.DropIn();
        AudioManager.Instance.Play("ButtonPop");
        Haptics.Medium();
        Refresh();
    }

    private void PutAway(IngredientDispenser tub)
    {
        FlavorShelf.Instance.PutAway(tub);
        AudioManager.Instance.Play("ButtonPop", 0.85f);
        Haptics.Light();
        Refresh();
    }

    private void LetGo()
    {
        held = null;
        isDragging = false;
        dragged.gameObject.SetActive(false);
        Highlight(-1);
    }

    private int NearestPlace(Vector2 finger)
    {
        FlavorShelf shelf = FlavorShelf.Instance;
        int nearest = 0;
        float best = float.MaxValue;
        for (int i = 0; i < shelf.Capacity; i++)
        {
            float distance = Vector2.Distance(finger, Camera.main.WorldToScreenPoint(shelf.PlacePosition(i)));
            if (distance >= best) continue;
            best = distance;
            nearest = i;
        }
        return nearest;
    }

    private void Highlight(int place)
    {
        if (place == highlighted) return;
        Renderer[] mats = FlavorShelf.Instance.mats;
        if (highlighted >= 0) mats[highlighted].SetPropertyBlock(null);
        highlighted = place;
        if (place < 0) return;
        block.SetColor("_BaseColor", matHighlight);
        mats[place].SetPropertyBlock(block);
        Haptics.Tick();
    }

    private bool IsOverFreezer(Vector2 finger) => RectTransformUtility.RectangleContainsScreenPoint(freezer, finger);

    private static bool IsOverUI(Vector2 finger)
    {
        List<RaycastResult> hits = new List<RaycastResult>();
        EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = finger }, hits);
        return hits.Count > 0;
    }
}
