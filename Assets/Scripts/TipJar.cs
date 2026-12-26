using UnityEngine;
using System.Collections;
using System.Collections.Generic;

// Tips hop into the jar on the counter, which fills up over the day
public class TipJar : MonoBehaviour
{
    public static TipJar Instance;

    public GameObject coinPrefab;
    [Tooltip("The middle of the jar's opening")]
    public Transform opening;
    [Tooltip("The jar's bottom, where the first coins land")]
    public Transform bottom;

    [Header("Filling")]
    public int coinsPerDollar = 2;
    public int maxCoins = 44;
    public int coinsPerLayer = 4;
    public float layerHeight = 0.0078f;
    public float innerRadius = 0.043f;
    public float coinRadius = 0.017f;

    private readonly List<GameObject> coins = new List<GameObject>();
    private Vector3 jarScale;
    private Coroutine wobble;

    void Awake()
    {
        Instance = this;
        jarScale = transform.localScale;
    }

    public void AddTip(int dollars, Vector3 from)
    {
        StartCoroutine(DropCoins(dollars * coinsPerDollar, from));
        StartCoroutine(ShowTip(dollars));
    }

    // Shows the amount as soon as the first coin lands
    private IEnumerator ShowTip(int dollars)
    {
        yield return new WaitForSeconds(0.55f);
        EconomyManager.Instance.ShowAmount(dollars, opening.position + Vector3.up * 0.06f);
    }

    // The money is already in the bank, so the jar starts empty every morning
    public void Empty()
    {
        StopAllCoroutines();
        foreach (GameObject coin in coins) Destroy(coin);
        coins.Clear();
        transform.localScale = jarScale;
    }

    private IEnumerator DropCoins(int amount, Vector3 from)
    {
        for (int i = 0; i < amount; i++)
        {
            StartCoroutine(DropCoin(from));
            yield return new WaitForSeconds(0.12f);
        }
    }

    private IEnumerator DropCoin(Vector3 from)
    {
        GameObject coin = Instantiate(coinPrefab, transform);
        coins.Add(coin);
        bool isFull = coins.Count > maxCoins;
        int index = Mathf.Min(coins.Count, maxCoins) - 1;

        // The coins of a layer lie in a circle, and every layer is turned a bit further
        int layer = index / coinsPerLayer;
        float angle = (index % coinsPerLayer + layer * 0.45f) * Mathf.PI * 2f / coinsPerLayer + Random.Range(-0.25f, 0.25f);
        float distance = (innerRadius - coinRadius) * Random.Range(0.75f, 1f);
        Vector3 rest = bottom.localPosition + new Vector3(Mathf.Cos(angle) * distance, layer * layerHeight, Mathf.Sin(angle) * distance);
        Quaternion restRotation = Quaternion.Euler(Random.Range(-16f, 16f), Random.Range(0f, 360f), Random.Range(-16f, 16f));

        // 1. In an arc from the customer to the opening
        Vector3 start = transform.InverseTransformPoint(from);
        Vector3 top = opening.localPosition;
        Vector3 spinAxis = Random.onUnitSphere;
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.45f)
        {
            coin.transform.localPosition = Vector3.Lerp(start, top, t) + Vector3.up * Mathf.Sin(t * Mathf.PI) * 0.16f;
            coin.transform.Rotate(spinAxis, 900f * Time.deltaTime, Space.World);
            yield return null;
        }

        // 2. Down onto the other coins
        Quaternion spin = coin.transform.localRotation;
        float fallTime = 0.05f + Mathf.Sqrt(Mathf.Max(0f, top.y - rest.y)) * 0.45f;
        for (float t = 0f; t < 1f; t += Time.deltaTime / fallTime)
        {
            Vector3 position = Vector3.Lerp(top, rest, t);
            position.y = Mathf.Lerp(top.y, rest.y, t * t);
            coin.transform.localPosition = position;
            coin.transform.localRotation = Quaternion.Slerp(spin, restRotation, t);
            yield return null;
        }
        coin.transform.localPosition = rest;
        coin.transform.localRotation = restRotation;

        AudioManager.Instance.Play("TipCoin");
        Haptics.Tick();
        if (wobble != null) StopCoroutine(wobble);
        wobble = StartCoroutine(Wobble());

        if (isFull)
        {
            coins.Remove(coin);
            Destroy(coin);
        }
    }

    private IEnumerator Wobble()
    {
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.2f)
        {
            float squash = Mathf.Sin(t * Mathf.PI) * 0.05f;
            transform.localScale = Vector3.Scale(jarScale, new Vector3(1f + squash, 1f - squash, 1f + squash));
            yield return null;
        }
        transform.localScale = jarScale;
    }
}
