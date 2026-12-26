using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// A flavor with a heart, or a question mark as long as the player hasn't found out about it
public class FlavorHeart : MonoBehaviour
{
    public Image icon;
    public GameObject unknown;
    public RectTransform heart;

    public void Show(IceCreamIngredient flavor, bool isKnown)
    {
        gameObject.SetActive(true);
        icon.sprite = flavor.icon;
        icon.enabled = isKnown;
        unknown.SetActive(!isKnown);
        heart.gameObject.SetActive(isKnown);
        heart.localScale = Vector3.one;
    }

    // The heart is drawn in a moment later
    public IEnumerator DrawHeart(float delay)
    {
        heart.gameObject.SetActive(true);
        heart.localScale = Vector3.zero;
        yield return new WaitForSecondsRealtime(delay);
        AudioManager.Instance.Play("ButtonPop", 1.25f);
        Haptics.Light();
        yield return PanelMotion.Pop(heart);
    }
}
