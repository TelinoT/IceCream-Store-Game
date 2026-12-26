using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// A long task from somebody with a story, on a note in their color. The big notes also have a quote.
public class StoryNote : MonoBehaviour
{
    public Button noteButton;
    public Image paper;
    public TMP_Text nameText;
    public TMP_Text goalText;
    public TMP_Text progressText;
    public TMP_Text rewardText;
    public PriceButton claimButton;
    public GameObject collectedMark;
    [Tooltip("Gets as wide as the progress")]
    public RectTransform bar;

    [Header("Big Notes Only")]
    public TMP_Text quoteText;
    public TMP_Text nextText;

    private ActiveTask task;
    private Action onClaimed;

    void Awake()
    {
        claimButton.button.onClick.AddListener(Claim);
    }

    public void Show(ActiveTask newTask, Color color, Action claimed)
    {
        task = newTask;
        onClaimed = claimed;
        gameObject.SetActive(true);
        paper.color = color;
        Refresh();
    }

    public void Refresh()
    {
        TaskData data = task.data;
        bool hasStory = VIPManager.Instance.FindStory(data, out string giver, out string quote, out string nextVisitor);

        nameText.text = hasStory ? $"For {giver}" : "Something big";
        goalText.text = data.Goal;
        progressText.text = $"{task.currentProgress} of {data.targetAmount}";

        float progress = Mathf.Clamp01(task.currentProgress / (float)data.targetAmount);
        bar.gameObject.SetActive(progress > 0f);
        bar.anchorMax = new Vector2(Mathf.Max(progress, 0.08f), 1f); // Never too short for its round ends

        rewardText.gameObject.SetActive(!task.isCompleted);
        rewardText.text = Money.Price(data.coinReward);
        collectedMark.SetActive(task.isRewardClaimed);
        if (task.isCompleted && !task.isRewardClaimed) claimButton.ShowPrice(data.coinReward, true);
        else claimButton.gameObject.SetActive(false);

        if (quoteText != null) quoteText.text = hasStory ? $"\"{quote}\"" : "";
        if (nextText != null) nextText.text = !hasStory ? "" : task.isCompleted ? $"All done! {nextVisitor} will come by soon." : $"{nextVisitor} will come back when it's done.";
    }

    private void Claim()
    {
        if (!TaskManager.Instance.ClaimReward(task)) return;

        Haptics.Success();
        if (PurchaseEffects.Instance != null) PurchaseEffects.Instance.Play((RectTransform)claimButton.transform, transform);
        onClaimed?.Invoke();
    }
}
