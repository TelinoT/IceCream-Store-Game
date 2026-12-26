using UnityEngine;

// The little flag in the tub of a signature flavor
public class MasteryFlag : MonoBehaviour
{
    public IngredientDispenser tub;
    public GameObject flag;

    private void OnEnable() => Refresh();

    private void Refresh()
    {
        bool isSignature = FlavorMastery.IsSignature(tub.ingredient);
        if (isSignature == flag.activeSelf) return;
        flag.SetActive(isSignature);
    }

    public static void RefreshAll()
    {
        foreach (MasteryFlag flag in FindObjectsByType<MasteryFlag>(FindObjectsSortMode.None)) flag.Refresh();
    }
}
