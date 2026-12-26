using UnityEngine;
using System.Collections;
using System.Collections.Generic;

// Moves a customer through the shop. Walking, talking and sitting are animations (Customer.controller),
// everything that has to reach a certain place, like taking an ice cream, moves the arms on top of them.
public class CustomerWalker : MonoBehaviour
{
    private const float WalkSpeed = 1.85f;
    private const float Acceleration = 6f;
    private const float WalkAnimationSpeed = 1.2f; // Meters per second at which the feet don't slide
    private const float ArmLength = 0.5f; // The arm positions below are meant for this length
    // The walk animation hangs its head, pulls the shoulders back and swings the arms only backwards, this corrects it
    private const float WalkSpineLift = 6f, WalkHeadLift = 8f, WalkArmSwing = 14f;
    private const float WalkShoulders = 0.095f; // How far they come forward
    private const float SeatedHipHeight = 0.255f; // How far the hips are above the seat

    public bool IsWalking { get; private set; }
    public bool IsSeated => sitting > 0.5f;

    // The last customer still walks out while the game is already paused for the evening
    public static float DeltaTime => Time.timeScale == 0f ? Time.unscaledDeltaTime : Time.deltaTime;

    private Animator animator;
    private float pace;           // Nobody walks at exactly the same speed
    private float currentSpeed = 0f;
    private int steps = 0;
    private float walking = 0f;  // 0 = standing, 1 = walking
    private float sitting = 0f;  // 0 = standing, 1 = sitting
    private float holding = 0f;  // 0 = arm down, 1 = holds an ice cream
    private float licking = 0f;  // 0 = looking around, 1 = head at the ice cream
    private Vector3 modelRestPosition;

    // Gestures at the counter, each one blends in and out
    private float cheering = 0f, reaching = 0f, waving = 0f, disagreeing = 0f, impatient = 0f;
    private bool isCheering, isReaching, isWaving, isDisagreeing;
    private enum CheerStyle { Delighted, ThumbsUp, Clap }
    private CheerStyle cheerStyle;
    private float cheerTime = 0f;
    private float upperBody = 0f; // How much of the talking, thumbs up and folded arms is visible
    private string upperBodyState;
    private Transform lookTarget;
    private float lookingAt = 0f;
    private float presenting = 0f; // Holds the ice cream in front of the body, not behind the register
    private float nod = 0f;
    private float grab = 1f; // 0 = the ice cream still stands on the counter, 1 = it is in the hand
    private Vector3 grabStart;
    
    public bool IsImpatient { get; set; }
    public bool IsSpeaking { get; set; }

    // How high this person sounds, always the same for the same look
    public float Voice
    {
        get
        {
            CustomerOutfit look = GetComponentInChildren<CustomerOutfit>(); // Only finds the one that is visible
            if (look == null) return 1f;
            float own = Mathf.Abs(Animator.StringToHash(look.name) % 100) / 100f; // 0 to 1
            return (look.name.Contains("_Male_") ? 0.72f : 1f) + own * 0.16f;
        }
    }

    private Transform treat;
    private bool isCone;
    private Transform treatFood; // Everything that isn't the cone or cup

    void Awake()
    {
        GuestManager.Instance.Register(this);
        pace = Random.Range(0.92f, 1.08f);
    }

    void OnDestroy()
    {
        if (GuestManager.Instance != null) GuestManager.Instance.Unregister(this);
        if (treat != null) Destroy(treat.gameObject);
    }

    public IEnumerator WalkIn(float delay = 0f)
    {
        GuestManager shop = GuestManager.Instance;
        Vector3 counterPosition = transform.position;
        Quaternion counterRotation = transform.rotation;
        
        transform.position = OnFloor(shop.outsidePoint.position);
        if (ShopCat.Instance != null) ShopCat.Instance.Watch(transform);
        FaceTowards(shop.doorPoint.position, 1f);
        if (delay > 0f) yield return Wait(delay);

        yield return WalkAlong(shop.doorPoint.position, counterPosition);
        yield return TurnTo(counterRotation);
        StartCoroutine(Gesture(on => isWaving = on, 0.9f)); // Hello!
    }

    // --- GESTURES ---

    private IEnumerator Gesture(System.Action<bool> set, float duration)
    {
        set(true);
        yield return Wait(duration);
        set(false);
    }

