using UnityEngine;
using System.Collections.Generic;

// Knows the way through the shop: customers walk in through the door, and happy ones sit down and eat
public class GuestManager : MonoBehaviour
{
    public static GuestManager Instance;

    [Header("The Way Through The Shop")]
    public Transform outsidePoint;
    public Transform doorPoint;
    [Tooltip("Where customers turn off after they were served, so they don't bump into the next one")]
    public Transform turnPoint;

    [Header("Seats (blue arrow = towards the table)")]
    public Transform[] seats;
    [Range(0f, 1f)] public float sitChance = 0.8f;
    public float minEatingTime = 22f;
    public float maxEatingTime = 38f;

    private readonly Dictionary<Transform, CustomerWalker> seatedGuests = new Dictionary<Transform, CustomerWalker>();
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
        Transform seat = treat != null && Random.value < sitChance ? FindFreeSeat() : null;
        if (seat != null) seatedGuests[seat] = walker;
        walker.Leave(treat, seat, Random.Range(minEatingTime, maxEatingTime));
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

    // The shop is empty at night
    public void SendEveryoneHome()
    {
        foreach (CustomerWalker walker in walkers) Destroy(walker.gameObject);
    }
}
