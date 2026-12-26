using UnityEngine;
using UnityEngine.UI;
using System.Collections;

// A few sprinkles hop out of the buy button while the bought card gives a small nod
public class PurchaseEffects : MonoBehaviour
{
    public static PurchaseEffects Instance;

    [Header("Sprinkles")]
    public Sprite sprinkle;
    public Color[] colors;
    public int pieceCount = 12;
    public Vector2 pieceSize = new Vector2(9f, 26f);
    public float burstSpeed = 520f;
    public float gravity = 1500f;
    public float lifetime = 0.8f;

    [Header("Card Bounce")]
    public float bounceScale = 1.04f;
    public float bounceDuration = 0.3f;

    void Awake()
    {
        Instance = this;
    }

    public void Play(RectTransform button, Transform card)
    {
        Canvas canvas = button.GetComponentInParent<Canvas>().rootCanvas;

        for (int i = 0; i < pieceCount; i++)
        {
            StartCoroutine(FlyPiece(colors[i % colors.Length], button.position, canvas));
        }

        StartCoroutine(BounceCard(card));
    }

    private IEnumerator FlyPiece(Color pieceColor, Vector3 startPos, Canvas canvas)
    {
        GameObject piece = new GameObject("PurchasePiece", typeof(RectTransform), typeof(Image));
        RectTransform rect = piece.GetComponent<RectTransform>();
        rect.SetParent(canvas.transform, false);
        rect.position = startPos;
        rect.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
        rect.sizeDelta = pieceSize * Random.Range(0.75f, 1.1f);

        Image image = piece.GetComponent<Image>();
        image.sprite = sprinkle;
        image.type = Image.Type.Sliced;
        image.pixelsPerUnitMultiplier = 48f / (pieceSize.x * 0.5f);
        image.color = pieceColor;
        image.raycastTarget = false;

        float angle = Random.Range(25f, 155f) * Mathf.Deg2Rad;
        Vector2 velocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * burstSpeed * Random.Range(0.6f, 1.1f);
        float spin = Random.Range(-200f, 200f);

        float elapsed = 0f;
        while (elapsed < lifetime)
        {
            // Unscaled, because shopping happens while the game is paused at night
            float dt = Time.unscaledDeltaTime;
            elapsed += dt;
            velocity.y -= gravity * dt;

            rect.anchoredPosition += velocity * dt;
            rect.Rotate(0f, 0f, spin * dt);

            Color color = image.color;
            color.a = Mathf.Clamp01((lifetime - elapsed) / (lifetime * 0.4f));
            image.color = color;
            yield return null;
        }

        Destroy(piece);
    }

    private IEnumerator BounceCard(Transform card)
    {
        float elapsed = 0f;
        while (elapsed < bounceDuration)
        {
            if (card == null) yield break; // The list was rebuilt (e.g. tab switched)

            elapsed += Time.unscaledDeltaTime;
            float curve = Mathf.Sin(Mathf.Clamp01(elapsed / bounceDuration) * Mathf.PI);
            card.localScale = Vector3.one * Mathf.Lerp(1f, bounceScale, curve);
            yield return null;
        }

        if (card != null) card.localScale = Vector3.one;
    }
}
