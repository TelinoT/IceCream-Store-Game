using TMPro;
using UnityEngine;
using UnityEngine.UI;

// One thing in the shop: a perk, a flavor or a topping
public class UpgradeCard : MonoBehaviour
{
    public Button cardButton;
    [Tooltip("Everything on the card, this bounces when something is bought")]
    public Transform body;
    public Image picture;
    [Tooltip("The round shape behind the picture of perks and toppings")]
    public Image pictureBack;
    public Color perkColor = new Color(0.42f, 0.76f, 0.63f);
    public Color toppingColor = new Color(0.93f, 0.6f, 0.57f);
    public TMP_Text nameText;
    [Tooltip("The kind of flavor, or how far a perk is")]
    public TMP_Text kindText;
    [Tooltip("Flavors have none")]
    public TMP_Text descriptionText;
    public PriceButton buyButton;
    [Tooltip("Instead of the button once there is nothing left to buy")]
    public GameObject owned;
    public TMP_Text ownedText;
    [Tooltip("Instead of the button until the player has the right level")]
    public TMP_Text lockedText;
    public Color lockedColor = new Color(0.85f, 0.79f, 0.71f);

    private UpgradeData upgrade;
    private IceCreamIngredient ingredient;
    private bool isFlavor;

    // The ingredient is what gets unlocked, empty for perks
    public void Setup(UpgradeData newUpgrade, IceCreamIngredient newIngredient)
    {
        upgrade = newUpgrade;
        ingredient = newIngredient;
        isFlavor = ingredient != null && ingredient.type == IngredientType.Flavor;
        nameText.text = upgrade.displayName;
        if (descriptionText != null) descriptionText.text = upgrade.description;
        Refresh();
    }

    public static bool IsDone(UpgradeData upgrade)
    {
        return UpgradeManager.Instance.GetUpgradeLevel(upgrade.upgradeID) >= (upgrade.isOneTimeUnlock ? 1 : upgrade.maxLevel);
    }

    public void Refresh()
    {
        bool isDone = IsDone(upgrade);
        bool isLocked = !isDone && LevelManager.Instance.currentLevel < upgrade.requiredLevel;

        // Locked flavors are only an outline
        picture.sprite = isFlavor && !isLocked ? ingredient.icon : upgrade.icon;
        if (isFlavor) picture.color = isLocked ? lockedColor : Color.white;
        else pictureBack.color = isLocked ? lockedColor : upgrade.category == UpgradeCategory.Topping ? toppingColor : perkColor;

        if (isFlavor)
        {
            NotebookUI notebook = NotebookUI.Instance;
            kindText.text = $"{notebook.groupTitles[(int)ingredient.group]}  +{Money.Text(ingredient.price)}";
            kindText.color = notebook.groupColors[(int)ingredient.group];
        }
        else kindText.text = GetProgress();

        owned.SetActive(isDone);
        if (isDone) ownedText.text = GetOwnedText();

        lockedText.gameObject.SetActive(isLocked);
        if (isLocked) lockedText.text = $"From level {upgrade.requiredLevel}";

        if (isDone || isLocked) buyButton.gameObject.SetActive(false);
        else
        {
            int price = upgrade.isOneTimeUnlock ? upgrade.baseCost : UpgradeManager.Instance.GetNextLevelCost(upgrade);
            buyButton.ShowPrice(price, EconomyManager.Instance.coins >= price);
        }
    }

    private string GetProgress()
    {
        // What customers pay for it
        if (ingredient != null) return $"+{Money.Text(ingredient.price)}{(ingredient.interactionType == ToppingInteraction.PlaceFree ? " each" : "")}";
        if (upgrade.category == UpgradeCategory.Flavor) return $"{FlavorShelf.Instance.Capacity} places now";
        return $"{UpgradeManager.Instance.GetUpgradeLevel(upgrade.upgradeID)} of {upgrade.maxLevel}";
    }

    private string GetOwnedText()
    {
        if (!upgrade.isOneTimeUnlock) return "All done";
        return isFlavor && !FlavorShelf.Instance.IsOnCounter(ingredient) ? "In your freezer" : "On your counter";
    }
}