    private static IEnumerator Wait(float duration)
    {
        for (float t = 0f; t < duration; t += DeltaTime) yield return null;
    }

    public void Cheer()
    {
        cheerStyle = (CheerStyle)Random.Range(0, 3);
        cheerTime = 0f;
        lookTarget = null; // Looks up, so that the smile is visible
        StartCoroutine(Gesture(on => isCheering = on, 0.85f));
    }

    // Follows something with the eyes, like the ice cream on its way over the counter
    public void LookAt(Transform target) => lookTarget = target;
    public void Disagree() => StartCoroutine(Gesture(on => isDisagreeing = on, 1.3f));

    // Little nods while talking
    public void Nod() => StartCoroutine(NodRoutine());

    private IEnumerator NodRoutine()
    {
        for (float t = 0f; t < 1f; t += DeltaTime / 0.6f)
        {
            nod = Mathf.Abs(Mathf.Sin(t * Mathf.PI * 2f)) * 0.7f;
            yield return null;
        }
        nod = 0f;
    }

    // Reaches over the counter and picks the ice cream up
    public IEnumerator Take(GameObject iceCream)
    {
        grabStart = iceCream.transform.position;
        isReaching = true;
        yield return Wait(0.34f);

        grab = 0f;
        Hold(iceCream);
        AudioManager.Instance.Play("CupGrab");
        isReaching = false;
        for (float t = 0f; t < 1f; t += DeltaTime / 0.45f)
        {
            grab = Mathf.SmoothStep(0f, 1f, t);
            yield return null;
        }
        grab = 1f;
    }

    // The first lick, and a happy nod
    public IEnumerator Taste()
    {
        AudioManager.Instance.Play("Lick");
        for (float t = 0f; t < 1f; t += DeltaTime / 0.7f)
        {
            licking = Mathf.Sin(t * Mathf.PI);
            yield return null;
        }
        licking = 0f;

        for (float t = 0f; t < 1f; t += DeltaTime / 0.5f)
        {
            nod = Mathf.Abs(Mathf.Sin(t * Mathf.PI * 2f));
            yield return null;
        }
        nod = 0f;
    }

    public void Leave(GameObject boughtIceCream, Transform seat, float eatingTime, float delay = 0f)
    {
        if (TryGetComponent(out Collider body)) body.enabled = false;
        IsImpatient = false;
        IsSpeaking = false;
        lookTarget = null;
        if (boughtIceCream != null && treat == null) Hold(boughtIceCream);
        StartCoroutine(LeaveRoutine(seat, eatingTime, delay));
    }

    private IEnumerator LeaveRoutine(Transform seat, float eatingTime, float delay)
    {
        if (delay > 0f) yield return Wait(delay);
        GuestManager shop = GuestManager.Instance;
        if (treat != null) yield return Gesture(on => isWaving = on, 0.8f); // Goodbye!
        yield return WalkAlong(shop.turnPoint.position);

        if (seat != null)
        {
            // Walk up to the side of the chair that is closer
            Vector3 left = seat.position - seat.right * 0.6f;
            Vector3 right = seat.position + seat.right * 0.6f;
            Vector3 besideSeat = Vector3.Distance(left, shop.turnPoint.position) < Vector3.Distance(right, shop.turnPoint.position) ? left : right;

            yield return WalkAlong(besideSeat);
            yield return SitDown(seat);
            yield return Eat(eatingTime);
            yield return StandUp(besideSeat);
        }

        yield return WalkAlong(shop.doorPoint.position, shop.outsidePoint.position);
        Destroy(gameObject);
    }

    // --- MOVEMENT ---

    private Vector3 OnFloor(Vector3 position) => new Vector3(position.x, transform.position.y, position.z);

