using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using System.Collections.Generic;

// Everything that makes the end of the day a little party: confetti and a photo of the best ice cream
public class DaySummary : MonoBehaviour
{
    public static DaySummary Instance;

    [Header("Photo")]
    public RectTransform photo;
    public RawImage photoImage;
    public TMP_Text photoCaption;
    public Color photoBackground = new Color(1f, 0.9f, 0.86f);

    [Header("What People Loved Today")]
    public RectTransform lovedPage;
    public TMP_Text lovedTitle;
    public TMP_Text lovedText;
    public FlavorHeart[] lovedFlavors;

    [Header("Confetti")]
    public RectTransform confettiArea;
    public Sprite confettiSprite;
    public Color[] confettiColors;
    public int confettiCount = 50;

    private const int PhotoLayer = 31; // Not used by anything else, so only the ice cream is in the picture

    public int HappyCustomers { get; private set; }
    public int Tips { get; private set; }
    private int bestPrice;
    private RenderTexture photoTexture;
    private Vector2 photoPosition;
    private Quaternion photoRotation;
    private Vector2 lovedPosition;

    void Awake()
    {
        Instance = this;
        photoPosition = photo.anchoredPosition;
        photoRotation = photo.localRotation;
        lovedPosition = lovedPage.anchoredPosition;
    }

    void OnDestroy()
    {
        if (photoTexture != null) photoTexture.Release();
    }

    public void BeginDay()
    {
        HappyCustomers = 0;
        Tips = 0;
        bestPrice = 0;
    }

    // "perfectOrder" is the recipe if the ice cream was exactly right, otherwise null
    public void ReportCustomer(bool isHappy, IceCreamRecipe perfectOrder)
    {
        if (isHappy) HappyCustomers++;
        if (perfectOrder == null || perfectOrder.price <= bestPrice) return;

        bestPrice = perfectOrder.price;
        TakePhoto();
    }

    public void ReportTip(int amount) => Tips += amount;

    // --- PHOTO ---

    private void TakePhoto()
    {
        IceCreamStack stack = IceCreamStack.Instance;
        stack.Settle();

        Renderer[] parts = stack.visualParent.GetComponentsInChildren<Renderer>();
        if (parts.Length == 0) return;
        
        Bounds bounds = parts[0].bounds;
        Dictionary<GameObject, int> layers = new Dictionary<GameObject, int>();
        foreach (Renderer part in parts)
        {
            bounds.Encapsulate(part.bounds);
            layers[part.gameObject] = part.gameObject.layer;
            part.gameObject.layer = PhotoLayer;
        }

        if (photoTexture == null) photoTexture = new RenderTexture(512, 512, 24) { antiAliasing = 4 };

        GameObject cameraObject = new GameObject("PhotoCamera");
        Camera photoCamera = cameraObject.AddComponent<Camera>();
        photoCamera.enabled = false;
        photoCamera.clearFlags = CameraClearFlags.SolidColor;
        photoCamera.backgroundColor = photoBackground;
        photoCamera.cullingMask = 1 << PhotoLayer;
        photoCamera.fieldOfView = 24f;
        photoCamera.nearClipPlane = 0.02f;
        photoCamera.targetTexture = photoTexture;

        float size = Mathf.Max(bounds.size.y, bounds.size.x, bounds.size.z);
        cameraObject.transform.rotation = Quaternion.Euler(14f, Camera.main.transform.eulerAngles.y, 0f);
        cameraObject.transform.position = bounds.center - cameraObject.transform.forward * size * 2.9f;
        photoCamera.Render();

        foreach (KeyValuePair<GameObject, int> part in layers) part.Key.layer = part.Value;
        photoCamera.targetTexture = null;
        Destroy(cameraObject);
        photoImage.texture = photoTexture;
    }

    // --- PARTY ---

    // Called when the summary panel slides in. The game is paused then, so everything runs on unscaled time.
    public void Show()
    {
        photo.gameObject.SetActive(false);
        lovedPage.gameObject.SetActive(false);
        StartCoroutine(PartyRoutine());
        if (FlavorNotebook.PlayedDay.Count > 0) StartCoroutine(ShowLoved());
    }

