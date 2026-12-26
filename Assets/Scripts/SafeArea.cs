using UnityEngine;

// Keeps everything inside away from the notch and the round corners of the phone
[RequireComponent(typeof(RectTransform))]
public class SafeArea : MonoBehaviour
{
    public bool left = true;
    public bool right = true;

    private Rect lastArea;
    private int lastWidth;

    void OnEnable() => Apply();

    // The phone can be turned around while playing
    void Update()
    {
        if (Screen.safeArea != lastArea || Screen.width != lastWidth) Apply();
    }

    private void Apply()
    {
        lastArea = Screen.safeArea;
        lastWidth = Screen.width;
        if (lastWidth <= 0) return;

        RectTransform rect = (RectTransform)transform;
        rect.anchorMin = new Vector2(left ? lastArea.xMin / lastWidth : 0f, rect.anchorMin.y);
        rect.anchorMax = new Vector2(right ? lastArea.xMax / lastWidth : 1f, rect.anchorMax.y);
    }
}
