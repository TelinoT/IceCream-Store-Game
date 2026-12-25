using UnityEngine;
using System.Collections;
using System.Collections.Generic;

// Moves a customer through the shop. The project only has an idle animation, so walking, sitting
// and eating are poses that are put on top of it.
public class CustomerWalker : MonoBehaviour
{
    private const float WalkSpeed = 2.3f;
    private const float StepsPerMeter = 1.5f;
    private const float SeatedHipHeight = 0.255f; // How far the hips are above the seat

    public bool IsWalking { get; private set; }
    public bool IsSeated => sitting > 0.5f;

    // The last customer still walks out while the game is already paused for the evening
    public static float DeltaTime => Time.timeScale == 0f ? Time.unscaledDeltaTime : Time.deltaTime;

    private Animator animator;
    private float stepPhase = 0f;
    private float walking = 0f;  // 0 = standing, 1 = walking
    private float sitting = 0f;  // 0 = standing, 1 = sitting
    private float holding = 0f;  // 0 = arm down, 1 = holds an ice cream
    private float licking = 0f;  // 0 = looking around, 1 = head at the ice cream
    private Vector3 modelRestPosition;

    private Transform treat;
    private Transform treatFood; // Everything that isn't the cone or cup

    void Awake()
    {
        GuestManager.Instance.Register(this);
    }

    void OnDestroy()
    {
        if (GuestManager.Instance != null) GuestManager.Instance.Unregister(this);
        if (treat != null) Destroy(treat.gameObject);
    }

    public IEnumerator WalkIn()
    {
        GuestManager shop = GuestManager.Instance;
        Vector3 counterPosition = transform.position;
        Quaternion counterRotation = transform.rotation;
        
        transform.position = OnFloor(shop.outsidePoint.position);
        FaceTowards(shop.doorPoint.position, 1f);

        yield return WalkAlong(shop.doorPoint.position, counterPosition);
        yield return TurnTo(counterRotation);
    }

    public void Leave(GameObject boughtIceCream, Transform seat, float eatingTime)
    {
        if (TryGetComponent(out Collider body)) body.enabled = false;
        if (boughtIceCream != null) Hold(boughtIceCream);
        StartCoroutine(LeaveRoutine(seat, eatingTime));
    }

    private IEnumerator LeaveRoutine(Transform seat, float eatingTime)
    {
        GuestManager shop = GuestManager.Instance;
        yield return WalkAlong(shop.turnPoint.position);

        if (seat != null)
        {
            // Walk up to the side of the chair that is closer
            Vector3 left = seat.position - seat.right * 0.6f;
            Vector3 right = seat.position + seat.right * 0.6f;
            Vector3 besideSeat = Vector3.Distance(left, shop.turnPoint.position) < Vector3.Distance(right, shop.turnPoint.position) ? left : right;

            yield return WalkAlong(besideSeat);
            yield return HopTo(seat.position, seat.forward, true);
            yield return Eat(eatingTime);
            yield return HopTo(besideSeat, besideSeat - seat.position, false);
        }

        yield return WalkAlong(shop.doorPoint.position, shop.outsidePoint.position);
        Destroy(gameObject);
    }

    // --- MOVEMENT ---

    private Vector3 OnFloor(Vector3 position) => new Vector3(position.x, transform.position.y, position.z);

    private IEnumerator WalkAlong(params Vector3[] points)
    {
        IsWalking = true;
        foreach (Vector3 point in points)
        {
            Vector3 target = OnFloor(point);
            while (Vector3.Distance(transform.position, target) > 0.02f)
            {
                FaceTowards(target, 1f - Mathf.Exp(-9f * DeltaTime));
                transform.position = Vector3.MoveTowards(transform.position, target, WalkSpeed * DeltaTime);
                yield return null;
            }
        }
        IsWalking = false;
    }

