using UnityEngine;

// Swings open while a customer walks through
public class ShopDoor : MonoBehaviour
{
    [Tooltip("Where the hinge is, seen from the door's middle")]
    public Vector3 hingeOffset = new Vector3(0f, 0f, 0.6f);
    [Tooltip("Negative = swings out onto the street")]
    public float openAngle = -95f;
    public float openDistance = 1.3f;
    public float speed = 5f;
    [Tooltip("Sits on the hinge and holds the sign, so the sign swings along")]
    public Transform signHolder;

    private Vector3 closedPosition;
    private Quaternion closedRotation;
    private float currentAngle = 0f;
    private bool wasSomeoneNear = false, isClosing;

    void Start()
    {
        closedPosition = transform.position;
        closedRotation = transform.rotation;
    }

    void Update()
    {
        bool isSomeoneNear = false;
        foreach (CustomerWalker walker in GuestManager.Instance.Walkers)
        {
            Vector3 offset = walker.transform.position - closedPosition;
            offset.y = 0f;
            if (walker.IsWalking && offset.magnitude < openDistance) isSomeoneNear = true;
        }

        if (isSomeoneNear && !wasSomeoneNear) AudioManager.Instance.PlayAt("DoorBell", closedPosition);
        if (!isSomeoneNear && wasSomeoneNear) isClosing = true;
        wasSomeoneNear = isSomeoneNear;

        float target = isSomeoneNear ? openAngle : 0f;
        if (isSomeoneNear) isClosing = false;
        if (isClosing && Mathf.Abs(currentAngle) < 4f)
        {
            isClosing = false;
            AudioManager.Instance.PlayAt("DoorShut", closedPosition);
        }
        if (Mathf.Abs(currentAngle - target) < 0.05f) return;

        currentAngle = Mathf.Lerp(currentAngle, target, 1f - Mathf.Exp(-speed * CustomerWalker.DeltaTime));
        transform.SetPositionAndRotation(closedPosition, closedRotation);
        transform.RotateAround(closedPosition + hingeOffset, Vector3.up, currentAngle);
        if (signHolder != null) signHolder.rotation = Quaternion.Euler(0f, currentAngle, 0f);
    }
}
