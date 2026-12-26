using UnityEngine;
using TMPro;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;

public class TaskNotificationManager : MonoBehaviour
{
    public static TaskNotificationManager Instance;

    [Header("UI References")]
    public RectTransform bannerRect;
    public TMP_Text taskNameText;
    public CanvasGroup bannerGroup;
    public RectTransform pin;

    [Header("Animation Settings")]
    public float displayDuration = 2.5f;
    public float minDisplayDuration = 1.4f;
    [Tooltip("Where the upper right corner of the note rests, seen from the upper right corner of the screen")]
    public Vector2 onScreenPos = new Vector2(-52f, -44f);
    public float restAngle = -1.2f;
    public float dropTime = 0.24f, swingTime = 0.9f, stampTime = 0.16f, fallTime = 0.75f;
    [Tooltip("How far the note swings on its pin, in degrees")]
    public float swingAngle = 5f;

    [Header("Note")]
    public TaskUIManager taskUI; // Knows the picture of every task
    public Image icon;
    public GameObject checkMark; // Only for finished tasks
    public Sprite newsIcon;
    public Color newsColor = Color.white, headingColor = Color.red;
    [Tooltip("The note gets wider until the text is this wide, after that the text gets smaller")]
    public float maxTextWidth = 520f;
    [Tooltip("Free space right of the text, with and without the check mark")]
    public float checkSpace = 100f, emptySpace = 34f;

    private class Notification
    {
        public string text, sound;
        public System.Action onShow;
        public TaskData task;
        public Sprite picture; // Instead of the usual one for news
    }

    private readonly Queue<Notification> notificationQueue = new Queue<Notification>();
    private bool isAnimating = false;
    private Vector2 restPosition;

    void Awake()
    {
        Instance = this;
        bannerGroup.alpha = 0f;
    }

    // The first line is the heading. The note always gets as wide as its text.
    private void Fill(Notification notification)
    {
        string[] lines = notification.text.Split(new[] { '\n' }, 2);
        string text = $"<color=#{ColorUtility.ToHtmlStringRGB(headingColor)}><size=117%>{lines[0]}</size></color>";
        if (lines.Length > 1) text += "\n" + lines[1];
        taskNameText.text = text;

        bool isTask = notification.task != null;
        checkMark.SetActive(isTask);
        TaskIcon picture = isTask ? taskUI.GetIcon(notification.task) : new TaskIcon { sprite = newsIcon, color = newsColor };
        if (notification.picture != null) picture = new TaskIcon { sprite = notification.picture, color = Color.white };
        icon.sprite = picture.sprite;
        icon.color = picture.color;

        RectTransform textRect = taskNameText.rectTransform;
        float width = Mathf.Min(maxTextWidth, Mathf.Ceil(taskNameText.GetPreferredValues(text, Mathf.Infinity, Mathf.Infinity).x) + 6f);
        textRect.sizeDelta = new Vector2(width, textRect.sizeDelta.y);
        bannerRect.sizeDelta = new Vector2(textRect.anchoredPosition.x + width + (isTask ? checkSpace : emptySpace), bannerRect.sizeDelta.y);
        restPosition = onScreenPos + Vector2.left * bannerRect.sizeDelta.x / 2f; // It hangs on the pin in the middle
    }

    public void ShowNotification(TaskData task) => Add(new Notification { text = "All done!\n" + task.Goal, sound = "Perfect", task = task });

    public void ShowNotification(string text, string sound = "Perfect", System.Action onShow = null, Sprite picture = null)
    {
        Add(new Notification { text = text, sound = sound, onShow = onShow, picture = picture });
    }

    private void Add(Notification notification)
    {
        notificationQueue.Enqueue(notification);
        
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
                Fill(notification);
            }
            
            notification.onShow?.Invoke();

            // 1. Gets pinned up
            yield return PinUp(notification.sound);

            // 2. Wait
            // Goes away a bit earlier when the next customer starts to talk
            for (float t = 0f; t < displayDuration; t += Time.unscaledDeltaTime)
            {
                if (t > minDisplayDuration && IsSomethingGoingOn()) break;
                yield return null;
            }

            // 3. Falls down
            yield return FallDown();
            
            yield return new WaitForSecondsRealtime(0.2f);
        }

        isAnimating = false;
    }

    // The note lands on the wall, the pin goes in and the check mark gets stamped on. Unscaled, because the game is paused at night.
    private IEnumerator PinUp(string sound)
    {
        pin.localScale = Vector3.zero;
        Transform check = checkMark.transform;
        check.localScale = Vector3.zero;

        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / dropTime)
        {
            float ease = t * t;
            bannerGroup.alpha = Mathf.Clamp01(t * 2.5f);
            bannerRect.localScale = Vector3.one * Mathf.Lerp(1.3f, 1f, ease);
            bannerRect.anchoredPosition = restPosition + Vector2.up * Mathf.Lerp(40f, 0f, ease);
            bannerRect.localEulerAngles = Vector3.forward * Mathf.Lerp(restAngle + 7f, restAngle + swingAngle, ease);
            yield return null;
        }
        bannerGroup.alpha = 1f;
        bannerRect.localScale = Vector3.one;
        bannerRect.anchoredPosition = restPosition;

        AudioManager.Instance.Play("PaperPin");
        Haptics.Tick();
        StartCoroutine(PanelMotion.Pop(pin, 0f, 0.2f));

        bool isStamped = false;
        for (float time = 0f; time < swingTime; time += Time.unscaledDeltaTime)
        {
            float t = time / swingTime;
            bannerRect.localEulerAngles = Vector3.forward * (restAngle + Mathf.Cos(t * Mathf.PI * 5f) * swingAngle * (1f - t) * (1f - t));

            float stamp = Mathf.Clamp01((time - 0.3f) / stampTime);
            if (stamp > 0f) check.localScale = Vector3.one * Mathf.Lerp(2f, 1f, stamp * stamp);
            if (stamp >= 1f && !isStamped)
            {
                isStamped = true;
                AudioManager.Instance.Play(sound);
                Haptics.Success();
            }
            yield return null;
        }
        bannerRect.localEulerAngles = Vector3.forward * restAngle;
        check.localScale = Vector3.one;
    }

    // The pin comes out and the paper flutters down
    private IEnumerator FallDown()
    {
        AudioManager.Instance.Play("PaperAway");
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / fallTime)
        {
            pin.localScale = Vector3.one * Mathf.Clamp01(1f - t * 6f);
            bannerRect.anchoredPosition = restPosition + new Vector2(Mathf.Sin(t * Mathf.PI * 1.5f) * 34f, -320f * t * t);
            bannerRect.localEulerAngles = Vector3.forward * (restAngle - Mathf.Sin(t * Mathf.PI * 0.9f) * 12f);
            bannerGroup.alpha = Mathf.Clamp01((1f - t) * 1.8f);
            yield return null;
        }
        bannerGroup.alpha = 0f;
    }
}