    // A page of the notebook: what sold well, and the hearts that are new are drawn in
    private IEnumerator ShowLoved()
    {
        List<IceCreamIngredient> loved = new List<IceCreamIngredient>(FlavorNotebook.LovedToday);
        foreach (IceCreamIngredient flavor in FlavorNotebook.NewToday)
        {
            if (!loved.Contains(flavor)) loved.Add(flavor);
        }

        lovedTitle.text = string.Join("\n", FlavorNotebook.PlayedDay.ConvertAll(e => e.title));
        lovedText.text = FlavorNotebook.NewToday.Count > 0 ? "New in your notebook!" : loved.Count > 0 ? "People loved it!" : "You didn't find a favorite today.";
        for (int i = 0; i < lovedFlavors.Length; i++)
        {
            if (i < loved.Count) lovedFlavors[i].Show(loved[i], true);
            else lovedFlavors[i].gameObject.SetActive(false);
            if (i < loved.Count && FlavorNotebook.NewToday.Contains(loved[i])) lovedFlavors[i].heart.gameObject.SetActive(false);
        }

        yield return new WaitForSecondsRealtime(0.9f);
        lovedPage.gameObject.SetActive(true);
        AudioManager.Instance.Play("ButtonPop");
        yield return PanelMotion.Slide(lovedPage, lovedPosition + new Vector2(-600f, 0f), lovedPosition, 0.5f);

        for (int i = 0; i < Mathf.Min(loved.Count, lovedFlavors.Length); i++)
        {
            if (FlavorNotebook.NewToday.Contains(loved[i])) yield return lovedFlavors[i].DrawHeart(0.15f);
        }
    }

    private IEnumerator PartyRoutine()
    {
        yield return new WaitForSecondsRealtime(0.55f);

        if (HappyCustomers > 0)
        {
            AudioManager.Instance.Play("Perfect");
            Haptics.Light();
            for (int i = 0; i < confettiCount; i++) StartCoroutine(DropConfetti());
        }

        if (bestPrice > 0) yield return ShowPhoto();
    }

    private IEnumerator ShowPhoto()
    {
        photoCaption.text = "Best ice cream";
        photo.gameObject.SetActive(true);
        AudioManager.Instance.Play("ButtonPop");

        float elapsed = 0f;
        while (elapsed < 0.5f)
        {
            elapsed += Time.unscaledDeltaTime;
            float easeT = 1f - Mathf.Pow(1f - Mathf.Clamp01(elapsed / 0.5f), 3f);
            photo.anchoredPosition = Vector2.Lerp(photoPosition + new Vector2(500f, 250f), photoPosition, easeT);
            photo.localRotation = Quaternion.Slerp(Quaternion.Euler(0f, 0f, -60f), photoRotation, easeT);
            yield return null;
        }
        photo.anchoredPosition = photoPosition;
        photo.localRotation = photoRotation;
    }

    private IEnumerator DropConfetti()
    {
        yield return new WaitForSecondsRealtime(Random.Range(0f, 1.2f));

        GameObject piece = new GameObject("Confetti", typeof(RectTransform), typeof(Image));
        RectTransform rect = piece.GetComponent<RectTransform>();
        rect.SetParent(confettiArea, false);
        rect.sizeDelta = new Vector2(Random.Range(11f, 17f), Random.Range(17f, 27f));

        Image image = piece.GetComponent<Image>();
        image.sprite = confettiSprite;
        image.color = confettiColors[Random.Range(0, confettiColors.Length)];
        image.raycastTarget = false;

        Rect area = confettiArea.rect;
        Vector2 position = new Vector2(Random.Range(area.xMin, area.xMax), area.yMax + 40f);
        float speed = Random.Range(210f, 340f);
        float sway = Random.Range(30f, 80f);
        float phase = Random.Range(0f, 6f);
        float flip = Random.Range(4f, 9f);
        float spin = Random.Range(-160f, 160f);

        float elapsed = 0f;
        while (position.y > area.yMin - 40f)
        {
            float dt = Time.unscaledDeltaTime;
            elapsed += dt;
            position.y -= speed * dt;
            rect.anchoredPosition = position + Vector2.right * Mathf.Sin(elapsed * 2.5f + phase) * sway;
            rect.Rotate(0f, 0f, spin * dt);
            rect.localScale = new Vector3(1f, Mathf.Cos(elapsed * flip + phase), 1f);
            yield return null;
        }
        Destroy(piece);
    }

    // The panel may be closed before the last pieces have landed
    public void Hide()
    {
        StopAllCoroutines();
        foreach (Transform piece in confettiArea) Destroy(piece.gameObject);
    }
}
