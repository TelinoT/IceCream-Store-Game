using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Perks, Flavors or Toppings on the left side of the shop. The open one looks like a part of the page next to it
public class ShopTab : MonoBehaviour
{
    public UpgradeCategory category;
    public Image back;
    public Image icon;
    public TMP_Text label;
    [Tooltip("Pictures that already have their own colors stay as they are")]
    public bool colorsIcon = true;

    [Header("Look")]
    public float width = 296f;
    public float selectedWidth = 324f;
    public Color color = new Color(0.87f, 0.78f, 0.64f);
    public Color selectedColor = new Color(1f, 0.98f, 0.94f);
    public Color textColor = new Color(0.49f, 0.38f, 0.32f);
    public Color selectedTextColor = new Color(0.85f, 0.41f, 0.37f);

    public void SetSelected(bool isSelected)
    {
        RectTransform rect = (RectTransform)transform;
        rect.sizeDelta = new Vector2(isSelected ? selectedWidth : width, rect.sizeDelta.y);
        back.color = isSelected ? selectedColor : color;
        label.color = isSelected ? selectedTextColor : textColor;
        if (colorsIcon) icon.color = label.color;
        else icon.color = new Color(1f, 1f, 1f, isSelected ? 1f : 0.75f);
    }
}
