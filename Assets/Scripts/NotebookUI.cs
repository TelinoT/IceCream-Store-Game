using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The notebook fills itself in: every kind of day the player has seen, and the flavors people loved on it
public class NotebookUI : MonoBehaviour
{
    public static NotebookUI Instance;

    public GameObject panel;
    public RectTransform book;
    [Tooltip("The entries on two open pages, the left page first")]
    public TownPaper[] entries;
    public TMP_Text leftHeading;
    public TMP_Text rightHeading;
    public Button previousButton;
    public Button nextButton;
    public CanvasGroup pageContent;

    [Header("Days That Haven't Happened Yet")]
    public Sprite unknownIcon;
    public Color unknownColor = Color.gray;

    [Header("The Last Page: What Goes Together")]
    public Sprite[] groupIcons;
    public Color[] groupColors;
    public string[] groupTitles = { "Fruity", "Chocolatey", "Cozy", "Fun" };

    [Header("The Player's Own Flavors")]
    public MasteryEntry[] masteryEntries;
    public GameObject masteryPage;
    [Tooltip("The bookmarks at the edge of the book")]
    public Image townBookmark;
    public Image flavorBookmark;
    public Color openBookmark = Color.white;
    public Color closedBookmark = Color.gray;

    public bool IsOpen => panel.activeSelf;

    private Vector2 bookPosition;
    private int page = 0;
    private int EventPages => Mathf.CeilToInt((Mathf.Max(TownCalendar.Instance.weathers.Count, entries.Length / 2) + TownCalendar.Instance.events.Count) / (float)entries.Length);
    private int FirstFlavorPage => EventPages + 1;
    private int LastPage => FirstFlavorPage + Mathf.CeilToInt(FlavorShelf.Instance.tubs.Length / (float)masteryEntries.Length) - 1;

    void Awake()
    {
        Instance = this;
        bookPosition = book.anchoredPosition;
        panel.SetActive(false);
    }

    public void Open()
    {
        if (IsOpen) return;
        AudioManager.Instance.Play("BookOpen");
        panel.SetActive(true);
        page = 0;
        ShowPage();
        StopAllCoroutines();
        pageContent.alpha = 1f;
        StartCoroutine(PanelMotion.Slide(book, bookPosition + Vector2.down * 900f, bookPosition));
    }

    public void Close()
    {
        if (!IsOpen) return;
        AudioManager.Instance.Play("BookClose");
        StopAllCoroutines();
        StartCoroutine(CloseRoutine());
    }

    private IEnumerator CloseRoutine()
    {
        yield return PanelMotion.Slide(book, book.anchoredPosition, bookPosition + Vector2.down * 900f, 0.25f);
        panel.SetActive(false);
    }

    public void NextPage() => Turn(1);
    public void PreviousPage() => Turn(-1);

    public void OpenTown() => GoTo(0);
    public void OpenFlavors() => GoTo(FirstFlavorPage);

    private void Turn(int direction) => GoTo(page + direction);

    private void GoTo(int newPage)
    {
        AudioManager.Instance.Play("PageTurn");
        Haptics.Tick();
        page = Mathf.Clamp(newPage, 0, LastPage);
        StopAllCoroutines();
        book.anchoredPosition = bookPosition;
        StartCoroutine(TurnRoutine());
    }

    private IEnumerator TurnRoutine()
    {
        ShowPage();
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.25f)
        {
            pageContent.alpha = t;
            yield return null;
        }
        pageContent.alpha = 1f;
    }

    private void ShowPage()
    {
        previousButton.interactable = page > 0;
        nextButton.interactable = page < LastPage;

        bool isFlavors = page >= FirstFlavorPage;
        townBookmark.color = isFlavors ? closedBookmark : openBookmark;
        flavorBookmark.color = isFlavors ? openBookmark : closedBookmark;
        masteryPage.SetActive(isFlavors);
        if (isFlavors)
        {
            ShowMastery();
            return;
        }

        if (page == EventPages)
        {
            ShowGroups();
            return;
        }

        leftHeading.text = page == 0 ? "The weather" : "In town";
        rightHeading.text = "In town";

        List<TownEvent> all = new List<TownEvent>(TownCalendar.Instance.weathers);
        while (all.Count < entries.Length / 2) all.Add(null); // The weather has the left page for itself
        all.AddRange(TownCalendar.Instance.events);
        for (int i = 0; i < entries.Length; i++)
        {
            int index = page * entries.Length + i;
            if (index >= all.Count || all[index] == null) entries[i].gameObject.SetActive(false);
            else if (FlavorNotebook.IsSeen(all[index])) entries[i].Show(all[index]);
            else entries[i].ShowNote(unknownIcon, unknownColor, "Not yet...", "");
        }
    }

    private void ShowMastery()
    {
        leftHeading.text = "Your flavors";
        rightHeading.text = "";
        foreach (TownPaper entry in entries) entry.gameObject.SetActive(false);

        // The ones the player has come first
        List<IngredientDispenser> tubs = new List<IngredientDispenser>(FlavorShelf.Instance.tubs);
        List<IngredientDispenser> sorted = tubs.FindAll(t => t.IsUnlocked);
        sorted.AddRange(tubs.FindAll(t => !t.IsUnlocked));
        for (int i = 0; i < masteryEntries.Length; i++)
        {
            int index = (page - FirstFlavorPage) * masteryEntries.Length + i;
            if (index < sorted.Count) masteryEntries[i].Show(sorted[index]);
            else masteryEntries[i].gameObject.SetActive(false);
        }
    }

    // For customers who let the player pick
    private void ShowGroups()
    {
        leftHeading.text = "What goes together";
        rightHeading.text = "";
        for (int i = 0; i < entries.Length; i++)
        {
            int perPage = entries.Length / 2;
            int group = i % perPage * 2 + i / perPage;
            if (i % perPage >= 2)
            {
                entries[i].gameObject.SetActive(false);
                continue;
            }

            List<IceCreamIngredient> flavors = new List<IceCreamIngredient>();
            foreach (IngredientDispenser tub in FlavorShelf.Instance.tubs)
            {
                if ((int)tub.ingredient.group == group && tub.IsUnlocked) flavors.Add(tub.ingredient);
            }
            entries[i].ShowNote(groupIcons[group], groupColors[group], groupTitles[group], "", flavors);
            foreach (FlavorHeart flavor in entries[i].hearts) flavor.heart.gameObject.SetActive(false);
        }
    }
}
