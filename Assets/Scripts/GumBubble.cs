using UnityEngine;

// Bubblegum: a bubble grows out of the tub while the finger is held down, until it pops and leaves a scoop behind
public class GumBubble : ScoopShape
{
    public Transform bubble;
    public ParticleSystem pop;
    [Tooltip("Seconds to hold until it pops")]
    public float blowTime = 1f;
    [Tooltip("Size of the full bubble compared to the scoop")]
    public float fullSize = 2.6f;

    private const int Breaths = 3;

    private Vector3 bottom;
    private int breath = 0;

    public override void Begin(Transform scoop)
    {
        bottom = scoop.InverseTransformPoint(scoop.position);
        base.Begin(scoop);
    }

    public override void SetProgress(float progress)
    {
        // It grows with every breath and trembles before it bursts
        float puffed = progress * Breaths;
        float inBreath = 1f - Mathf.Pow(1f - puffed % 1f, 2f);
        float size = radius * 2f * Mathf.Lerp(0.35f, fullSize, progress >= 1f ? 1f : (Mathf.Floor(puffed) + inBreath) / Breaths);
        float wobble = Mathf.Sin(Time.time * 11f) * 0.04f + Mathf.Sin(Time.time * 65f) * 0.025f * Mathf.InverseLerp(0.7f, 1f, progress);

        bubble.localScale = new Vector3(1f + wobble, 1f - wobble, 1f + wobble) * size;
        bubble.position = transform.parent.TransformPoint(bottom) + Vector3.up * (size * 0.5f - radius * 0.8f);

        if (progress < 1f && Mathf.FloorToInt(puffed) >= breath)
        {
            AudioManager.Instance.Play("GumBlow", 1f + breath * 0.18f);
            Haptics.Soft();
            breath++;
        }
    }

    public override void ShowBall()
    {
        pop.transform.SetParent(null);
        pop.transform.position = bubble.position;
        pop.transform.localScale = Vector3.one;
        pop.Play();
        Destroy(pop.gameObject, 1.5f);
        AudioManager.Instance.Play("GumPop");
        Haptics.Medium();
        base.ShowBall();
    }
}
