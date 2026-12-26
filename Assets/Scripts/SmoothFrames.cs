using UnityEngine;

// iPhones only draw 30 frames per second unless the game asks for more
public static class SmoothFrames
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void AskForMore()
    {
        Application.targetFrameRate = 60;
    }
}
