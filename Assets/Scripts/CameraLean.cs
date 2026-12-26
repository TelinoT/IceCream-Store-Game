using UnityEngine;

// The camera gently leans in while the player scoops, when an ice cream is finished and when a customer tries it
[RequireComponent(typeof(Camera))]
public class CameraLean : MonoBehaviour
{
    public static CameraLean Instance;

    [Tooltip("How much closer it gets while scooping (degrees of the field of view)")]
    public float scoopLean = 5f;
    public float finishedLean = 7f;
    public float customerLean = 4f;
    [Tooltip("Higher = slower and softer")]
    public float softness = 0.35f;

    private Camera cam;
    private float normalView;
    private float lean = 0f;
    private float leanSpeed = 0f;
    private float momentLean = 0f;
    private float momentEnd = 0f;

    void Awake()
    {
        Instance = this;
        cam = GetComponent<Camera>();
        normalView = cam.fieldOfView;
    }

    // Leans in for a short moment
    public void Focus(float amount, float seconds)
    {
        momentLean = amount;
        momentEnd = Time.time + seconds;
    }

    // For hard cuts, like turning around to the ice cream
    public void Snap()
    {
        lean = leanSpeed = momentEnd = 0f;
        cam.fieldOfView = normalView;
    }

    void LateUpdate()
    {
        // Between the days the camera is moved by the DayManager and the shops
        if (!DayManager.Instance.isDayActive || Time.timeScale == 0f || !MobileInputManager.Instance.enabled)
        {
            lean = leanSpeed = momentEnd = 0f;
            return;
        }

        float target = Time.time < momentEnd ? momentLean : 0f;
        if (MobileInputManager.Instance.IsCarving) target = Mathf.Max(target, scoopLean);

        lean = Mathf.SmoothDamp(lean, target, ref leanSpeed, softness);
        cam.fieldOfView = normalView - lean;
    }
}
