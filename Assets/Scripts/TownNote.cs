using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The little note that shows what kind of day it is. Tap it to look at the whole notice board.
public class TownNote : MonoBehaviour
{
    public GameObject content;
    public TMP_Text heading;
    public Image weatherIcon;
    public TMP_Text weatherText;
    public GameObject eventRow;
    public Image eventIcon;
    public TMP_Text eventText;

    [Tooltip("Disappears while a menu like the shop is open")]
    public bool hidesBehindMenus = false;

    private bool isOn = false;

    void OnEnable() => Refresh();

    void Update()
    {
        if (hidesBehindMenus) content.SetActive(isOn && !PersistentUIController.Instance.IsHidden);
    }

    public void Refresh()
    {
        isOn = TownCalendar.Instance != null && FlavorShelf.Instance != null && UpgradeManager.Instance != null && DayManager.Instance != null && TownCalendar.Instance.IsOn;
        content.SetActive(isOn);
        if (!isOn) return;

        TownEvent weather = TownCalendar.Instance.Weather;
        TownEvent townEvent = TownCalendar.Instance.Event;
        heading.text = DayManager.Instance.isDayActive ? "Today" : "Tomorrow";
        weatherIcon.sprite = weather.icon;
        weatherIcon.color = weather.color;
        weatherText.text = weather.title;
        eventRow.SetActive(townEvent != null);
        if (townEvent == null) return;
        eventIcon.sprite = townEvent.icon;
        eventIcon.color = townEvent.color;
        eventText.text = townEvent.title;
    }
}
