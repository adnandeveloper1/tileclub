#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Sirf testing ke liye (build mein nahi jata). "SocialTest/scenes.flag" file mein scene names (har line par ek)
/// likh do: Play mode mein har scene khol kar uski tasveer SocialTest folder mein save hoti hai.
/// Zaroorat na ho to ye file delete kar sakte ho.
/// </summary>
[InitializeOnLoad]
public static class SceneShotTest
{
    private const string FlagFile = "SocialTest/scenes.flag";
    private const string ListKey = "SceneShot_List";
    private const string StepKey = "SceneShot_Step";
    private static double next;
    private static string currentSize = "";

    static SceneShotTest()
    {
        EditorApplication.update -= Tick;
        EditorApplication.update += Tick;
    }

    private static void Tick()
    {
        int step = SessionState.GetInt(StepKey, -1);
        if (step < 0)
        {
            if (File.Exists(FlagFile) && !EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isCompiling)
            {
                string list = File.ReadAllText(FlagFile);
                File.Delete(FlagFile);
                if (string.IsNullOrWhiteSpace(list)) return;
                SessionState.SetString(ListKey, list);
                SessionState.SetInt("SceneShot_Orig", -1);
                SessionState.SetInt(StepKey, 0);
                EditorApplication.EnterPlaymode();
            }
            return;
        }
        if (!EditorApplication.isPlaying)
        {
            if (!EditorApplication.isPlayingOrWillChangePlaymode && step > 0) SessionState.SetInt(StepKey, -1);
            return;
        }
        if (next == 0) next = EditorApplication.timeSinceStartup + 3.0;
        if (EditorApplication.timeSinceStartup < next) return;

        string[] scenes = SessionState.GetString(ListKey, "").Split(new[] { '\n', '\r' }, System.StringSplitOptions.RemoveEmptyEntries);
        int sceneIdx = step / 2;
        if (sceneIdx >= scenes.Length)
        {
            File.WriteAllText("SocialTest/scenes_done.txt", System.DateTime.Now.ToString());
            SessionState.SetInt(StepKey, -1);
            EditorApplication.ExitPlaymode();
            return;
        }
        string name = scenes[sceneIdx].Trim();
        try
        {
            if (name.StartsWith("size:"))
            {
                // "size:1440x3200" = Game view ka size badlo; "size:restore" = pehle wala wapas
                if (step % 2 == 0)
                {
                    string v = name.Substring(5);
                    if (v == "restore")
                    {
                        SocialResponsiveTest.SelectSize(SessionState.GetInt("SceneShot_Orig", 0));
                        SocialResponsiveTest.RemoveTestSizes();
                    }
                    else
                    {
                        if (SessionState.GetInt("SceneShot_Orig", -1) < 0) SessionState.SetInt("SceneShot_Orig", SocialResponsiveTest.GetSelectedSize());
                        string[] wh = v.Split('x');
                        SocialResponsiveTest.SelectSize(SocialResponsiveTest.AddSize(int.Parse(wh[0]), int.Parse(wh[1])));
                        currentSize = v;
                    }
                }
                next = EditorApplication.timeSinceStartup + 1.5;
            }
            else if (name.StartsWith("do:") || name.StartsWith("act:"))
            {
                // "do:profile" = SocialUI action + tasveer; "act:close" = sirf action
                string arg = name.Substring(name.IndexOf(':') + 1);
                if (step % 2 == 0)
                {
                    if (arg == "offlinelb") LeaderboardService.Provider = new LocalLeaderboardProvider();
                    else SocialUI.DebugAction(arg);
                    next = EditorApplication.timeSinceStartup + 2.5;
                }
                else
                {
                    if (name.StartsWith("do:"))
                        ScreenCapture.CaptureScreenshot(Path.Combine("SocialTest", "scene_" + currentSize + "_" + arg + ".png"));
                    next = EditorApplication.timeSinceStartup + 1.0;
                }
            }
            else if (step % 2 == 0) { SceneManager.LoadScene(name); next = EditorApplication.timeSinceStartup + 4.0; }
            else { ScreenCapture.CaptureScreenshot(Path.Combine("SocialTest", "scene_" + currentSize + "_" + name + ".png")); next = EditorApplication.timeSinceStartup + 1.0; }
        }
        catch (System.Exception e) { File.AppendAllText("SocialTest/scenes_error.txt", name + ": " + e + "\n"); }
        SessionState.SetInt(StepKey, step + 1);
    }
}
#endif
