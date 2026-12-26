using System.Collections;
using UnityEngine;

// The money sign in the shop. Coins fly over from paying customers, and every one gives it a little bounce
public class MoneyDisplay : MonoBehaviour
{
    public static MoneyDisplay Instance;

    public GameObject coinPrefab;
    [Tooltip("The text that bounces, coins fly to its middle")]
    public Transform text;

    public float dollarsPerCoin = 2f;
    public int maxCoins = 10;
    public float coinScale = 1.6f;
    public float flyTime = 0.55f;
    public float arcHeight = 0.35f;

    private Vector3 textScale;
    private Coroutine bounce;

    void Awake()
    {
        Instance = this;
        textScale = text.localScale;
    }

    public void Receive(int dollars, Vector3 from)
    {
        StartCoroutine(ShowAmount(dollars));
        StartCoroutine(SendCoins(Mathf.Clamp(Mathf.CeilToInt(dollars / dollarsPerCoin), 1, maxCoins), from));
    }

    private IEnumerator ShowAmount(int dollars)
    {
        yield return new WaitForSeconds(flyTime + 0.1f);
        EconomyManager.Instance.ShowAmount(dollars, text.position + Vector3.up * 0.2f);
    }

    private IEnumerator SendCoins(int amount, Vector3 from)
    {
        for (int i = 0; i < amount; i++)
        {
            StartCoroutine(FlyCoin(from + Random.insideUnitSphere * 0.12f, i));
            yield return new WaitForSeconds(0.07f);
        }
        yield return new WaitForSeconds(flyTime);
        AudioManager.Instance.Play("Register");
    }

    private IEnumerator FlyCoin(Vector3 from, int index)
    {
        GameObject coin = Instantiate(coinPrefab, from, Random.rotation);
        Vector3 scale = coin.transform.localScale * coinScale;
        Vector3 spinAxis = Random.onUnitSphere;
        float height = arcHeight * Random.Range(0.7f, 1.3f);

        for (float t = 0f; t < 1f; t += Time.deltaTime / flyTime)
        {
            coin.transform.position = Vector3.Lerp(from, text.position, t * t * (3f - 2f * t)) + Vector3.up * Mathf.Sin(t * Mathf.PI) * height;
            coin.transform.localScale = scale * Mathf.Min(1f, t * 6f, (1f - t) * 5f + 0.4f);
            coin.transform.Rotate(spinAxis, 720f * Time.deltaTime, Space.World);
            yield return null;
        }
        Destroy(coin);

        AudioManager.Instance.Play("TipCoin", 1f + index * 0.05f);
        Haptics.Tick();
        if (bounce != null) StopCoroutine(bounce);
        bounce = StartCoroutine(Bounce());
    }

    private IEnumerator Bounce()
    {
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.18f)
        {
            text.localScale = textScale * (1f + Mathf.Sin(t * Mathf.PI) * 0.2f);
            yield return null;
        }
        text.localScale = textScale;
    }
}
