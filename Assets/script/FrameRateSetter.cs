using UnityEngine;

/// <summary>Game shuru hote hi FPS 60 set karta hai (Android default 30 hota hai).
/// Wapas 30 karna ho to neeche 60 ki jagah 30 likh dein.</summary>
public static class FrameRateSetter
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Set()
    {
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = 60;
    }
}
