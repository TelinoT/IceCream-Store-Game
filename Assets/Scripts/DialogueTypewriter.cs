using UnityEngine;
using TMPro; // Required for TextMeshPro!
using System.Collections;

[RequireComponent(typeof(TextMeshProUGUI))]
public class DialogueTypewriter : MonoBehaviour
{
    private TextMeshProUGUI textMesh;

    [Header("Typewriter Settings")]
    public float typeSpeed = 0.04f;      // How fast normal letters appear
    public float punctuationDelay = 0.2f;// How long it pauses at periods/commas
    
    [Header("Audio")]
    public string blipSoundName = "TalkBlip"; // The sound to play from your AudioManager
    [Range(1, 4)]
    public int blipFrequency = 2; // Plays a sound every X letters (so it's not too annoying)

    // For players who want to see the whole text right away
    public const string OffKey = "TypingOff";
    public static bool IsOn
    {
        get => PlayerPrefs.GetInt(OffKey, 0) == 0;
        set { PlayerPrefs.SetInt(OffKey, value ? 0 : 1); PlayerPrefs.Save(); }
    }

    // How long the letters would have taken
    public float TypingTime => textMesh.GetParsedText().Length * typeSpeed;

    private Coroutine typingCoroutine;
    
    public bool isTyping = false;
    
    private float fontSize;

    void Awake()
    {
        textMesh = GetComponent<TextMeshProUGUI>();
        fontSize = textMesh.fontSize;
    }

    // Call this from your CustomerManager when they give their order!
    public void ShowDialogue(string newText)
    {
        if (typingCoroutine != null)
        {
            StopCoroutine(typingCoroutine);
        }
        typingCoroutine = StartCoroutine(TypeRoutine(newText));
    }

    // Call this if the player clicks the screen to skip the animation
    public void SkipTyping()
    {
        if (typingCoroutine != null)
        {
            StopCoroutine(typingCoroutine);
        }
        textMesh.maxVisibleCharacters = textMesh.text.Length;
        
        isTyping = false;
    }

    private IEnumerator TypeRoutine(string textToType)
    {
        isTyping = true;
        
        // Set the text, but hide all the characters initially
        textMesh.text = textToType;
        textMesh.maxVisibleCharacters = 0;
        FitText(textToType);

        // Colors are part of the text, but nobody says them out loud
        textMesh.ForceMeshUpdate();
        string letters = textMesh.GetParsedText();
        int totalVisibleCharacters = letters.Length;
        int visibleCount = 0;

        if (!IsOn)
        {
            textMesh.maxVisibleCharacters = totalVisibleCharacters;
            AudioManager.Instance.Play(blipSoundName);
            isTyping = false;
            yield break;
        }

        while (visibleCount <= totalVisibleCharacters)
        {
            textMesh.maxVisibleCharacters = visibleCount;

            // Play the blip sound, but skip spaces so it feels rhythmic!
            if (visibleCount > 0 && visibleCount % blipFrequency == 0)
            {
                char lastChar = letters[visibleCount - 1];
                if (lastChar != ' ')
                {
                    AudioManager.Instance.Play(blipSoundName);
                }
            }

            // Check if we just typed a punctuation mark to add a dramatic pause
            if (visibleCount > 0 && visibleCount < totalVisibleCharacters)
            {
                char lastChar = letters[visibleCount - 1];
                if (lastChar == '.' || lastChar == ',' || lastChar == '!' || lastChar == '?')
                {
                    yield return new WaitForSeconds(punctuationDelay);
                }
                else
                {
                    yield return new WaitForSeconds(typeSpeed);
                }
            }
            else
            {
                yield return new WaitForSeconds(typeSpeed);
            }

            visibleCount++;
        }
        
        isTyping = false;
    }

    // Long orders get a bit smaller so they always fit into the bubble
    private void FitText(string text)
    {
        Rect bubble = textMesh.rectTransform.rect;
        textMesh.fontSize = fontSize;
        for (int i = 0; i < 8 && textMesh.GetPreferredValues(text, bubble.width, 0f).y > bubble.height * 0.88f; i++)
        {
            textMesh.fontSize *= 0.95f;
        }
    }
}
