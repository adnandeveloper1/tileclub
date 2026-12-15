#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Sirf testing ke liye (build mein nahi jata). Profile / Leaderboard ko alag phone sizes par khol kar
/// Game view ki tasveerein "SocialTest" folder mein save karta hai.
/// Chalane ke liye: Tools > TileClub Social Test > Responsive Test (Home scene khula ho).
/// Zaroorat na ho to ye file delete kar sakte ho.
/// </summary>
[InitializeOnLoad]
public static class SocialResponsiveTest
{
    private const string FlagFile = "SocialTest/resp.flag";
    private const string StepKey = "SocialResp_Step";
    private const string OrigKey = "SocialResp_OrigSize";
    private const string Prefix = "SRT ";

    private static readonly (string name, int w, int h)[] Sizes =
    {
        ("ipad", 1536, 2048),       // tablet 4:3
        ("tall", 1440, 3200),       // 20:9 lamba phone
        ("iphone12", 1170, 2532),   // 19.5:9
        ("se", 750, 1334),          // 16:9 chhota phone
    };

    private static List<string> steps;
    private static double next;

    static SocialResponsiveTest()
    {
        EditorApplication.update -= Tick;
        EditorApplication.update += Tick;
    }

    [MenuItem("Tools/TileClub Social Test/Responsive Test")]
    private static void Start()
    {
        if (EditorApplication.isPlaying) EditorApplication.isPlaying = false;
        Directory.CreateDirectory("SocialTest");
        File.WriteAllText(FlagFile, "run");
    }

    private static List<string> BuildSteps()
    {
        var s = new List<string>();
        for (int i = 0; i < Sizes.Length; i++)
        {
            var z = Sizes[i];
            s.Add("size:" + i);
            s.Add("shot:" + z.name + "_1home");
            s.Add("profile"); s.Add("shot:" + z.name + "_2profile");
            s.Add("edit"); s.Add("shot:" + z.name + "_3edit");
            s.Add("close"); s.Add("leaderboard"); s.Add("shot:" + z.name + "_4leaderboard");
            s.Add("close");
        }
        s.Add("finish");
        return s;
    }

    private static void Tick()
    {
        int step = SessionState.GetInt(StepKey, -1);
        if (step < 0)
        {
            if (File.Exists(FlagFile) && !EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isCompiling)
            {
                File.Delete(FlagFile);
                SessionState.SetInt(OrigKey, GetSelectedSize());
                SessionState.SetInt(StepKey, 0);
                EditorApplication.EnterPlaymode();
            }
            return;
        }

        if (!EditorApplication.isPlaying)
        {
            if (!EditorApplication.isPlayingOrWillChangePlaymode && step > 0) SessionState.SetInt(StepKey, -1); // band ho gaya
            return;
        }
        if (next == 0) next = EditorApplication.timeSinceStartup + 3.0;
        if (EditorApplication.timeSinceStartup < next) return;

        if (steps == null) steps = BuildSteps();
        if (step >= steps.Count) return;
        string a = steps[step];
        SessionState.SetInt(StepKey, step + 1);
        double delay = 1.2;

        try
        {
            if (a.StartsWith("size:"))
            {
                var z = Sizes[int.Parse(a.Substring(5))];
                SelectSize(AddSize(z.w, z.h));
                delay = 2.0;
            }
            else if (a.StartsWith("shot:"))
                ScreenCapture.CaptureScreenshot(Path.Combine("SocialTest", a.Substring(5) + ".png"));
            else if (a == "finish")
            {
                SelectSize(SessionState.GetInt(OrigKey, 0));
                RemoveTestSizes();
                File.WriteAllText("SocialTest/resp_done.txt", DateTime.Now.ToString());
                SessionState.SetInt(StepKey, -1);
                EditorApplication.ExitPlaymode();
            }
            else
                SocialUI.DebugAction(a);
        }
        catch (Exception e)
        {
            File.AppendAllText("SocialTest/resp_error.txt", a + ": " + e + "\n");
        }
        next = EditorApplication.timeSinceStartup + delay;
    }

    // ---------------- Game view size (Unity internal API, reflection) ----------------

    private static readonly Assembly Asm = typeof(Editor).Assembly;

    private static object Group()
    {
        Type sizesType = Asm.GetType("UnityEditor.GameViewSizes");
        Type single = typeof(ScriptableSingleton<>).MakeGenericType(sizesType);
        object inst = single.GetProperty("instance").GetValue(null);
        return sizesType.GetMethod("GetGroup").Invoke(inst, new object[] { (int)GameViewSizeGroupType.Android });
    }

    internal static int AddSize(int w, int h)
    {
        object g = Group();
        Type gt = g.GetType();
        Type sizeType = Asm.GetType("UnityEditor.GameViewSize");
        Type kind = Asm.GetType("UnityEditor.GameViewSizeType");
        object fixedRes = Enum.Parse(kind, "FixedResolution");
        object size = sizeType.GetConstructor(new[] { kind, typeof(int), typeof(int), typeof(string) })
            .Invoke(new[] { fixedRes, w, h, Prefix + w + "x" + h });
        gt.GetMethod("AddCustomSize").Invoke(g, new[] { size });
        return (int)gt.GetMethod("GetTotalCount").Invoke(g, null) - 1;
    }

    internal static void RemoveTestSizes()
    {
        object g = Group();
        Type gt = g.GetType();
        int total = (int)gt.GetMethod("GetTotalCount").Invoke(g, null);
        for (int i = total - 1; i >= 0; i--)
        {
            object s = gt.GetMethod("GetGameViewSize").Invoke(g, new object[] { i });
            string text = (string)s.GetType().GetProperty("baseText").GetValue(s);
            if (text != null && text.StartsWith(Prefix))
                gt.GetMethod("RemoveCustomSize").Invoke(g, new object[] { i });
        }
    }

    private static EditorWindow GameView()
    {
        return EditorWindow.GetWindow(Asm.GetType("UnityEditor.GameView"));
    }

    internal static int GetSelectedSize()
    {
        var gv = GameView();
        var p = gv.GetType().GetProperty("selectedSizeIndex", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        return p != null ? (int)p.GetValue(gv) : 0;
    }

    internal static void SelectSize(int index)
    {
        var gv = GameView();
        var m = gv.GetType().GetMethod("SizeSelectionCallback", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        m.Invoke(gv, new object[] { index, null });
        gv.Repaint();
    }
}
#endif
