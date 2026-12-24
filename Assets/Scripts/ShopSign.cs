using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;

public class ShopSign : MonoBehaviour
{
    [Header("Settings")]
    public float flipDuration = 0.5f;

    [Tooltip("Extra tappable space around the sign (0.3 = 30% of its size on each side)")]
    public float tapPadding = 0.3f;

    private bool isFlipping = false;
    private bool tapQueued = false;
    private Renderer[] signRenderers;

    void Awake()
    {
        signRenderers = GetComponentsInChildren<Renderer>();
    }

    void Update()
    {
        DayManager day = DayManager.Instance;
        if (isFlipping || day == null) return;

        bool isWaiting = day.isWaitingToOpen || day.isWaitingToClose;

        // Taps made while the camera is still arriving count too
        if (Input.GetMouseButtonDown(0) && (isWaiting || day.isGlidingToSign) && IsOnSign(Input.mousePosition))
        {
            tapQueued = true;
        }

        if (tapQueued && isWaiting)
        {
            tapQueued = false;
            StartCoroutine(HandleSignClick(day.isWaitingToOpen));
        }
    }

    // Checks the sign's area on screen, because its thin collider is easy to miss with a finger
    public bool IsOnSign(Vector2 screenPos)
    {
        Camera cam = Camera.main;
        if (cam == null || signRenderers.Length == 0 || IsOverButton(screenPos)) return false;

        Bounds bounds = signRenderers[0].bounds;
        foreach (Renderer r in signRenderers) bounds.Encapsulate(r.bounds);

        Vector2 min = Vector2.positiveInfinity;
        Vector2 max = Vector2.negativeInfinity;
        for (int i = 0; i < 8; i++)
        {
            Vector3 corner = bounds.center + Vector3.Scale(bounds.extents,
                new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
            Vector3 point = cam.WorldToScreenPoint(corner);
            if (point.z <= 0f) return false;

            min = Vector2.Min(min, point);
            max = Vector2.Max(max, point);
        }

        Vector2 padding = (max - min) * tapPadding;
        return screenPos.x >= min.x - padding.x && screenPos.x <= max.x + padding.x &&
               screenPos.y >= min.y - padding.y && screenPos.y <= max.y + padding.y;
    }

    private bool IsOverButton(Vector2 screenPos)
    {
        if (EventSystem.current == null) return false;

        List<RaycastResult> hits = new List<RaycastResult>();
        EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = screenPos }, hits);
        return hits.Exists(h => h.gameObject.GetComponentInParent<Selectable>() != null);
    }

    private IEnumerator HandleSignClick(bool isOpening)
    {
        isFlipping = true;
        AudioManager.Instance.Play("ButtonPop"); 

        // 1. Flip by exactly 180 degrees relative to its current orientation
        yield return StartCoroutine(FlipRoutine());

        // 2. Tiny pause so the player can see the change
        yield return new WaitForSecondsRealtime(0.5f);

        // 3. Notify DayManager to continue the sequence
        if (isOpening)
        {
            DayManager.Instance.ConfirmShopOpened();
        }
        else
        {
            DayManager.Instance.ConfirmShopClosed();
        }
        
        isFlipping = false;
    }

    private IEnumerator FlipRoutine()
    {
        float elapsed = 0f;
        Quaternion startRot = transform.localRotation;
        
        // Multiply by a 180-degree local Y rotation to always spin halfway relative to where it currently is
        Quaternion targetRot = startRot * Quaternion.Euler(0f, 180f, 0f);

        while (elapsed < flipDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = elapsed / flipDuration;
            float easeT = t * t * (3f - 2f * t);

            transform.localRotation = Quaternion.Lerp(startRot, targetRot, easeT);
            yield return null;
        }

        transform.localRotation = targetRot;

        //yield return new WaitForSeconds(1f);
    }
}