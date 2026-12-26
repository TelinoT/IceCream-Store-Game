using UnityEngine;

// Something a story character leaves behind in the shop once their story is over
public class StoryKeepsake : MonoBehaviour
{
    // A part that looks like what the player chose in the story
    [System.Serializable]
    public class ChosenPart
    {
        public Renderer part;
        [Tooltip("The encounter with the choice, 0 is the first one")]
        public int encounter;
        public Material looksA;
        public Material looksB;
        [Tooltip("Only there for this answer")]
        public bool hideForA;
        public bool hideForB;
    }

    public VIPCharacterData character;
    [Tooltip("Shown once the story is over")]
    public GameObject visual;
    public ChosenPart[] chosenParts;

    void Start()
    {
        Refresh();
    }

    void OnEnable() => VIPManager.StoryMovedOn += Refresh;
    void OnDisable() => VIPManager.StoryMovedOn -= Refresh;

    private void Refresh()
    {
        bool isOver = VIPManager.Instance.IsStoryOver(character);
        visual.SetActive(isOver);
        if (!isOver) return;

        foreach (ChosenPart chosen in chosenParts)
        {
            bool isA = VIPManager.Instance.ChoseA(character, chosen.encounter);
            chosen.part.enabled = isA ? !chosen.hideForA : !chosen.hideForB;
            Material looks = isA ? chosen.looksA : chosen.looksB;
            if (looks != null) chosen.part.sharedMaterial = looks;
        }
    }
}