    private IEnumerator WalkAlong(params Vector3[] points)
    {
        IsWalking = true;
        Play("Walk", 0.2f);
        for (int i = 0; i < points.Length; i++)
        {
            Vector3 target = OnFloor(points[i]);
            bool isLast = i == points.Length - 1;
            while (Vector3.Distance(transform.position, target) > (isLast ? 0.01f : 0.15f))
            {
                // Starts softly and slows down before the end
                float wanted = WalkSpeed * pace;
                if (isLast) wanted = Mathf.Min(wanted, Mathf.Sqrt(2f * Acceleration * Vector3.Distance(transform.position, target)) + 0.1f);
                currentSpeed = Mathf.MoveTowards(currentSpeed, wanted, Acceleration * DeltaTime);

                FaceTowards(target, 1f - Mathf.Exp(-9f * DeltaTime));
                transform.position = Vector3.MoveTowards(transform.position, target, currentSpeed * DeltaTime);
                yield return null;
            }
        }
        currentSpeed = 0f;
        IsWalking = false;
        Play("Idle", 0.25f);
    }

    private void Play(string state, float fadeTime)
    {
        if (animator != null) animator.CrossFadeInFixedTime(state, fadeTime, 0);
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

    // Slides in from the side of the chair while sitting down
    private IEnumerator SitDown(Transform seat)
    {
        Vector3 start = transform.position;
        Quaternion startRotation = transform.rotation;
        Vector3 direction = seat.forward;
        direction.y = 0f;
        Quaternion endRotation = Quaternion.LookRotation(-direction);
        seatPosition = seat.position;

        Play("SitDown", 0.2f);
        AudioManager.Instance.PlayAt("Chair", transform.position);
        for (float t = 0f; t < 1f; t += DeltaTime / 1.15f)
        {
            float slide = Mathf.SmoothStep(0f, 1f, t / 0.6f);
            transform.position = Vector3.Lerp(start, OnFloor(seatPosition), slide);
            transform.rotation = Quaternion.Slerp(startRotation, endRotation, slide);
            sitting = Mathf.SmoothStep(0f, 1f, (t - 0.25f) / 0.6f);
            yield return null;
        }
        transform.SetPositionAndRotation(OnFloor(seatPosition), endRotation);
        sitting = 1f;
        Play("Sit", 0.2f);
    }

    private IEnumerator StandUp(Vector3 besideSeat)
    {
        Vector3 start = transform.position;
        Quaternion startRotation = transform.rotation;
        Quaternion endRotation = Quaternion.LookRotation(start - OnFloor(besideSeat));

        Play("StandUp", 0.15f);
        AudioManager.Instance.PlayAt("Chair", transform.position, 1.1f);
        for (float t = 0f; t < 1f; t += DeltaTime / 1f)
        {
            float slide = Mathf.SmoothStep(0f, 1f, (t - 0.35f) / 0.65f);
            transform.position = Vector3.Lerp(start, OnFloor(besideSeat), slide);
            transform.rotation = Quaternion.Slerp(startRotation, endRotation, slide);
            sitting = 1f - Mathf.SmoothStep(0f, 1f, (t - 0.25f) / 0.5f);
            yield return null;
        }
        sitting = 0f;
    }

    private Vector3 seatPosition;

    // --- EATING ---

    private void Hold(GameObject iceCream)
    {
        treat = iceCream.transform;
        treatFood = treat.Find(IceCreamStack.FoodName);
        isCone = false;
        foreach (DraggableBase part in iceCream.GetComponentsInChildren<DraggableBase>()) isCone |= part.isCone;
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
            animator.runtimeAnimatorController = GuestManager.Instance.animations;
            animator.updateMode = AnimatorUpdateMode.UnscaledTime;
            animator.applyRootMotion = false;
            modelRestPosition = animator.transform.localPosition;
            animator.Play(IsWalking ? "Walk" : "Idle", 0, Random.value);
        }

        float dt = DeltaTime;
        holding = Mathf.MoveTowards(holding, treat != null ? 1f : 0f, dt * 4f);
        cheering = Mathf.MoveTowards(cheering, isCheering ? 1f : 0f, dt * 5f);
        reaching = Mathf.MoveTowards(reaching, isReaching ? 1f : 0f, dt * 3.2f);
        waving = Mathf.MoveTowards(waving, isWaving ? 1f : 0f, dt * 4f);
        disagreeing = Mathf.MoveTowards(disagreeing, isDisagreeing ? 1f : 0f, dt * 4f);
        impatient = Mathf.MoveTowards(impatient, IsImpatient ? 1f : 0f, dt * 1.5f);
        lookingAt = Mathf.MoveTowards(lookingAt, lookTarget != null ? 1f : 0f, dt * 4f);
        walking = Mathf.MoveTowards(walking, IsWalking ? 1f : 0f, dt * 4.5f);
        cheerTime += dt;

        TakeSteps();
        ShowUpperBody(dt);

        Transform model = animator.transform;
        model.localPosition = modelRestPosition;
        if (sitting > 0f)
        {
            // The hips belong exactly on the chair, no matter how tall somebody is
            Vector3 hips = animator.GetBoneTransform(HumanBodyBones.Hips).position;
            Vector3 onChair = seatPosition + Vector3.up * SeatedHipHeight * model.lossyScale.y;
            model.position += (onChair - hips) * sitting;
        }

        MoveBody(model);
        MoveArms(model, dt);
        CarryTreat(model);
    }

