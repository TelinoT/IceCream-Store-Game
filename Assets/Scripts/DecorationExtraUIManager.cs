using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using System.Collections.Generic;

// The decoration shop is one path: area (left) -> place (top row) -> decoration (cards) -> color (on the open card)
public class DecorationExtraUIManager : MonoBehaviour
{
    public Transform scrollViewContent;
    public DecorationCard cardPrefab;
    public DecorationCategory currentCategory;
    public DecorationUIManager uiManager;

    [System.Serializable]
    public class AreaButton
    {
        public DecorationCategory category;
        public Button button;
    }

    [Header("Areas and Places")]
    public AreaButton[] areaButtons;
    public Button placeButtonPrefab;
    public Transform placeButtonParent;
    public Color normalButtonColor = new Color(0.44f, 0.76f, 0.62f);
    public Color normalTextColor = new Color(0.18f, 0.29f, 0.25f);
    public Color selectedButtonColor = Color.white;
    public Color selectedTextColor = new Color(0.25f, 0.6f, 0.47f);

    [Header("Arrow")]
    [Tooltip("Points at the open place in the shop, until the player tries something on")]
    public RectTransform arrow;

    private readonly List<DecorationCard> cards = new List<DecorationCard>();
    private readonly Dictionary<DecorationSpot, Button> placeButtons = new Dictionary<DecorationSpot, Button>();

    private DecorationSpot openSpot = null;    // The place that is being decorated right now
    private DecorationSpot previewSpot = null; // The spot where something is shown that isn't really placed there
    private DecorationCard selectedCard = null;

    private Coroutine slideRoutine = null;
    private Coroutine popRoutine = null;
    private Transform poppingObject = null;
    private Vector3 poppingScale;

    private ShopDecorator Decorator => ShopDecorator.Instance;
    private int Discount => Mathf.RoundToInt(UpgradeManager.Instance.GetCurrentStatValueByID("deco_discount")); // --- PERK: Interior Designer ---

    public void Setup()
    {
        ShowCategory(currentCategory);
    }

    public void ShowWallLeft()  => ShowCategory(DecorationCategory.WallLeft);
    public void ShowCounter()   => ShowCategory(DecorationCategory.Counter);
    public void ShowWallRight() => ShowCategory(DecorationCategory.WallRight);
    public void ShowWallFront() => ShowCategory(DecorationCategory.WallFront);
    public void ShowFloor()     => ShowCategory(DecorationCategory.Floor);
    public void ShowTables()    => ShowCategory(DecorationCategory.Tables);
    public void ShowPaint()     => ShowCategory(DecorationCategory.Paint);
    public void ShowServing()   => ShowCategory(DecorationCategory.Serving);

    public void ShowCategory(DecorationCategory category)
    {
        currentCategory = category;
        foreach (AreaButton area in areaButtons) SetSelected(area.button, area.category == category);

        foreach (Button button in placeButtons.Values) Destroy(button.gameObject);
        placeButtons.Clear();

        DecorationSpot firstSpot = null;
        foreach (SpotMarker marker in Decorator.markers)
        {
            DecorationSpot spot = Decorator.Spots.Find(s => s.category == category && s.category == marker.category && s.name == marker.spot);
            if (spot == null) continue;

            Button button = Instantiate(placeButtonPrefab, placeButtonParent);
            button.GetComponentInChildren<TMP_Text>().text = string.IsNullOrEmpty(marker.label) ? marker.spot : marker.label;
            button.onClick.AddListener(() =>
            {
                AudioManager.Instance.Play("ButtonPop");
                OpenSpot(spot);
            });
            placeButtons.Add(spot, button);
            if (firstSpot == null) firstSpot = spot;
        }

        if (firstSpot != null) OpenSpot(firstSpot);
    }

    // Looks at the place and shows everything that can go there
    private void OpenSpot(DecorationSpot spot)
    {
        EndPreview();
        openSpot = spot;
        foreach (KeyValuePair<DecorationSpot, Button> pair in placeButtons) SetSelected(pair.Value, pair.Key == spot);
        ServingWare.ShowSample(spot.Surface);
        uiManager.LookAt(Decorator.GetMarker(spot));
        ShowCards();
    }

