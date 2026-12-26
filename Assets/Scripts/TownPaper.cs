using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// One piece of paper on the notice board, or one entry in the notebook
public class TownPaper : MonoBehaviour
{
    public Image icon;
    public TMP_Text title;
    public TMP_Text text; // The notebook has none
    public FlavorHeart[] hearts;

    public void Show(TownEvent entry)
    {
        gameObject.SetActive(true);
        icon.sprite = entry.icon;
        icon.color = entry.color;
        title.text = entry.title;
        if (text != null) text.text = entry.notice;

        for (int i = 0; i < hearts.Length; i++)
        {
            if (i < entry.favorites.Count) hearts[i].Show(entry.favorites[i], FlavorNotebook.IsKnown(entry, entry.favorites[i]));
            else hearts[i].gameObject.SetActive(false);
        }
    }

    public void ShowNote(Sprite sprite, Color color, string heading, string note, List<IceCreamIngredient> flavors = null)
    {
        gameObject.SetActive(true);
        icon.sprite = sprite;
        icon.color = color;
        title.text = heading;
        if (text != null) text.text = note;
        for (int i = 0; i < hearts.Length; i++)
        {
            if (flavors != null && i < flavors.Count) hearts[i].Show(flavors[i], true);
            else hearts[i].gameObject.SetActive(false);
        }
    }
}