    private void TakeSteps()
    {
        AnimatorStateInfo state = animator.GetCurrentAnimatorStateInfo(0);
        animator.SetFloat("WalkSpeed", Mathf.Max(0.5f, currentSpeed / (WalkAnimationSpeed * animator.transform.lossyScale.y)));
        if (!IsWalking || !state.IsName("Walk")) return;

        // A foot touches the floor at the beginning and in the middle of the animation
        int newSteps = Mathf.FloorToInt(state.normalizedTime * 2f);
        if (newSteps != steps && transform.position.x < GuestManager.Instance.doorPoint.position.x) AudioManager.Instance.PlayAt("Footstep", transform.position);
        steps = newSteps;
    }

    // Talks with the hands, gives a thumbs up or folds the arms
    private void ShowUpperBody(float dt)
    {
        string wanted = null;
        if (isCheering && cheerStyle == CheerStyle.ThumbsUp) wanted = "ThumbsUp";
        else if (treat == null && !isReaching && !IsWalking && !isDisagreeing && !isCheering)
        {
            if (IsSpeaking) wanted = "Talk";
            else if (IsImpatient) wanted = "FoldArms";
        }

        if (wanted != null && wanted != upperBodyState)
        {
            if (upperBody > 0.05f) animator.CrossFadeInFixedTime(wanted, 0.25f, 1, wanted == "ThumbsUp" ? 0f : float.NegativeInfinity);
            else animator.Play(wanted, 1, 0f);
        }
        if (wanted != null || upperBody <= 0f) upperBodyState = wanted;

        upperBody = Mathf.MoveTowards(upperBody, wanted != null ? 1f : 0f, dt * (wanted != null ? 4f : 2.5f));
        animator.SetLayerWeight(1, Mathf.SmoothStep(0f, 1f, upperBody));
    }

    private void MoveBody(Transform model)
    {
        float reach = Mathf.SmoothStep(0f, 1f, ReachAmount);
        float happy = Mathf.SmoothStep(0f, 1f, cheering);
        Transform spine = animator.GetBoneTransform(HumanBodyBones.Spine);
        if (spine != null)
        {
            // Leans over to the ice cream, and sways a bit when happy
            spine.rotation = Quaternion.AngleAxis(Mathf.Sin(cheerTime * 14f) * 4f * happy, model.forward)
                             * Quaternion.AngleAxis(12f * reach + 5f * licking - 3f * happy - WalkSpineLift * walking, model.right) * spine.rotation;
        }

        if (walking > 0f)
        {
            RelaxShoulder(model, HumanBodyBones.LeftShoulder, HumanBodyBones.LeftUpperArm);
            RelaxShoulder(model, HumanBodyBones.RightShoulder, HumanBodyBones.RightUpperArm);
        }

        Transform head = animator.GetBoneTransform(HumanBodyBones.Head);
        if (head == null) return;

        // Seated guests look around while they enjoy it
        float look = Mathf.Sin((Time.unscaledTime + GetInstanceID() % 10) * 0.9f) * 14f * sitting * (1f - licking);
        look += Mathf.Sin(Time.unscaledTime * 9f) * 17f * Mathf.SmoothStep(0f, 1f, disagreeing);
        look += Mathf.Sin(Time.unscaledTime * 1.3f) * 16f * impatient * (1f - licking);
        float lower = licking * 12f + nod * 12f + disagreeing * 7f + reach * 5f - happy * 9f - WalkHeadLift * walking;
        head.rotation = Quaternion.AngleAxis(look, Vector3.up) * Quaternion.AngleAxis(lower, model.right) * head.rotation;

        if (lookingAt <= 0f || lookTarget == null) return;
        Vector3 toTarget = lookTarget.position + Vector3.up * 0.1f - head.position;
        Quaternion turn = Quaternion.FromToRotation(model.forward, toTarget);
        turn = Quaternion.RotateTowards(Quaternion.identity, turn, 16f);
        head.rotation = Quaternion.Slerp(Quaternion.identity, turn, Mathf.SmoothStep(0f, 1f, lookingAt) * (1f - licking)) * head.rotation;
    }