    private void SetSelected(Button button, bool isSelected)
    {
        button.image.color = isSelected ? selectedButtonColor : normalButtonColor;
        button.GetComponentInChildren<TMP_Text>().color = isSelected ? selectedTextColor : normalTextColor;
    }

    // --- CARDS ---

    private void ShowCards()
    {
        selectedCard = null;
        if (slideRoutine != null) StopCoroutine(slideRoutine);
        slideRoutine = null;
        foreach (DecorationCard card in cards) Destroy(card.gameObject);
        cards.Clear();

        DecorationSpot spot = openSpot;
        foreach (DecorationObject decoration in spot.options)
        {
            DecorationCard card = Instantiate(cardPrefab, scrollViewContent);
            card.Setup(decoration, c => Tap(spot, c), (c, style) => Select(spot, c, style), c => Buy(spot, c), c => Place(spot, c));
            cards.Add(card);
        }

        scrollViewContent.GetComponentInParent<ScrollRect>().horizontalNormalizedPosition = 0f;
        RefreshCards();
    }

    // The selected card slides open to show its colors, the others close. Scrolls along so the open card is always fully visible
    private void SlideCards()
    {
        if (slideRoutine != null) StopCoroutine(slideRoutine);
        slideRoutine = StartCoroutine(SlideCardsRoutine());
    }

    private IEnumerator SlideCardsRoutine()
    {
        ScrollRect scroll = scrollViewContent.GetComponentInParent<ScrollRect>();
        HorizontalLayoutGroup group = scrollViewContent.GetComponent<HorizontalLayoutGroup>();
        RectTransform content = (RectTransform)scrollViewContent;
        scroll.StopMovement();

        float[] startWidths = new float[cards.Count];
        float[] endWidths = new float[cards.Count];
        float x = group.padding.left;
        float endScroll = -content.anchoredPosition.x;
        float viewWidth = scroll.viewport.rect.width;
        for (int i = 0; i < cards.Count; i++)
        {
            startWidths[i] = cards[i].Width;
            endWidths[i] = cards[i] == selectedCard ? cards[i].OpenWidth : cards[i].closedWidth;
            if (cards[i] == selectedCard) endScroll = Mathf.Clamp(endScroll, x + endWidths[i] + group.spacing - viewWidth, x - group.spacing);
            x += endWidths[i] + group.spacing;
        }
        endScroll = Mathf.Clamp(endScroll, 0f, Mathf.Max(0f, x - group.spacing + group.padding.right - viewWidth));
        float startScroll = -content.anchoredPosition.x;

        float elapsed = 0f;
        while (elapsed < 0.25f)
        {
            elapsed += Time.unscaledDeltaTime;
            float easeT = 1f - Mathf.Pow(1f - Mathf.Clamp01(elapsed / 0.25f), 3f);
            for (int i = 0; i < cards.Count; i++) cards[i].SetWidth(Mathf.Lerp(startWidths[i], endWidths[i], easeT));
            LayoutRebuilder.ForceRebuildLayoutImmediate(content);
            content.anchoredPosition = new Vector2(-Mathf.Lerp(startScroll, endScroll, easeT), content.anchoredPosition.y);
            yield return null;
        }
        slideRoutine = null;
    }

    private void RefreshCards()
    {
        int coins = EconomyManager.Instance.coins;
        int discount = Discount;
        foreach (DecorationCard card in cards) card.Refresh(coins, discount, card == selectedCard);
    }

    // Opens the card, or closes its colors again if it's already open. What the player tries on stays in the shop.
    private void Tap(DecorationSpot spot, DecorationCard card)
    {
        if (card != selectedCard || !card.Decoration.HasStyles)
        {
            Select(spot, card, card.Style);
            return;
        }

        AudioManager.Instance.Play("ButtonPop");
        selectedCard = null;
        RefreshCards();
        SlideCards();
    }

