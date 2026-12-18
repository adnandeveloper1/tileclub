#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>Editor-only test: Play mode mein "SocialTest/shot.flag" rakho -> Game view ki tasveer SocialTest/shot.png.</summary>
[InitializeOnLoad]
public static class PlayShotFlag
{
    static PlayShotFlag() { EditorApplication.update += Tick; }
    private static void Tick()
    {
        if (!EditorApplication.isPlaying || !File.Exists("SocialTest/shot.flag")) return;
        File.Delete("SocialTest/shot.flag");
        ScreenCapture.CaptureScreenshot("SocialTest/shot.png");
    }
}
#endif
