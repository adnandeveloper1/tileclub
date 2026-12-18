#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Editor-only: "SocialTest/splash.flag" rakho -> loading scene se Play, splash ki 6 tasveerein SocialTest/ mein.</summary>
[InitializeOnLoad]
public static class SplashTest
{
    private const string FlagFile = "SocialTest/splash.flag";
    private const string StepKey = "SplashTest_Step";
    private static readonly float[] ShotTimes = { 0.6f, 1.5f, 2.4f, 3.2f, 3.9f, 6.0f };
    private static double start;

    static SplashTest()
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
                string arg = File.ReadAllText(FlagFile).Trim();
                File.Delete(FlagFile);
                int w = 1080, h = 2400;
                var wh = arg.Split('x');
                if (wh.Length == 2 && int.TryParse(wh[0], out int pw) && int.TryParse(wh[1], out int ph)) { w = pw; h = ph; }
                SessionState.SetString("SplashTest_Prefix", "splash_" + w + "x" + h + "_");
                SessionState.SetInt("SplashTest_Orig", SocialResponsiveTest.GetSelectedSize());
                SocialResponsiveTest.SelectSize(SocialResponsiveTest.AddSize(w, h));
                EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/loading.unity");
                SessionState.SetInt(StepKey, 0);
                start = 0;
                EditorApplication.EnterPlaymode();
            }
            return;
        }
        if (!EditorApplication.isPlaying)
        {
            if (!EditorApplication.isPlayingOrWillChangePlaymode && step > 0) SessionState.SetInt(StepKey, -1);
            return;
        }
        if (start == 0) start = EditorApplication.timeSinceStartup;
        double t = EditorApplication.timeSinceStartup - start;
        if (step < ShotTimes.Length)
        {
            if (t >= ShotTimes[step])
            {
                ScreenCapture.CaptureScreenshot(Path.Combine("SocialTest", SessionState.GetString("SplashTest_Prefix", "splash_") + step + ".png"));
                File.AppendAllText("SocialTest/splash_log.txt", step + " t=" + t.ToString("0.00") + " timeScale=" + Time.timeScale + "\n");
                SessionState.SetInt(StepKey, step + 1);
            }
        }
        else if (t >= ShotTimes[ShotTimes.Length - 1] + 0.8f)
        {
            EditorSceneManager.playModeStartScene = null;
            SocialResponsiveTest.SelectSize(SessionState.GetInt("SplashTest_Orig", 0));
            SocialResponsiveTest.RemoveTestSizes();
            SessionState.SetInt(StepKey, -1);
            EditorApplication.ExitPlaymode();
        }
    }
}
#endif