    private void RelaxShoulder(Transform model, HumanBodyBones shoulderBone, HumanBodyBones armBone)
    {
        Transform shoulder = animator.GetBoneTransform(shoulderBone), arm = animator.GetBoneTransform(armBone);
        if (shoulder == null || arm == null) return;

        Vector3 toArm = arm.position - shoulder.position;
        Vector3 relaxed = toArm + model.forward * (WalkShoulders * model.lossyScale.y * walking);
        shoulder.rotation = Quaternion.FromToRotation(toArm, relaxed) * shoulder.rotation;
        arm.rotation = Quaternion.AngleAxis(-WalkArmSwing * walking, model.right) * arm.rotation;
    }

    // 1 = the hand is at the ice cream on the counter
    private float ReachAmount => treat != null ? 1f - grab : reaching;

    // --- ARMS ---

    private void MoveArms(Transform model, float dt)
    {
        // Holding an ice cream: in front of the body at the counter, not behind the register
        presenting = Mathf.MoveTowards(presenting, treat != null && !IsWalking && sitting <= 0f ? 1f : 0f, dt * 3.5f);
        float carry = Mathf.Max(Mathf.SmoothStep(0f, 1f, holding), Mathf.SmoothStep(0f, 1f, reaching));
        if (carry > 0f)
        {
            Vector3 hold = Vector3.Lerp(new Vector3(0.02f, -0.17f, 0.34f), new Vector3(-0.15f, -0.12f, 0.36f), Mathf.SmoothStep(0f, 1f, presenting));
            hold = Vector3.Lerp(hold, new Vector3(-0.13f, -0.03f, 0.27f), licking);
            Vector3 target = ArmPoint(model, false, hold);
            target = Vector3.Lerp(target, grabStart + Vector3.up * 0.06f, Mathf.SmoothStep(0f, 1f, ReachAmount));
            PlaceHand(model, false, target, new Vector3(0.35f, -1f, -0.3f), carry);
        }

        // Hello and goodbye, with the free hand
        if (waving > 0f)
        {
            const bool isLeft = true; // The other one is behind the register, or holds the ice cream
            float raised = Mathf.SmoothStep(0f, 1f, waving);
            float swing = Mathf.Sin(Time.unscaledTime * 11f);
            PlaceHand(model, isLeft, ArmPoint(model, isLeft, new Vector3(0.09f + swing * 0.05f, 0.06f, 0.24f)), new Vector3(0.5f, -1f, 0f), raised);
            TurnHand(model, isLeft, Quaternion.AngleAxis(swing * 16f, model.forward) * Vector3.up, -Side(model, isLeft), raised);
            OpenHand(isLeft, raised);
        }

        if (cheering <= 0f || cheerStyle == CheerStyle.ThumbsUp) return;

        float cheer = Mathf.SmoothStep(0f, 1f, cheering) * (1f - holding);
        bool isClapping = cheerStyle == CheerStyle.Clap;
        float apart = isClapping ? 0.05f + 0.12f * Mathf.Abs(Mathf.Sin(cheerTime * 10f)) : 0.05f;
        float height = isClapping ? -0.13f : -0.1f + Mathf.Abs(Mathf.Sin(cheerTime * 6f)) * 0.03f;
        foreach (bool isLeft in new[] { false, true })
        {
            // Both hands meet in front of the chest
            Vector3 side = Side(model, isLeft);
            Vector3 target = ChestPoint(model, height, 0.3f) + side * apart;
            PlaceHand(model, isLeft, target, new Vector3(0.6f, -1f, -0.1f), cheer);
            TurnHand(model, isLeft, Vector3.up + model.forward * 0.5f - side * 0.08f, Vector3.up * 0.5f - model.forward, cheer);
            OpenHand(isLeft, cheer);
        }
    }

