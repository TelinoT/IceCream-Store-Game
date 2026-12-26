using TMPro;
using UnityEngine;
using UnityEngine.UI;

// One flavor in the freezer of the packing screen
public class FlavorCard : MonoBehaviour
{
    public RectTransform body;
    public Image icon;
    public TMP_Text nameText;
    public TMP_Text groupText;
    [Tooltip("The player knows that people love it on a day like this")]
    public GameObject heart;
    [Tooltip("One of today's tasks is about it")]
    public GameObject taskMark;
    public GameObject onCounterMark;
    public CanvasGroup look;

    public IngredientDispenser Tub { get; private set; }

    public void Show(IngredientDispenser tub, string group, Color groupColor)
    {
        Tub = tub;
        icon.sprite = tub.ingredient.icon;
        nameText.text = tub.ingredient.ingredientName;
        groupText.text = group;
        groupText.color = groupColor;
        heart.SetActive(FlavorNotebook.IsKnownToday(tub.ingredient));
        taskMark.SetActive(TaskManager.Instance.IsWantedToday(tub.ingredient));
        Refresh();
    }

    public void Refresh()
    {
        bool isOnCounter = FlavorShelf.Instance.IsOnCounter(Tub.ingredient);
        onCounterMark.SetActive(isOnCounter);
        look.alpha = isOnCounter ? 0.55f : 1f;
    }
}
