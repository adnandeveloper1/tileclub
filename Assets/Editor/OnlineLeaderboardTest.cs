#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Editor-only test: project root mein "SocialTest/online.flag" file rakho, Unity focus karo.
/// Play mode mein leaderboard kholta hai (month, all time, region), screenshots + log SocialTest/ mein.
/// </summary>
[InitializeOnLoad]
public static class OnlineLeaderboardTest
{
    private const string FlagFile = "SocialTest/online.flag";
    private const string StepKey = "OnlineLb_Step";
    private const string LogFile = "SocialTest/online_log.txt";
    private static readonly string[] Steps =
    {
        "loadhome", "wait", "leaderboard", "wait", "shot:online_1month", "alltime", "wait", "shot:online_2alltime",
        "region", "wait", "shot:online_3region", "close", "finish"
    };
    private static double next;

    static OnlineLeaderboardTest()
    {
        EditorApplication.update -= Tick;
        EditorApplication.update += Tick;
        Application.logMessageReceived -= OnLog;
        Application.logMessageReceived += OnLog;
    }

    private static void OnLog(string msg, string stack, LogType type)
    {
        if (SessionState.GetInt(StepKey, -1) < 0) return;
        if (type == LogType.Log && !msg.Contains("Leaderboard")) return;
        try { File.AppendAllText(LogFile, type + ": " + msg + "\n"); } catch (Exception) { }
    }

    private static void Tick()
    {
        int step = SessionState.GetInt(StepKey, -1);
        if (step < 0)
        {
            if (File.Exists(FlagFile) && !EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isCompiling)
            {
                File.Delete(FlagFile);
                File.WriteAllText(LogFile, "start " + DateTime.Now + "\n");
                SessionState.SetInt(StepKey, 0);
                next = 0;
                EditorApplication.EnterPlaymode();
            }
            return;
        }
        if (!EditorApplication.isPlaying)
        {
            if (!EditorApplication.isPlayingOrWillChangePlaymode && step > 0) SessionState.SetInt(StepKey, -1);
            return;
        }
        if (next == 0) next = EditorApplication.timeSinceStartup + 4.0;
        if (EditorApplication.timeSinceStartup < next) return;
        if (step >= Steps.Length) return;

        string a = Steps[step];
        SessionState.SetInt(StepKey, step + 1);
        double delay = 1.0;
        try
        {
            if (a == "wait") delay = 5.0;
            else if (a == "loadhome") UnityEngine.SceneManagement.SceneManager.LoadScene("Home");
            else if (a.StartsWith("shot:"))
                ScreenCapture.CaptureScreenshot(Path.Combine("SocialTest", a.Substring(5) + ".png"));
            else if (a == "finish")
            {
                string pid = "?";
                try { pid = Unity.Services.Authentication.AuthenticationService.Instance.PlayerId; } catch (Exception) { }
                File.AppendAllText(LogFile, "provider=" + LeaderboardService.Provider.GetType().Name +
                    " signedIn playerId=" + pid + "\ndone " + DateTime.Now + "\n");
                SessionState.SetInt(StepKey, -1);
                EditorApplication.ExitPlaymode();
            }
            else SocialUI.DebugAction(a);
        }
        catch (Exception e) { File.AppendAllText(LogFile, a + ": " + e + "\n"); }
        next = EditorApplication.timeSinceStartup + delay;
    }
}
#endif