    // Shows it in the shop, without buying or placing it
    private void Select(DecorationSpot spot, DecorationCard card, int style)
    {
        AudioManager.Instance.Play("ButtonPop");
        if (previewSpot != spot) EndPreview();
        previewSpot = spot;
        selectedCard = card;
        card.SetStyle(style);

        uiManager.LookAt(Decorator.GetMarker(spot));
        spot.Preview(card.Decoration, style);
        if (card.Decoration.surface == null) Pop(card.Decoration.transform);
        RefreshCards();
        SlideCards();
    }

    private void Buy(DecorationSpot spot, DecorationCard card)
    {
        if (!EconomyManager.Instance.TrySpendCoins(card.GetPrice(Discount)))
        {
            RefreshCards();
            return;
        }

        card.Decoration.SaveBought(card.Style);
        AudioManager.Instance.Play("BuyButton");
        if (PurchaseEffects.Instance != null) PurchaseEffects.Instance.Play((RectTransform)card.buyButton.transform, card.transform);
        PlaceSelected(spot, card);
    }

    private void Place(DecorationSpot spot, DecorationCard card)
    {
        AudioManager.Instance.Play("PutDown");
        if (card.Decoration.IsActive() && card.Decoration.SavedStyle == card.Style)
        {
            if (previewSpot != spot) EndPreview();
            previewSpot = null;
            StopPop();
            spot.Clear();
            RefreshCards();
            return;
        }
        PlaceSelected(spot, card);
    }

    private void PlaceSelected(DecorationSpot spot, DecorationCard card)
    {
        if (previewSpot != spot) EndPreview();
        previewSpot = null;
        selectedCard = card;

        uiManager.LookAt(Decorator.GetMarker(spot));
        spot.Place(card.Decoration, card.Style);
        if (card.Decoration.surface == null) Pop(card.Decoration.transform);
        RefreshCards();
        SlideCards();
    }

    // Puts back what was there before the player tried things out
    private void EndPreview()
    {
        StopPop();
        if (previewSpot != null) previewSpot.Restore(true);
        previewSpot = null;
        selectedCard = null;
    }

    // --- ARROW ---

    // The camera moves while the shop is open, so the arrow follows its place
    void LateUpdate()
    {
        SpotMarker marker = openSpot != null && previewSpot == null && openSpot.Placed == null ? Decorator.GetMarker(openSpot) : null;
        bool isVisible = marker != null && marker.zoom > 0f && arrow.parent.gameObject.activeInHierarchy;
        if (arrow.gameObject.activeSelf != isVisible) arrow.gameObject.SetActive(isVisible);
        if (!isVisible) return;

        Vector3 view = uiManager.gameplayCamera.WorldToViewportPoint(marker.position);
        Rect area = ((RectTransform)arrow.parent).rect;
        float bounce = Mathf.Abs(Mathf.Sin(Time.unscaledTime * 3.5f)) * 22f;
        arrow.anchoredPosition = new Vector2(view.x * area.width, view.y * area.height + bounce);
    }

    public void ExitShop()
    {
        EndPreview();
        openSpot = null;
        ServingWare.ShowSample(null);
        arrow.gameObject.SetActive(false);
    }

    // --- JUICE ---

    private void Pop(Transform target)
    {
        StopPop();
        poppingObject = target;
        poppingScale = target.localScale;
        popRoutine = StartCoroutine(PopRoutine());
    }

    private void StopPop()
    {
        if (popRoutine != null) StopCoroutine(popRoutine);
        popRoutine = null;
        if (poppingObject != null) poppingObject.localScale = poppingScale;
        poppingObject = null;
    }

    private IEnumerator PopRoutine()
    {
        float elapsed = 0f;
        while (elapsed < 0.3f)
        {
            elapsed += Time.unscaledDeltaTime;
            poppingObject.localScale = poppingScale * (1f + 0.15f * Mathf.Sin(Mathf.Clamp01(elapsed / 0.3f) * Mathf.PI));
            yield return null;
        }
        StopPop();
    }
}
