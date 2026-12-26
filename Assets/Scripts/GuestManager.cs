using UnityEngine;
using System.Collections.Generic;

// Knows the way through the shop: customers walk in through the door, and happy ones sit down and eat
public class GuestManager : MonoBehaviour
{
    public static GuestManager Instance;

    [Tooltip("How customers walk, talk and sit")]
    public RuntimeAnimatorController animations;

    [Header("The Way Through The Shop")]
    public Transform outsidePoint;
    public Transform doorPoint;
    [Tooltip("Where customers turn off after they were served, so they don't bump into the next one")]
    public Transform turnPoint;

    [Header("Seats (blue arrow = towards the table)")]
    public Transform[] seats;
    [Tooltip("Everybody else takes the ice cream along")]
    [Range(0f, 1f)] public float sitChance = 0.5f;
    public float minEatingTime = 22f;
    public float maxEatingTime = 38f;

    private readonly Dictionary<Transform, CustomerWalker> seatedGuests = new Dictionary<Transform, CustomerWalker>();
    private bool lastSat;
    private int sameInARow;
    private readonly List<CustomerWalker> walkers = new List<CustomerWalker>();
    public IReadOnlyList<CustomerWalker> Walkers => walkers;

    void Awake()
    {
        Instance = this;
    }

    public void Register(CustomerWalker walker) => walkers.Add(walker);

    public void Unregister(CustomerWalker walker)
    {
        walkers.Remove(walker);
        foreach (Transform seat in seats)
        {
            if (seatedGuests.TryGetValue(seat, out CustomerWalker guest) && guest == walker) seatedGuests.Remove(seat);
        }
    }

    // "treat" is the ice cream they bought, or null if they leave without one
    public void SendOff(CustomerWalker walker, GameObject treat)
    {
        Transform seat = treat != null && WantsToSit() ? FindFreeSeat() : null;
        if (seat != null) seatedGuests[seat] = walker;
        walker.Leave(treat, seat, Random.Range(minEatingTime, maxEatingTime));
    }

    // Never more than two in a row do the same, so it always looks mixed
    private bool WantsToSit()
    {
        bool sits = Random.value < sitChance;
        if (sits == lastSat && sameInARow >= 2) sits = !sits;
        sameInARow = sits == lastSat ? sameInARow + 1 : 1;
        lastSat = sits;
        return sits;
    }

    // Two people who belong together sit down at the same table and leave at the same time
    public void SendOffTogether(CustomerWalker first, CustomerWalker second, GameObject treat, bool secondEats)
    {
        Transform firstSeat = null, secondSeat = null;
        // The seats of a table are next to each other in the list
        for (int i = 0; treat != null && i + 1 < seats.Length; i += 2)
        {
            if (seatedGuests.ContainsKey(seats[i]) || seatedGuests.ContainsKey(seats[i + 1])) continue;
            firstSeat = seats[i];
            secondSeat = seats[i + 1];
            seatedGuests[firstSeat] = first;
            seatedGuests[secondSeat] = second;
            break;
        }

        float eatingTime = Random.Range(minEatingTime, maxEatingTime);
        first.Leave(secondEats ? null : treat, firstSeat, eatingTime);
        second.Leave(secondEats ? treat : null, secondSeat, eatingTime, 0.6f);
    }

    private Transform FindFreeSeat()
    {
        List<Transform> freeSeats = new List<Transform>();
        foreach (Transform seat in seats)
        {
            if (!seatedGuests.ContainsKey(seat)) freeSeats.Add(seat);
        }
        return freeSeats.Count > 0 ? freeSeats[Random.Range(0, freeSeats.Count)] : null;
    }

    // True while a guest is on the way to the door or a chair
    public bool IsAnyoneWalking => walkers.Exists(w => !w.IsSeated);

    // The shop is empty at night
    public void SendEveryoneHome()
    {
        foreach (CustomerWalker walker in walkers) Destroy(walker.gameObject);
    }
}
