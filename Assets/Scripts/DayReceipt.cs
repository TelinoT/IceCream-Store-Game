using System.Collections;
using TMPro;
using UnityEngine;

// The receipt at the end of the day, everything the shop has earned
public class DayReceipt : MonoBehaviour
{
    public TMP_Text dayText;
    public TMP_Text salesLabel;
    public TMP_Text salesText;
    public TMP_Text tipsText;
    public TMP_Text xpText;
    public TMP_Text totalText;
    public TMP_Text noteText;

    [Header("Last Line")]
    public string everybodyHappy = "Everybody was happy today. Good night!";
    public string mostlyHappy = "Most people were happy today. Good night!";
    public string nobodyHappy = "Phew, that was a long day. It'll go better tomorrow!";

    public IEnumerator Print(int day, int customers, int iceCreams, int coins, int tips, int xp)
    {
        dayText.text = "Day " + day;
        salesLabel.text = iceCreams == 1 ? "1 ice cream" : $"{iceCreams} ice creams";
        noteText.text = iceCreams == 0 ? nobodyHappy : iceCreams >= customers ? everybodyHappy : mostlyHappy;

        SetNumbers(0f, coins, tips, xp);
        yield return new WaitForSecondsRealtime(0.2f);
        AudioManager.Instance.Play("Receipt");
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime)
        {
            SetNumbers(1f - Mathf.Pow(1f - t, 3f), coins, tips, xp);
            yield return null;
        }
        SetNumbers(1f, coins, tips, xp);
    }

    private void SetNumbers(float share, int coins, int tips, int xp)
    {
        int shownTips = Mathf.RoundToInt(tips * share);
        int shownCoins = Mathf.RoundToInt(coins * share);
        salesText.text = Money.Text(Mathf.Max(0, shownCoins - shownTips));
        tipsText.text = Money.Text(shownTips);
        xpText.text = Mathf.RoundToInt(xp * share).ToString();
        totalText.text = Money.Text(shownCoins);
    }
}
