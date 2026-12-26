using System.Collections.Generic;
using UnityEngine;

// Crème brûlée: a caramel crust lies on the ice cream and has to be cracked with a few taps before every scoop
public class SugarCrust : MonoBehaviour
{
    private class Shard
    {
        public Transform transform;
        public Vector3 position;
        public Vector3 direction;   // Away from the middle of the tub
        public Quaternion crackedRotation = Quaternion.identity;
        public float crack = 0f;    // 0 = part of a closed crust
        public float targetCrack = 0f;
    }

    [Tooltip("All pieces of the crust are children of this")]
    public Transform crust;
    public ParticleSystem crumbs;
    public int tapsToCrack = 3;
    [Tooltip("Seconds until a new crust starts to form after a scoop was taken")]
    public float reformDelay = 0.8f;

    private const float ReformSpeed = 2.5f;

    private readonly List<Shard> shards = new List<Shard>();
    private IngredientDispenser tub;
    private int taps = 0;
    private float openness = 0f; // 0 = crust is closed, 1 = the pieces are gone
    private float reformTime = -1f;

    public bool IsBroken => taps >= tapsToCrack;

    void Awake()
    {
        tub = GetComponent<IngredientDispenser>();
        Vector3 middle = Vector3.zero;
        foreach (Transform piece in crust) middle += piece.localPosition / crust.childCount;
        foreach (Transform piece in crust)
        {
            Vector3 direction = piece.localPosition - middle;
            direction.y = 0f;
            shards.Add(new Shard { transform = piece, position = piece.localPosition, direction = direction.normalized });
        }
    }

    // Returns true if the tap was only for the crust, so no scoop is started yet
    public bool Tap(Vector3 position)
    {
        if (IsBroken) return false;

        taps++;
        crumbs.transform.position = position;
        crumbs.Emit(IsBroken ? 16 : 7);
        AudioManager.Instance.Play(IsBroken ? "CrustBreak" : "CrustCrack");
        if (IsBroken) Haptics.Medium();
        else Haptics.Light();

        // The pieces around the finger crack first
        shards.Sort((a, b) => (a.transform.position - position).sqrMagnitude.CompareTo((b.transform.position - position).sqrMagnitude));
        int cracked = Mathf.CeilToInt(shards.Count * (float)taps / tapsToCrack);
        for (int i = 0; i < cracked; i++)
        {
            shards[i].targetCrack = Mathf.Max(shards[i].targetCrack, (float)taps / tapsToCrack);
            shards[i].crackedRotation = Quaternion.Euler(Random.Range(-12f, 12f), Random.Range(-9f, 9f), Random.Range(-12f, 12f));
        }

        // The last tap goes straight over into scraping
        return !IsBroken;
    }

    public void ScoopTaken()
    {
        reformTime = reformDelay;
    }

    void Update()
    {
        if (reformTime >= 0f)
        {
            // An empty tub gets its crust back once it's refilled
            if (!tub.IsEmpty && !tub.IsRefilling) reformTime -= Time.deltaTime;
            if (reformTime < 0f)
            {
                taps = 0;
                foreach (Shard shard in shards) shard.targetCrack = 0f;
            }
        }

        openness = Mathf.MoveTowards(openness, IsBroken ? 1f : 0f, Time.deltaTime * (IsBroken ? 5f : ReformSpeed));
        float ease = openness * openness * (3f - 2f * openness);

        foreach (Shard shard in shards)
        {
            shard.crack = Mathf.MoveTowards(shard.crack, shard.targetCrack, Time.deltaTime * (shard.targetCrack > shard.crack ? 12f : ReformSpeed));
            shard.transform.localPosition = shard.position + shard.direction * ease * 0.012f + Vector3.up * Mathf.Sin(openness * Mathf.PI) * 0.03f;
            shard.transform.localRotation = Quaternion.Slerp(Quaternion.identity, shard.crackedRotation, shard.crack);
            shard.transform.localScale = Vector3.one * Mathf.Max(0.001f, (1f - 0.07f * shard.crack) * (1f - ease));
        }
    }
}