    // The models look backwards inside of the customer
    private void FaceTowards(Vector3 target, float amount)
    {
        Vector3 direction = target - transform.position;
        direction.y = 0f;
        if (direction.sqrMagnitude < 0.0001f) return;
        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(-direction), amount);
    }

    private IEnumerator TurnTo(Quaternion rotation)
    {
        Quaternion start = transform.rotation;
        for (float t = 0f; t < 1f; t += DeltaTime / 0.25f)
        {
            transform.rotation = Quaternion.Slerp(start, rotation, t);
            yield return null;
        }
        transform.rotation = rotation;
    }

    private IEnumerator HopTo(Vector3 position, Vector3 direction, bool sitDown)
    {
        Vector3 start = transform.position;
        Quaternion startRotation = transform.rotation;
        direction.y = 0f;
        Quaternion endRotation = Quaternion.LookRotation(-direction);

        for (float t = 0f; t < 1f; t += DeltaTime / 0.5f)
        {
            float easeT = Mathf.SmoothStep(0f, 1f, t);
            transform.position = Vector3.Lerp(start, OnFloor(position), easeT) + Vector3.up * Mathf.Sin(t * Mathf.PI) * 0.25f;
            transform.rotation = Quaternion.Slerp(startRotation, endRotation, easeT);
            sitting = sitDown ? easeT : 1f - easeT;
            seatHeight = sitDown ? position.y : seatHeight;
            yield return null;
        }

        transform.position = new Vector3(position.x, start.y, position.z);
        transform.rotation = endRotation;
        sitting = sitDown ? 1f : 0f;
    }

    private float seatHeight;

    // --- EATING ---

    private void Hold(GameObject iceCream)
    {
        treat = iceCream.transform;
        treatFood = treat.Find(IceCreamStack.FoodName);
    }

    private IEnumerator Eat(float duration)
    {
        int bites = 7;
        for (int bite = 1; bite <= bites; bite++)
        {
            float pause = duration / bites - 1f;
            for (float t = 0f; t < pause; t += DeltaTime) yield return null;

            // Head down, take a bite, head up
            for (float t = 0f; t < 1f; t += DeltaTime)
            {
                licking = Mathf.Sin(t * Mathf.PI);
                if (treatFood != null) treatFood.localScale = Vector3.one * Mathf.Lerp(1f, 0.25f, (bite - 1 + t) / bites);
                yield return null;
            }
            licking = 0f;
        }

        // The rest disappears with the last bite
        if (treat != null) Destroy(treat.gameObject);
    }

    // --- POSES ---

    void LateUpdate()
    {
        if (animator == null)
        {
            // The spawner picks one of many models shortly after the customer appears
            animator = GetComponentInChildren<Animator>();
            if (animator == null) return;
            animator.updateMode = AnimatorUpdateMode.UnscaledTime;
            animator.applyRootMotion = false;
            modelRestPosition = animator.transform.localPosition;
        }

        float dt = DeltaTime;
        walking = Mathf.MoveTowards(walking, IsWalking ? 1f : 0f, dt * 6f);
        holding = Mathf.MoveTowards(holding, treat != null ? 1f : 0f, dt * 4f);
        if (IsWalking) stepPhase += WalkSpeed * dt * StepsPerMeter * Mathf.PI;

        Transform model = animator.transform;
        float step = Mathf.Sin(stepPhase);
        float swing = Mathf.Cos(stepPhase);
        
        // A little bounce with every step
        model.localPosition = modelRestPosition + Vector3.up * Mathf.Abs(swing) * 0.05f * walking;
        if (sitting > 0f)
        {
            Transform hips = animator.GetBoneTransform(HumanBodyBones.Hips);
            float drop = seatHeight + SeatedHipHeight - hips.position.y;
            model.position += Vector3.up * drop * sitting;
        }

        // Legs (negative = forwards)
        Bend(HumanBodyBones.LeftUpperLeg, Mathf.Lerp(-step * 32f * walking, -86f, sitting));
        Bend(HumanBodyBones.RightUpperLeg, Mathf.Lerp(step * 32f * walking, -86f, sitting));
        Bend(HumanBodyBones.LeftLowerLeg, Mathf.Lerp((8f + Mathf.Max(0f, swing) * 45f) * walking, 80f, sitting));
        Bend(HumanBodyBones.RightLowerLeg, Mathf.Lerp((8f + Mathf.Max(0f, -swing) * 45f) * walking, 80f, sitting));

        // Arms swing against the legs, the right one holds the ice cream
        Bend(HumanBodyBones.LeftUpperArm, step * 28f * walking * (1f - sitting) - 25f * sitting);
        Bend(HumanBodyBones.LeftLowerArm, -20f * walking - 45f * sitting);
        Bend(HumanBodyBones.RightUpperArm, Mathf.Lerp(-step * 28f * walking, -38f - licking * 12f, holding));
        Bend(HumanBodyBones.RightLowerArm, Mathf.Lerp(-20f * walking - 45f * sitting, -88f, holding));

        // Seated guests look around while they enjoy it
        float look = Mathf.Sin((Time.unscaledTime + GetInstanceID() % 10) * 0.9f) * 14f * sitting * (1f - licking);
        Transform head = animator.GetBoneTransform(HumanBodyBones.Head);
        if (head != null) head.rotation = Quaternion.AngleAxis(look, Vector3.up) * Quaternion.AngleAxis(licking * 16f, model.right) * head.rotation;

        CarryTreat(model);
    }

    private void Bend(HumanBodyBones bone, float angle)
    {
        Transform part = animator.GetBoneTransform(bone);
        if (part != null) part.rotation = Quaternion.AngleAxis(angle, animator.transform.right) * part.rotation;
    }

    private void CarryTreat(Transform model)
    {
        if (treat == null) return;

        Transform hand = animator.GetBoneTransform(HumanBodyBones.RightHand);
        if (hand == null) return;
        treat.position = hand.position + model.forward * 0.07f - Vector3.up * 0.05f;
        treat.rotation = Quaternion.Euler(0f, model.eulerAngles.y, 0f);
    }
}
