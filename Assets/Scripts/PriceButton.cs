using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The green button with a coin and a number on it. Beige while it can't be used
public class PriceButton : MonoBehaviour
{
    public Button button;
    public TMP_Text text;
    public Shadow edge;

    [Header("Can Be Used")]
    public Color color = new Color(0.42f, 0.76f, 0.63f);
    public Color edgeColor = new Color(0.31f, 0.64f, 0.51f);
    public Color textColor = Color.white;

    [Header("Can't Be Used")]
    public Color offColor = new Color(0.91f, 0.87f, 0.82f);
    public Color offEdgeColor = new Color(0.85f, 0.79f, 0.72f);
    public Color offTextColor = new Color(0.63f, 0.55f, 0.48f, 0.8f);

    public void ShowPrice(int price, bool canUse) => Show(Money.Price(price), canUse);

    public void Show(string label, bool canUse)
    {
        gameObject.SetActive(true);
        text.text = label;
        text.color = canUse ? textColor : offTextColor;
        button.interactable = canUse;
        button.image.color = canUse ? color : offColor;
        edge.effectColor = canUse ? edgeColor : offEdgeColor;
    }
}
