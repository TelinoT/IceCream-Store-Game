using UnityEngine;
using UnityEngine.UI;
using System.Collections;

// Coins and stars burst out of the buy button while the bought card bounces
public class PurchaseEffects : MonoBehaviour
{
    public static PurchaseEffects Instance;

    [Header("Sprites")]
    public Sprite coinSprite;
    public Sprite starSprite;

    [Header("Burst Settings")]
    public int pieceCount = 16;
    public float pieceSize = 55f;
    public float burstSpeed = 750f;
    public float gravity = 1900f;
    public float lifetime = 0.9f;

    [Header("Card Bounce")]
    public float bounceScale = 1.12f;
    public float bounceDuration = 0.35f;

    void Awake()
    {
        Instance = this;
    }

    public void Play(RectTransform button, Transform card)
    {
        Canvas canvas = button.GetComponentInParent<Canvas>().rootCanvas;

        for (int i = 0; i < pieceCount; i++)
        {
            Sprite sprite = i % 3 == 0 ? starSprite : coinSprite;
            if (sprite != null) StartCoroutine(FlyPiece(sprite, button.position, canvas));
        }

        StartCoroutine(BounceCard(card));
    }

    private IEnumerator FlyPiece(Sprite sprite, Vector3 startPos, Canvas canvas)
    {
        GameObject piece = new GameObject("PurchasePiece", typeof(RectTransform), typeof(Image));
        RectTransform rect = piece.GetComponent<RectTransform>();
        rect.SetParent(canvas.transform, false);
        rect.position = startPos;
        rect.sizeDelta = Vector2.one * pieceSize * Random.Range(0.6f, 1.1f);

        Image image = piece.GetComponent<Image>();
        image.sprite = sprite;
        image.preserveAspect = true;
        image.raycastTarget = false;
        if (sprite == starSprite) image.color = new Color(1f, 0.82f, 0.3f);

        float angle = Random.Range(25f, 155f) * Mathf.Deg2Rad;
        Vector2 velocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * burstSpeed * Random.Range(0.6f, 1.1f);
        float spin = Random.Range(-360f, 360f);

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
