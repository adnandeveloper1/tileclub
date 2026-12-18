using Firebase;
using Firebase.Crashlytics;
using UnityEngine;

/// <summary>
/// Game shuru hote hi Firebase + Crashlytics chalu karta hai, taake crash aur ANR
/// Firebase Console > Crashlytics mein nazar aayein. Kisi scene mein lagane ki zaroorat nahi.
/// </summary>
public static class FirebaseCrashlyticsInit
{
    public static bool Ready { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Init()
    {
        FirebaseApp.CheckAndFixDependenciesAsync().ContinueWith(task =>
        {
            if (task.Result == DependencyStatus.Available)
            {
                var app = FirebaseApp.DefaultInstance;
                // C# exceptions bhi Crashlytics mein "fatal" ki tarah dikhein
                Crashlytics.ReportUncaughtExceptionsAsFatal = true;
                Ready = true;
                Debug.Log("[Firebase] Crashlytics ready");
            }
            else
            {
                Debug.LogError("[Firebase] Dependencies missing: " + task.Result);
            }
        });
    }
}
