using UnityEngine;

/// <summary>Creates the prototype game in any scene when Play mode starts.</summary>
public static class RedLightGameBootstrap
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void CreateGame()
    {
        if (Object.FindAnyObjectByType<RedLightGameManager>() != null)
            return;

        var root = new GameObject("Red Light Game");
        root.AddComponent<RedLightGameManager>();
    }
}
