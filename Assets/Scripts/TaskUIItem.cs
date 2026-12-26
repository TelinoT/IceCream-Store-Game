using TMPro;
using UnityEngine;
using UnityEngine.UI;

// One line on the to do list
public class TaskUIItem : MonoBehaviour
{
    [Header("UI References")]
    public Image icon;
    public TMP_Text goalText;
    public TMP_Text progressText;
    public TMP_Text rewardText;
    [Tooltip("Instead of the reward once the task is done")]
    public PriceButton claimButton;
    [Tooltip("Instead of the button once the reward was collected")]
    public GameObject collectedMark;
    public CanvasGroup look;

    private ActiveTask currentTask;
    private bool isTomorrow;

    public void Setup(ActiveTask task, TaskIcon taskIcon, bool isPreview)
    {
        currentTask = task;
        isTomorrow = isPreview;
        icon.sprite = taskIcon.sprite;
        icon.color = taskIcon.color;
        goalText.text = task.data.Goal;
        look.alpha = isPreview ? 0.6f : 1f;
        claimButton.button.onClick.AddListener(Claim);
        Refresh();
    }

    private void Refresh()
    {
        bool canClaim = !isTomorrow && currentTask.isCompleted && !currentTask.isRewardClaimed;
        bool isOpen = !currentTask.isCompleted;

        progressText.gameObject.SetActive(!isTomorrow && isOpen);
        progressText.text = $"{currentTask.currentProgress} of {currentTask.data.targetAmount}";
        rewardText.gameObject.SetActive(isOpen);
        rewardText.text = Money.Price(currentTask.data.coinReward);
        collectedMark.SetActive(currentTask.isRewardClaimed);

        if (canClaim) claimButton.ShowPrice(currentTask.data.coinReward, true);
        else claimButton.gameObject.SetActive(false);
    }

    private void Claim()
    {
        if (!TaskManager.Instance.ClaimReward(currentTask)) return;

        Haptics.Success();
        if (PurchaseEffects.Instance != null) PurchaseEffects.Instance.Play((RectTransform)claimButton.transform, transform);
        Refresh();
    }
}
