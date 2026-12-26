using UnityEngine;
using TMPro; // Needed for TextMeshPro!

// After RandomObjectActivator has picked the model
[DefaultExecutionOrder(10)]
public class CustomerIdentity : MonoBehaviour
{
    [Header("UI Reference")]
    [Tooltip("Drag the TextMeshPro element for the Name Tag here")]
    public TextMeshProUGUI nameText; 

    [Header("Name Pool")]
    [Tooltip("For the female character models")]
    public string[] femaleNames = {
        "Emma", "Mia", "Ava", "Sophia", "Isabella", "Amelia", "Harper", "Eni", "Clara", "Giulia",
        "Lina", "Zoe", "Hannah", "Maya", "Alma", "Ruby"
    };
    [Tooltip("For the male character models")]
    public string[] maleNames = {
        "Oliver", "Liam", "Noah", "Elijah", "Lucas", "Mateo", "Leo", "Finn", "Felix", "Julian",
        "Sam", "Milo", "Emil", "Oscar", "Adam", "Hugo"
    };

    private void Start()
    {
        CustomerOutfit model = GetComponentInChildren<CustomerOutfit>(); // Only finds the one that is visible
        string[] names = model != null && model.name.Contains("_Male_") ? maleNames : femaleNames;
        nameText.text = names[Random.Range(0, names.Length)];
    }
}
