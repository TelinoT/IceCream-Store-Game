using TMPro;
using UnityEngine;
using UnityEngine.UI;

// One flavor in the notebook: how good the player is at it, and what they wrote down about it
public class MasteryEntry : MonoBehaviour
{
    public Image icon;
    public GameObject unknown;
    public TMP_Text nameText;
    public TMP_Text titleText;
    public TMP_Text noteText;
    public GameObject bar;
    public RectTransform fill;
    public TMP_Text countText;
    public float nameHeight = 72f;

    public void Show(IngredientDispenser tub)
    {
        gameObject.SetActive(true);
        IceCreamIngredient flavor = tub.ingredient;
        bool isOwned = tub.IsUnlocked;
        int level = FlavorMastery.Level(flavor);
        bool isDone = FlavorMastery.IsSignature(flavor);

        icon.sprite = flavor.icon;
        icon.enabled = isOwned;
        unknown.SetActive(!isOwned);
        nameText.text = isOwned ? flavor.ingredientName : "Not yet...";
        nameText.rectTransform.anchoredPosition = new Vector2(nameText.rectTransform.anchoredPosition.x, isOwned ? nameHeight : 4f); // Next to the question mark
        titleText.text = isOwned ? FlavorMastery.Titles[level] : "";
        noteText.text = !isOwned ? "" : level == 0 ? "You haven't written anything here yet. Sell a few more scoops!" : flavor.masteryNote;

        bar.SetActive(isOwned);
        fill.anchorMax = new Vector2(Mathf.Max(0.06f, FlavorMastery.Progress(flavor)), 1f);
        int scoops = FlavorMastery.Scoops(flavor);
        string bonus = FlavorMastery.BonusOf(flavor) > 0 ? "   +" + Money.Text(FlavorMastery.BonusOf(flavor)) : "";
        countText.text = !isOwned ? "" : (isDone ? scoops + " scoops" : scoops + " / " + FlavorMastery.Goals[level] + " scoops") + bonus;
    }
}
