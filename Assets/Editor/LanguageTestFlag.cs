#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Editor-only test: Play mode mein "SocialTest/lang.flag" (andar zaban ka code, jaise es) ->
/// Setting scene, popup ki tasveer, phir us zaban mein Settings ki tasveer, phir zaban wapas.</summary>
[InitializeOnLoad]
public static class LanguageTestFlag
{
    static int step = -1; static double next; static string code, before;
    static LanguageTestFlag() { EditorApplication.update += Tick; }
    static void Tick()
    {
        if (!EditorApplication.isPlaying) { step = -1; return; }
        if (step < 0)
        {
            if (!File.Exists("SocialTest/lang.flag")) return;
            try { code = File.ReadAllText("SocialTest/lang.flag").Trim(); File.Delete("SocialTest/lang.flag"); }
            catch (IOException) { return; } // file abhi likhi ja rahi ho to agle frame dobara try
            before = Localization.Current;
            Localization.SetLanguage("en");
            SceneManager.LoadScene("Setting");
            step = 0; next = EditorApplication.timeSinceStartup + 2.5; return;
        }
        if (EditorApplication.timeSinceStartup < next) return;
        switch (step)
        {
            case 0:
                var p = Object.FindObjectOfType<LanguagePopup>();
                if (p != null) p.Show();
                break;
            case 1: ScreenCapture.CaptureScreenshot("SocialTest/lang_popup.png"); break;
            case 2:
                var pp = Object.FindObjectOfType<LanguagePopup>();
                pp.SendMessage("Hide"); Localization.SetLanguage(code); pp.Show(); break;
            case 3: ScreenCapture.CaptureScreenshot("SocialTest/lang_popup_" + code + ".png"); break;
            case 4: Object.FindObjectOfType<LanguagePopup>().SendMessage("Hide"); break;
            case 5: ScreenCapture.CaptureScreenshot("SocialTest/lang_settings_" + code + ".png"); break;
            case 6: Localization.SetLanguage(before); File.WriteAllText("SocialTest/lang_done.txt", "ok"); step = -2; return;
        }
        step++; next = EditorApplication.timeSinceStartup + 1.0;
    }
}
#endif
