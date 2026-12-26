using UnityEngine;

// How a scoop looks while it's still being taken out of the tub. Once it's full, the finished ball takes over.
public abstract class ScoopShape : MonoBehaviour
{
    protected Renderer[] ballRenderers;
    protected float radius;

    public virtual void Begin(Transform scoop)
    {
        ballRenderers = scoop.GetComponentsInChildren<Renderer>();
        radius = ballRenderers[0].bounds.extents.x;
        transform.SetParent(scoop, false);
        transform.position = ballRenderers[0].bounds.center;
        Vector3 scale = scoop.lossyScale;
        transform.localScale = new Vector3(1f / scale.x, 1f / scale.y, 1f / scale.z);
        foreach (Renderer r in ballRenderers) r.enabled = false;
        SetProgress(0f);
    }

    public abstract void SetProgress(float progress);

    public virtual void ShowBall()
    {
        foreach (Renderer r in ballRenderers)
        {
            if (r != null) r.enabled = true;
        }
        Destroy(gameObject);
    }
}
