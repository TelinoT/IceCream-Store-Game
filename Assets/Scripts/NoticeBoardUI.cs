using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

// The notice board of the town. In the evening it shows what tomorrow brings, in the morning it's about today.
public class NoticeBoardUI : MonoBehaviour
{
    public static NoticeBoardUI Instance;

    public GameObject panel;
    public RectTransform board;
    public TMP_Text heading;
    public TownPaper weatherPaper;
    public TownPaper eventPaper;
    public TownPaper wishPaper;
    public RectTransform closeButton;
    public RectTransform papers;
    public float twoPapersOffset = 185f;

    [Header("Quiet Days")]
    public Sprite quietIcon;
    public Color quietColor = Color.white;
    public string quietTitle = "A quiet day";
    [TextArea] public string quietNote = "Nothing special is going on in town. People just follow the weather.";

    [Header("Story Characters")]
    public Sprite wishIcon;
    public Color wishColor = Color.white;
    [Tooltip("{0} = the flavor")]
    [TextArea] public string wishNote = "I'll stop by again soon! I'd love some {0}.";

    public bool IsOpen => panel.activeSelf;

    private Vector2 boardPosition;

    void Awake()
    {
        Instance = this;
        boardPosition = board.anchoredPosition;
        panel.SetActive(false);
    }

    public void Open()
    {
        if (IsOpen) return;
        AudioManager.Instance.Play("ButtonPop");
        panel.SetActive(true);

        TownCalendar town = TownCalendar.Instance;
        heading.text = DayManager.Instance.isDayActive ? "Today in town" : "Tomorrow in town";
        weatherPaper.Show(town.Weather);
        if (town.Event != null) eventPaper.Show(town.Event);
        else eventPaper.ShowNote(quietIcon, quietColor, quietTitle, quietNote);

        IceCreamIngredient wish = VIPManager.Instance.GetWish(out string characterName);
        if (wish != null) wishPaper.ShowNote(wishIcon, wishColor, characterName, string.Format(wishNote, wish.ingredientName), new List<IceCreamIngredient> { wish });
        else wishPaper.gameObject.SetActive(false);
        papers.anchoredPosition = wish != null ? Vector2.zero : new Vector2(twoPapersOffset, 0f); // Always in the middle

        StopAllCoroutines();
        StartCoroutine(PanelMotion.Slide(board, boardPosition + Vector2.up * 900f, boardPosition));
        StartCoroutine(PinPapers());
    }

    private IEnumerator PinPapers()
    {
        TownPaper[] all = { weatherPaper, eventPaper, wishPaper };
        foreach (TownPaper paper in all) paper.transform.localScale = Vector3.zero;
        yield return new WaitForSecondsRealtime(0.25f);
        foreach (TownPaper paper in all)
        {
            if (!paper.gameObject.activeSelf) continue;
            AudioManager.Instance.Play("ButtonPop", Random.Range(1.05f, 1.2f));
            Haptics.Tick();
            yield return PanelMotion.Pop(paper.transform, 0f, 0.25f);
        }
    }

    public void Close()
    {
        if (!IsOpen) return;
        AudioManager.Instance.Play("ButtonPop");
        TutorialManager.Instance.BoardWasRead();
        StopAllCoroutines();
        StartCoroutine(CloseRoutine());
    }

    private IEnumerator CloseRoutine()
    {
        yield return PanelMotion.Slide(board, board.anchoredPosition, boardPosition + Vector2.up * 900f, 0.25f);
        panel.SetActive(false);
    }
}
