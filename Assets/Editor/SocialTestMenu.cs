#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Sirf testing ke liye (build mein shamil nahi hota). Tools > TileClub Social Test se
/// Play mode mein Profile / Leaderboard khol kar Game view ki tasveerein "SocialTest" folder mein save hoti hain.
/// Zaroorat na ho to ye file delete kar sakte ho.
/// </summary>
public static class SocialTestMenu
{
    private const string Root = "Tools/TileClub Social Test/";

    private static readonly string[] Steps =
    {
        "shot:0_home", "profile", "shot:1_profile", "edit", "shot:2_edit", "editPick3", "shot:3_edit_pick",
        "editConfirm", "shot:4_profile_saved", "close", "leaderboard", "shot:5_lb_world_all",
        "month", "shot:6_lb_world_month", "region", "shot:7_lb_region_month", "alltime", "shot:8_lb_region_all",
        "world", "close", "shot:9_home_after"
    };

    private static int step = -1;
    private static double nextTime;

    [MenuItem(Root + "Run Screenshot Test (Play mode, Home)")]
    private static void StartRun()
    {
        Directory.CreateDirectory("SocialTest");
        step = 0;
        nextTime = EditorApplication.timeSinceStartup + 3.0;
        EditorApplication.update -= Tick;
        EditorApplication.update += Tick;
    }

    private static void Tick()
    {
        if (!EditorApplication.isPlaying) { EditorApplication.update -= Tick; return; }
        if (EditorApplication.timeSinceStartup < nextTime) return;
        if (step >= Steps.Length)
        {
            EditorApplication.update -= Tick;
            File.WriteAllText("SocialTest/done.txt", System.DateTime.Now.ToString());
            Debug.Log("SocialTest: done");
            return;
        }

        string s = Steps[step++];
        if (s.StartsWith("shot:"))
            ScreenCapture.CaptureScreenshot(Path.Combine("SocialTest", s.Substring(5) + ".png"));
        else
            SocialUI.DebugAction(s);
        nextTime = EditorApplication.timeSinceStartup + 1.2;
    }
}
#endif
