using System.Collections;
using TMPro;
using UnityEngine;

// Shows how many coins there are in the corner of the shops, and counts along when some are spent
public class CoinPill : MonoBehaviour
{
    public TMP_Text text;

    private float shown;
    private int target;

    void OnEnable()
    {
        target = EconomyManager.Instance.coins;
        shown = target;
        text.text = Money.Price(target);
        transform.localScale = Vector3.one;
    }

    void Update()
    {
        if (target != EconomyManager.Instance.coins)
        {
            target = EconomyManager.Instance.coins;
            StopAllCoroutines();
            StartCoroutine(Bump());
        }
        if (Mathf.Approximately(shown, target)) return;

        shown = Mathf.MoveTowards(shown, target, Mathf.Max(20f, Mathf.Abs(target - shown) * 6f) * Time.unscaledDeltaTime);
        text.text = Money.Price(Mathf.RoundToInt(shown));
    }

    private IEnumerator Bump()
    {
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.25f)
        {
            transform.localScale = Vector3.one * (1f + 0.1f * Mathf.Sin(t * Mathf.PI));
            yield return null;
        }
        transform.localScale = Vector3.one;
    }
}
