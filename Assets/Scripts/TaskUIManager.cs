using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class TaskUIManager : MonoBehaviour
{
    [Header("UI References")]
    public GameObject tasksPanel;
    [Tooltip("All the papers, they slide in together")]
    public RectTransform tasksPanelRect;
    [Tooltip("Makes the shop behind the papers darker")]
    public CanvasGroup background;
    
    [Header("To Do List")]
    public RectTransform todoPaper;
    public Transform todayTasksContent;
    public Transform tomorrowTasksContent;
    public GameObject taskUIPrefab;
    public TaskIcon[] icons;
    
    [Header("Stories")]
    [Tooltip("Up to three at the same time, tapping one opens it big")]
    public StoryNote[] smallNotes;
    public RectTransform smallNotesParent;
    [Tooltip("With only one story, everything is on this note right away")]
    public StoryNote singleNote;
    public GameObject openNoteView;
    public StoryNote openNote;
    public Color[] noteColors;

    [Header("Animation Settings")]
    public float slideDuration = 0.4f;
    public Vector2 offScreenBottom = new Vector2(0f, -1500f);

    private Vector2 originalUIPosition;
    private Coroutine currentAnim;
    private bool isAnimating = false;
    private Vector2 todoPosition;
    private Vector2 smallNotesPosition;

    void Start()
    {
        if (tasksPanelRect == null && tasksPanel != null)
        {
            tasksPanelRect = tasksPanel.GetComponent<RectTransform>();
        }

        if (tasksPanelRect != null)
        {
            originalUIPosition = tasksPanelRect.anchoredPosition;
            tasksPanelRect.anchoredPosition = offScreenBottom;
        }

        todoPosition = todoPaper.anchoredPosition;
        smallNotesPosition = smallNotesParent.anchoredPosition;
        if (tasksPanel != null) tasksPanel.SetActive(false);
    }

    public void OpenTasksMenu()
    {
        if (isAnimating) return;
        
        if (PersistentUIController.Instance != null) PersistentUIController.Instance.HideUI();

        if (AudioManager.Instance != null) AudioManager.Instance.Play("ButtonPop");
        
        tasksPanel.SetActive(true);
        PopulateAllTasks();

        if (currentAnim != null) StopCoroutine(currentAnim);
        currentAnim = StartCoroutine(SlideIn());
    }

    public void CloseTasksMenu()
    {
        if (isAnimating) return;
        if (openNoteView.activeSelf)
        {
            CloseNote();
            return;
        }
        
        if (PersistentUIController.Instance != null) PersistentUIController.Instance.ShowUI();

        if (AudioManager.Instance != null) AudioManager.Instance.Play("ButtonPop");

        if (currentAnim != null) StopCoroutine(currentAnim);
        currentAnim = StartCoroutine(SlideOut());
    }

    private void PopulateAllTasks()
    {
        PopulateList(TaskManager.Instance.todayTasks, todayTasksContent, false);
        PopulateList(TaskManager.Instance.tomorrowTasks, tomorrowTasksContent, true);
        openNoteView.SetActive(false);
        ShowStories();
    }

    private void PopulateList(List<ActiveTask> taskList, Transform container, bool isPreview)
    {
        foreach (Transform child in container)
        {
            Destroy(child.gameObject);
        }

        foreach (ActiveTask task in taskList)
        {
            Instantiate(taskUIPrefab, container).GetComponent<TaskUIItem>().Setup(task, GetIcon(task.data), isPreview);
        }
    }

    public TaskIcon GetIcon(TaskData task)
    {
        TaskIcon icon = System.Array.Find(icons, i => i.goal == task.goalType);
        if (task.goalType != TaskGoalType.ServeIngredient) return icon;

        // Flavors have a picture of their own, toppings use the one from the shop
        if (task.ingredient.icon != null) return new TaskIcon { sprite = task.ingredient.icon };
        UpgradeData upgrade = UpgradeManager.Instance.allUpgrades.Find(u => u.upgradeID == task.ingredient.unlockID);
        return new TaskIcon { sprite = upgrade != null ? upgrade.icon : icon.sprite, color = icon.color };
    }

    // --- STORIES ---

    private void ShowStories()
    {
        List<ActiveTask> stories = TaskManager.Instance.currentLifetimeTasks;
        bool isSingle = stories.Count == 1;

        if (isSingle) singleNote.Show(stories[0], noteColors[0], ShowStories);
        else singleNote.gameObject.SetActive(false);

        for (int i = 0; i < smallNotes.Length; i++)
        {
            StoryNote note = smallNotes[i];
            if (isSingle || i >= stories.Count)
            {
                note.gameObject.SetActive(false);
                continue;
            }

            ActiveTask story = stories[i];
            Color color = noteColors[i % noteColors.Length];
            note.Show(story, color, ShowStories);
            note.noteButton.onClick.RemoveAllListeners();
            note.noteButton.onClick.AddListener(() => OpenNote(story, color));
        }

        // Two notes sit in the middle, and without any story the to do list does
        float freeSpace = stories.Count == 2 ? 116f : 0f;
        smallNotesParent.anchoredPosition = smallNotesPosition + Vector2.down * freeSpace;
        todoPaper.anchoredPosition = stories.Count > 0 ? todoPosition : new Vector2(0f, todoPosition.y);
    }

    private void OpenNote(ActiveTask story, Color color)
    {
        AudioManager.Instance.Play("ButtonPop");
        openNoteView.SetActive(true);
        openNote.Show(story, color, () =>
        {
            openNote.Refresh();
            ShowStories();
        });
        StartCoroutine(PanelMotion.Pop(openNote.transform, 0f, 0.28f));
    }

    // Also when tapping next to the note
    public void CloseNote()
    {
        AudioManager.Instance.Play("ButtonPop");
        openNoteView.SetActive(false);
    }

    private IEnumerator SlideIn()
    {
        isAnimating = true;
        tasksPanelRect.anchoredPosition = offScreenBottom;
        
        if (DayManager.Instance != null)
        {
            DayManager.Instance.CloseNightHubPanel();
        }

        float elapsed = 0f;
        while (elapsed < slideDuration)
        {
            elapsed += Time.unscaledDeltaTime; 
            float t = elapsed / slideDuration;
            float easeT = 1f - Mathf.Pow(1f - t, 3f);

            tasksPanelRect.anchoredPosition = Vector2.Lerp(offScreenBottom, originalUIPosition, easeT);
            background.alpha = easeT;
            yield return null;
        }

        tasksPanelRect.anchoredPosition = originalUIPosition;
        isAnimating = false;
    }

    private IEnumerator SlideOut()
    {
        isAnimating = true;

        float elapsed = 0f;
        while (elapsed < slideDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = elapsed / slideDuration;
            float easeT = 1f - Mathf.Pow(1f - t, 3f);

            tasksPanelRect.anchoredPosition = Vector2.Lerp(originalUIPosition, offScreenBottom, easeT);
            background.alpha = 1f - easeT;
            yield return null;
        }

        tasksPanelRect.anchoredPosition = offScreenBottom;
        tasksPanel.SetActive(false);
        isAnimating = false;
        
        // Return to Night Hub
        if (DayManager.Instance != null)
        {
            DayManager.Instance.ShowNightHubPanel();
        }
    }
}