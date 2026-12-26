using UnityEngine;
using TMPro;
using System.Collections;
using System.Collections.Generic;

public class TaskNotificationManager : MonoBehaviour
{
    public static TaskNotificationManager Instance;

    [Header("UI References")]
    public RectTransform bannerRect;
    public TMP_Text taskNameText;

    [Header("Animation Settings")]
    public float slideDuration = 0.4f;
    public float displayDuration = 2.5f;
    public float minDisplayDuration = 1.4f;
    
    [Tooltip("Where it hides (e.g., Far right, off the screen)")]
    public Vector2 offScreenPos = new Vector2(800f, 0f); 
    
    [Tooltip("Where it rests on screen (e.g., Just inside the right edge)")]
    public Vector2 onScreenPos = new Vector2(-20f, 0f);

    [Header("Fitting The Text")]
    [Tooltip("The banner gets wider until the text is this wide, after that it gets taller")]
    public float maxTextWidth = 520f;
    [Tooltip("Free space around the text")]
    public float textPadding = 14f;

    private Vector2 bannerSize, textSize; // As designed in the scene, the banner never gets smaller than this
    private Vector2 fitOffset; // Keeps the right and top edge in place when the banner grows

    private class Notification
    {
        public string text, sound;
        public System.Action onShow;
    }

    private readonly Queue<Notification> notificationQueue = new Queue<Notification>();
    private bool isAnimating = false;

    void Awake()
    {
        Instance = this;
        if (bannerRect != null)
        {
            bannerRect.anchoredPosition = offScreenPos;
            bannerSize = bannerRect.sizeDelta;
        }
        if (taskNameText != null) textSize = taskNameText.rectTransform.sizeDelta;
    }

    // Every text keeps the same readable size, the banner grows around it
    private void FitBanner(string text)
    {
        taskNameText.enableAutoSizing = false;
        taskNameText.fontSize = taskNameText.fontSizeMax;
        taskNameText.text = text;

        // Some air left and right, this also stops rounding from wrapping the last word
        float width = Mathf.Ceil(taskNameText.GetPreferredValues(text, maxTextWidth, Mathf.Infinity).x) + textPadding * 2f;
        width = Mathf.Clamp(width, textSize.x, maxTextWidth + textPadding * 2f);
        float height = Mathf.Ceil(taskNameText.GetPreferredValues(text, width, Mathf.Infinity).y);

        Vector2 size = new Vector2(bannerSize.x + width - textSize.x, Mathf.Max(bannerSize.y, height + textPadding * 2f));
        bannerRect.sizeDelta = size;
        taskNameText.rectTransform.sizeDelta = new Vector2(width, height);
        fitOffset = (bannerSize - size) * 0.5f;
    }

    public void ShowNotification(TaskData task) => ShowNotification("Task Complete:\n" + task.Title);

    public void ShowNotification(string text, string sound = "Perfect", System.Action onShow = null)
    {
        notificationQueue.Enqueue(new Notification { text = text, sound = sound, onShow = onShow });
        
        if (!isAnimating)
        {
            StartCoroutine(ProcessQueue());
        }
    }

    // One thing at a time: customers finish talking first, and the end of the day is not interrupted
    private bool IsSomethingGoingOn()
    {
        if (DayManager.Instance.summaryPanel.activeInHierarchy) return true;
        return CustomerOrder.IsAnyoneTalking && !Buttons.Instance.IsAtPrepStation;
    }

    private IEnumerator ProcessQueue()
    {
        isAnimating = true;

        while (notificationQueue.Count > 0)
        {
            while (IsSomethingGoingOn()) yield return null;
            Notification notification = notificationQueue.Dequeue();
            
            if (taskNameText != null) 
            {
                FitBanner(notification.text);
            }
            
            if (AudioManager.Instance != null) AudioManager.Instance.Play(notification.sound);
            notification.onShow?.Invoke();
            Haptics.Success();

            // 1. Slide In
            yield return StartCoroutine(SlideBanner(offScreenPos, onScreenPos + fitOffset, 1.4f));

            // 2. Wait
            // Goes away a bit earlier when the next customer starts to talk
            for (float t = 0f; t < displayDuration; t += Time.unscaledDeltaTime)
            {
                if (t > minDisplayDuration && IsSomethingGoingOn()) break;
                yield return null;
            }

            // 3. Slide Out
            yield return StartCoroutine(SlideBanner(onScreenPos + fitOffset, offScreenPos, 0f));
            
            yield return new WaitForSecondsRealtime(0.2f);
        }

        isAnimating = false;
    }

    // "overshoot" lets it swing a bit too far and back
    private IEnumerator SlideBanner(Vector2 start, Vector2 end, float overshoot)
    {
        float elapsed = 0f;
        while (elapsed < slideDuration)
        {
            elapsed += Time.unscaledDeltaTime; // Keep moving while the game is paused at night
            float t = elapsed / slideDuration;
            float easeT = 1f + (overshoot + 1f) * Mathf.Pow(t - 1f, 3f) + overshoot * Mathf.Pow(t - 1f, 2f);

            bannerRect.anchoredPosition = Vector2.LerpUnclamped(start, end, easeT);
            yield return null;
        }
        
        bannerRect.anchoredPosition = end;
    }
}