    private Vector3 ChestPoint(Transform model, float up, float forward)
    {
        Vector3 left = ArmPoint(model, true, new Vector3(0f, up, forward));
        Vector3 right = ArmPoint(model, false, new Vector3(0f, up, forward));
        return (left + right) * 0.5f;
    }

    private static Vector3 Side(Transform model, bool isLeft) => isLeft ? -model.right : model.right;

    // A point next to the shoulder: x = away from the body, y = up, z = forwards
    private Vector3 ArmPoint(Transform model, bool isLeft, Vector3 offset)
    {
        Transform upper = animator.GetBoneTransform(isLeft ? HumanBodyBones.LeftUpperArm : HumanBodyBones.RightUpperArm);
        Transform lower = animator.GetBoneTransform(isLeft ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm);
        Transform hand = animator.GetBoneTransform(isLeft ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand);
        float scale = (Vector3.Distance(upper.position, lower.position) + Vector3.Distance(lower.position, hand.position)) / ArmLength;
        return upper.position + (Side(model, isLeft) * offset.x + Vector3.up * offset.y + model.forward * offset.z) * scale;
    }

    // Bends the arm so that the hand ends up at the target
    private void PlaceHand(Transform model, bool isLeft, Vector3 target, Vector3 elbow, float weight)
    {
        Transform upper = animator.GetBoneTransform(isLeft ? HumanBodyBones.LeftUpperArm : HumanBodyBones.RightUpperArm);
        Transform lower = animator.GetBoneTransform(isLeft ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm);
        Transform hand = animator.GetBoneTransform(isLeft ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand);

        float upperLength = Vector3.Distance(upper.position, lower.position);
        float lowerLength = Vector3.Distance(lower.position, hand.position);
        Vector3 toTarget = target - upper.position;
        float distance = Mathf.Clamp(toTarget.magnitude, Mathf.Abs(upperLength - lowerLength) + 0.01f, (upperLength + lowerLength) * 0.98f);
        Vector3 direction = toTarget.normalized;
        target = upper.position + direction * distance;

        Vector3 elbowSide = Side(model, isLeft) * elbow.x + Vector3.up * elbow.y + model.forward * elbow.z;
        elbowSide = Vector3.ProjectOnPlane(elbowSide, direction).normalized;
        float along = (upperLength * upperLength - lowerLength * lowerLength + distance * distance) / (2f * distance);
        Vector3 elbowPosition = upper.position + direction * along + elbowSide * Mathf.Sqrt(Mathf.Max(0f, upperLength * upperLength - along * along));

        Quaternion upperRest = upper.rotation, lowerRest = lower.localRotation;
        upper.rotation = Quaternion.FromToRotation(lower.position - upper.position, elbowPosition - upper.position) * upper.rotation;
        lower.rotation = Quaternion.FromToRotation(hand.position - lower.position, target - lower.position) * lower.rotation;
        Quaternion lowerGoal = lower.localRotation;
        upper.rotation = Quaternion.Slerp(upperRest, upper.rotation, weight);
        lower.localRotation = Quaternion.Slerp(lowerRest, lowerGoal, weight);
    }

    private void TurnHand(Transform model, bool isLeft, Vector3 fingersTowards, Vector3 thumbTowards, float weight)
    {
        Transform hand = animator.GetBoneTransform(isLeft ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand);
        Transform fingers = animator.GetBoneTransform(isLeft ? HumanBodyBones.LeftLittleProximal : HumanBodyBones.RightLittleProximal);
        Transform thumb = animator.GetBoneTransform(isLeft ? HumanBodyBones.LeftThumbProximal : HumanBodyBones.RightThumbProximal);
        if (fingers == null || thumb == null) return;

        Quaternion turn = Quaternion.LookRotation(fingersTowards, thumbTowards)
                          * Quaternion.Inverse(Quaternion.LookRotation(fingers.position - hand.position, thumb.position - hand.position));
        RotateHand(hand, Quaternion.Slerp(Quaternion.identity, turn, weight) * hand.rotation);
    }

