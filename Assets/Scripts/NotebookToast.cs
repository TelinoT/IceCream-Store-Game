using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

// Slides in for a moment when something new was written into the notebook
public class NotebookToast : MonoBehaviour
{
    public static NotebookToast Instance;

    public RectTransform banner;
    public FlavorHeart flavorHeart;
    public TMP_Text text;
    public float duration = 2.6f;
    public Vector2 hiddenOffset = new Vector2(-600f, 0f);

    private readonly Queue<(TownEvent entry, IceCreamIngredient flavor)> waiting = new Queue<(TownEvent, IceCreamIngredient)>();
    private Vector2 position;
    private bool isShowing = false;

    void Awake()
    {
        Instance = this;
        position = banner.anchoredPosition;
        banner.gameObject.SetActive(false);
    }

    public void Show(TownEvent entry, IceCreamIngredient flavor)
    {
        waiting.Enqueue((entry, flavor));
        if (!isShowing) StartCoroutine(ShowRoutine());
    }

    private IEnumerator ShowRoutine()
    {
        isShowing = true;
        yield return new WaitForSecondsRealtime(0.8f); // The customer talks first
        while (waiting.Count > 0)
        {
            (TownEvent entry, IceCreamIngredient flavor) = waiting.Dequeue();
            text.text = $"New in your notebook!\n<size=80%>{entry.title}: {flavor.ingredientName}</size>";
            flavorHeart.Show(flavor, true);
            banner.gameObject.SetActive(true);
            StartCoroutine(flavorHeart.DrawHeart(0.45f));
            yield return PanelMotion.Slide(banner, position + hiddenOffset, position);
            yield return new WaitForSecondsRealtime(duration);
            yield return PanelMotion.Slide(banner, position, position + hiddenOffset, 0.3f);
            banner.gameObject.SetActive(false);
        }
        isShowing = false;
    }
}
