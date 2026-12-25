using UnityEngine;

// The bowl of melted chocolate. Hold a cone in it to coat the cone's rim (see DraggableBase).
public class ChocolateBowl : MonoBehaviour
{
    public static ChocolateBowl Instance;

    [Tooltip("Centre of the chocolate's surface")]
    public Transform surface;
    public ChocolateRipples ripples;
    [Tooltip("How close to the centre the finger has to be for the cone to go in")]
    public float dipRadius = 0.17f;
    [Tooltip("Seconds a cone has to stay in until it is fully coated")]
    public float dipDuration = 1.2f;
    public Material chocolateMaterial;

    public IceCreamIngredient Ingredient { get; private set; }

    void Awake()
    {
        Instance = this;
        Ingredient = GetComponent<IngredientDispenser>().ingredient;
    }

    public bool IsAbove(Vector3 point)
    {
        Vector3 offset = point - surface.position;
        offset.y = 0f;
        return offset.magnitude < dipRadius;
    }
}