    // A wrist can't twist: the forearm turns along with the hand, and the upper arm a little too
    private static void RotateHand(Transform hand, Quaternion goal)
    {
        Transform lower = hand.parent, upper = lower.parent;
        Vector3 forearm = (hand.position - lower.position).normalized;
        Quaternion turn = goal * Quaternion.Inverse(hand.rotation);
        float twist = 2f * Mathf.Atan2(Vector3.Dot(new Vector3(turn.x, turn.y, turn.z), forearm), turn.w) * Mathf.Rad2Deg;
        twist = Mathf.DeltaAngle(0f, twist);

        Vector3 elbow = lower.position;
        Quaternion lowerRotation = lower.rotation;
        upper.rotation = Quaternion.AngleAxis(twist * 0.2f, (elbow - upper.position).normalized) * upper.rotation;
        lower.rotation = Quaternion.AngleAxis(twist * 0.85f, forearm) * lowerRotation;
        hand.rotation = goal;
    }

    // Straightens the fingers
    private void OpenHand(bool isLeft, float weight)
    {
        Transform hand = animator.GetBoneTransform(isLeft ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand);
        Transform fingers = animator.GetBoneTransform(isLeft ? HumanBodyBones.LeftLittleProximal : HumanBodyBones.RightLittleProximal);
        Transform tips = animator.GetBoneTransform(isLeft ? HumanBodyBones.LeftLittleIntermediate : HumanBodyBones.RightLittleIntermediate);
        if (fingers == null || tips == null) return;

        Vector3 straight = fingers.position - hand.position;
        fingers.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(tips.position - fingers.position, straight), weight) * fingers.rotation;
        if (tips.childCount == 0) return;
        Quaternion open = Quaternion.FromToRotation(tips.GetChild(0).position - tips.position, tips.position - fingers.position);
        tips.rotation = Quaternion.Slerp(Quaternion.identity, open, weight) * tips.rotation;
    }

    private void CarryTreat(Transform model)
    {
        Transform hand = animator.GetBoneTransform(HumanBodyBones.RightHand);
        Transform fingers = animator.GetBoneTransform(HumanBodyBones.RightLittleProximal); // These models have one bone for all four fingers
        Transform thumb = animator.GetBoneTransform(HumanBodyBones.RightThumbProximal);
        if (treat == null || hand == null || fingers == null || thumb == null) return;

        // A cone stands in the closed fist with the thumb on top, a cup rests on the open palm
        Vector3 along = (fingers.position - hand.position).normalized;
        Vector3 thumbSide = Vector3.ProjectOnPlane(hand.forward, along).normalized; // The thumb bone itself sits lower on some models
        Vector3 forearm = hand.position - animator.GetBoneTransform(HumanBodyBones.RightLowerArm).position;
        forearm.y = 0f;
        Vector3 thumbTarget = isCone ? Vector3.up : Vector3.Cross(Vector3.up, forearm);
        Quaternion turn = Quaternion.LookRotation(forearm, thumbTarget) * Quaternion.Inverse(Quaternion.LookRotation(along, thumbSide));
        RotateHand(hand, Quaternion.Slerp(Quaternion.identity, turn, holding) * hand.rotation);

        along = (fingers.position - hand.position).normalized;
        Vector3 palm = Vector3.Cross(along, thumbTarget).normalized; // Where the palm looks
        Vector3 bottom = isCone
            ? Vector3.Lerp(hand.position, fingers.position, 0.6f) + palm * 0.04f + Vector3.down * 0.075f
            : Vector3.Lerp(hand.position, fingers.position, 0.85f) + palm * 0.03f;

        Vector3 axis = Vector3.Cross(along, palm);
        OpenHand(false, holding); // The animations already curl the fingers, each one differently
        Curl(fingers, axis, isCone ? 62f : 24f);
        Curl(animator.GetBoneTransform(HumanBodyBones.RightLittleIntermediate), axis, isCone ? 62f : 30f);
        if (isCone) Curl(thumb, axis, 25f);

        treat.position = Vector3.Lerp(grabStart, bottom, grab) + Vector3.up * Mathf.Sin(grab * Mathf.PI) * 0.06f;
        treat.rotation = Quaternion.Euler(0f, model.eulerAngles.y, 0f);
    }

    private void Curl(Transform bone, Vector3 axis, float angle)
    {
        if (bone != null) bone.rotation = Quaternion.AngleAxis(angle * holding, axis) * bone.rotation;
    }
}
