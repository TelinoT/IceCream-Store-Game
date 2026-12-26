using UnityEngine;

// A sparkle and a chime as soon as the ice cream is exactly what the customer ordered
public class PerfectSparkle : MonoBehaviour
{
    public ParticleSystem sparkles;

    private CustomerOrder celebratedCustomer;

    void Update()
    {
        CustomerOrder customer = Buttons.Instance.currentCustomer;
        if (customer == null || customer == celebratedCustomer || !customer.CanBeServed || customer.desiredRecipe == null) return;
        
        // Wait until the last topping is really finished
        if (!Buttons.Instance.IsAtPrepStation || MobileInputManager.Instance.CurrentItem != null || SyrupManager.Instance.IsActive) return;
        if (!IceCreamStack.Instance.MatchesRecipe(customer.desiredRecipe)) return;

        celebratedCustomer = customer;
        
        Transform stack = IceCreamStack.Instance.visualParent;
        Bounds bounds = new Bounds(stack.position, Vector3.zero);
        foreach (Renderer r in stack.GetComponentsInChildren<Renderer>()) bounds.Encapsulate(r.bounds);
        sparkles.transform.position = bounds.center;
        sparkles.Play();
        CameraLean.Instance.Focus(CameraLean.Instance.finishedLean, 0.9f);
        
        AudioManager.Instance.Play("Sparkle");
        Haptics.Success();
    }
}
