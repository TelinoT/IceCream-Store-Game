using UnityEngine;
using System.Collections.Generic;

[System.Serializable]
public class VIPEncounter
{
    [Header("Story (Plays Sequentially)")]
    [Tooltip("The VIP will say these lines one by one, with a short pause between them.")]
    [TextArea(2, 4)]
    public List<string> introLines; 

    [Header("Player Choices")]
    [Tooltip("Leave Option A blank if you just want them to talk without a choice.")]
    public string optionA_Text;
    public string optionB_Text;

    [Header("VIP Responses")]
    [Tooltip("What the VIP says if you click Option A (plays sequentially).")]
    [TextArea(2, 4)]
    public List<string> responseA_Lines; 
    
    [Tooltip("What the VIP says if you click Option B.")]
    [TextArea(2, 4)]
    public List<string> responseB_Lines;

    [Header("Gameplay Mechanics")]
    [Tooltip("If false, the VIP just chats, has infinite patience, and leaves without ordering.")]
    public bool requiresOrder = true;
    
    [Tooltip("Leave blank for a dynamic order, or force a specific recipe for story reasons.")]
    public IceCreamRecipe specificOrder; 
    
    [Tooltip("The lifetime task assigned to the player after this conversation finishes.")]
    public TaskData taskToAssign;

    [Tooltip("The game day (DayManager.currentDay) that must be reached before this encounter can trigger. 1 = no restriction, available from the first day.")]
    public int minDayRequired = 1;

    [Header("Who Comes In")]
    [Tooltip("Only for stories about more than one person. Leave blank for the character itself.")]
    public GameObject visitorPrefab;
    public string visitorName;
    [Tooltip("Someone who comes along. Start a line with \"Name: \" to change who is talking.")]
    public GameObject companionPrefab;
    [Tooltip("The one who came along gets the ice cream")]
    public bool companionEats = false;
    [Tooltip("Put into the finished ice cream, like two spoons")]
    public GameObject servedWith;

    [Header("Invention")]
    [Tooltip("What each choice adds to the ice cream that this character invents")]
    public IceCreamIngredient optionA_Ingredient;
    public IceCreamIngredient optionB_Ingredient;
    [Tooltip("Orders the invention as far as it is decided. {order} in the order lines below becomes the ingredients.")]
    public bool ordersInvention = false;
    [TextArea(2, 4)] public string inventionOrderLine;
    [TextArea(2, 4)] public string inventionRightLine;
    [TextArea(2, 4)] public string inventionWrongLine;
}

[CreateAssetMenu(fileName = "NewVIP", menuName = "Shop/VIP Character")]
public class VIPCharacterData : ScriptableObject
{
    public string characterName;
    
    [Header("3D Model")]
    [Tooltip("The specific 3D prefab to spawn for this character.")]
    public GameObject vipPrefab;
    
    [Header("The Storyline")]
    [Tooltip("Encounter 0 happens first. Once its task is done, Encounter 1 happens next time they visit.")]
    public List<VIPEncounter> encounters;

    [Tooltip("Optional. {review} in a line becomes one of these: the first if no order was right, the next for one good order, and so on.")]
    [TextArea(2, 4)]
    public List<string> reviewLines;

    [Header("Invention (optional)")]
    [Tooltip("Other customers order it by this name once the story is over")]
    public string inventionName;
    [Tooltip("Used until a flavor was chosen")]
    public IceCreamIngredient inventionTestFlavor;
}