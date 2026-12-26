using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;
using System.Collections.Generic;

// One decoration in the decoration shop. Tapping it slides the card open, with a big round button for every color it comes in
public class DecorationCard : MonoBehaviour
{
    public Button cardButton;
    public Image iconImage;
    public TMP_Text nameText;
    public Button buyButton;
    public TMP_Text buyText;
    public Button placeButton;
    public TMP_Text placeText;
    [Tooltip("Check mark on the decoration that is in the shop right now")]
    public GameObject placedBadge;

    [Header("Colors")]
    [Tooltip("Tiny dots on the closed card that show which colors there are, they can't be tapped")]
    public Transform hintParent;
    public float hintScale = 0.3f;
    [Tooltip("Name of the selected color, shown on the open card instead of the dots")]
    public TMP_Text styleText;
    [Tooltip("The part that slides open")]
    public RectTransform swatchParent;
    public Button swatchPrefab;
    public LayoutElement layout;
    public float closedWidth = 275f;
    [Tooltip("Width of one column of colors, there are always two rows")]
    public float columnWidth = 106f;
    public float openPadding = 20f;
    public Color selectedCardColor = new Color(0.86f, 0.96f, 0.91f);

    public DecorationObject Decoration { get; private set; }
    public int Style { get; private set; }
    public float OpenWidth => closedWidth + (swatches.Count == 0 ? 0f : Mathf.Ceil(swatches.Count / 2f) * columnWidth + openPadding);
    public float Width => layout.preferredWidth;

    private readonly List<Transform> swatches = new List<Transform>();
    private Color normalCardColor;

    public void Setup(DecorationObject decoration, Action<DecorationCard> onTap, Action<DecorationCard, int> onSelect, Action<DecorationCard> onBuy, Action<DecorationCard> onPlace)
    {
        Decoration = decoration;
        Style = decoration.SavedStyle;
        normalCardColor = cardButton.image.color;

        nameText.text = decoration.DisplayName;
        if (decoration.uiIcon != null) iconImage.sprite = decoration.uiIcon;

        cardButton.onClick.AddListener(() => onTap(this));
        buyButton.onClick.AddListener(() => onBuy(this));
        placeButton.onClick.AddListener(() => onPlace(this));

        if (!decoration.HasStyles) return;
        for (int i = 0; i < decoration.styles.Length; i++)
        {
            int style = i;
            Button swatch = CreateSwatch(decoration.styles[i], swatchParent);
            swatch.onClick.AddListener(() => onSelect(this, style));
            swatches.Add(swatch.transform);

            Button hint = CreateSwatch(decoration.styles[i], hintParent);
            hint.transform.localScale = Vector3.one * hintScale;
            hint.transform.Find("Ring").gameObject.SetActive(false);
            foreach (Graphic graphic in hint.GetComponentsInChildren<Graphic>()) graphic.raycastTarget = false; // The tap goes to the card
            hint.enabled = false;
        }
        SetWidth(closedWidth);
    }

    private Button CreateSwatch(DecorationStyle style, Transform parent)
    {
        Button swatch = Instantiate(swatchPrefab, parent);
        swatch.transform.Find("Color").GetComponent<Image>().color = style.swatch;
        swatch.transform.Find("SecondColor").GetComponent<Image>().color = style.secondSwatch;
        return swatch;
    }

    public void SetWidth(float width)
    {
        layout.preferredWidth = width;
        float openness = swatches.Count == 0 ? 0f : Mathf.InverseLerp(closedWidth, OpenWidth, width);
        swatchParent.gameObject.SetActive(openness > 0.01f);
        swatchParent.localScale = new Vector3(openness, 1f, 1f);
    }

    public void SetStyle(int style)
    {
        Style = style;
    }

    // What the player still has to pay for the color that is selected
    public int GetPrice(int discount)
    {
        if (!Decoration.IsBought()) return Mathf.Max(0, Decoration.price - discount);
        return Decoration.IsStyleBought(Style) ? 0 : Decoration.stylePrice;
    }

    public void Refresh(int coins, int discount, bool isSelected)
    {
        bool isOwned = Decoration.IsStyleBought(Style);
        buyButton.gameObject.SetActive(!isOwned);
        placeButton.gameObject.SetActive(isOwned);

        if (!isOwned)
        {
            int price = GetPrice(discount);
            buyText.text = Decoration.IsBought() ? $"Color: {price}$" : $"Buy: {price}$";
            buyButton.interactable = coins >= price;
        }
        else
        {
            bool isPlaced = Decoration.IsActive() && Decoration.SavedStyle == Style;
            placeText.text = isPlaced ? "Put away" : "Place";
        }

        placedBadge.SetActive(Decoration.IsActive());

        bool showsColors = isSelected && Decoration.HasStyles;
        hintParent.gameObject.SetActive(!showsColors);
        styleText.gameObject.SetActive(showsColors);
        if (showsColors) styleText.text = Decoration.styles[Style].styleName;

        cardButton.image.color = isSelected ? selectedCardColor : normalCardColor;
        for (int i = 0; i < swatches.Count; i++)
        {
            swatches[i].Find("Ring").gameObject.SetActive(i == Style);
            swatches[i].localScale = Vector3.one * (i == Style ? 1.08f : 0.94f);
        }
    }
}
