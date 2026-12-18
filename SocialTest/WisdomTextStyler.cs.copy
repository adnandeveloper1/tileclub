#if UNITY_EDITOR
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

/// <summary>
/// Editor-only, ek dafa ka kaam: "SocialTest/wisdomstyle.flag" file rakho.
/// 1) Fredoka Bold ka TMP font asset banata hai (Assets/Fonts/Fredoka-Bold SDF.asset)
/// 2) "WISDOM" image jaisa material banata hai (brown border + neeche 3D saya)
/// 3) Khule hue Home scene ke wisdom text (HomeStatsDisplay > Wisdom Text) par laga deta hai:
///    font, material aur upar halka peela / neeche gold gradient.
/// Baad mein rang/border Inspector se material "Fredoka-Bold SDF - Wisdom" mein badal sakti ho.
/// </summary>
[InitializeOnLoad]
public static class WisdomTextStyler
{
    private const string FlagFile = "SocialTest/wisdomstyle.flag";
    private const string LogFile = "SocialTest/wisdomstyle_log.txt";
    private const string FontPath = "Assets/Resources/Fonts/Fredoka-Bold.ttf";
    private const string Folder = "Assets/Fonts";
    private const string AssetPath = Folder + "/Fredoka-Bold SDF.asset";
    private const string MatPath = Folder + "/Fredoka-Bold SDF - Wisdom.mat";

    // Project Linear color space mein hai: TMP ye rang seedha linear maan leta hai, is liye pehle convert karte hain
    private static Color L(Color c) => QualitySettings.activeColorSpace == ColorSpace.Linear ? c.linear : c;

    static WisdomTextStyler() { EditorApplication.update += Tick; }

    private static void Tick()
    {
        if (!File.Exists(FlagFile) || EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;
        File.Delete(FlagFile);
        var log = new System.Text.StringBuilder();
        try { Run(log); }
        catch (System.Exception e) { log.AppendLine("ERROR " + e); }
        File.WriteAllText(LogFile, log.ToString());
    }

    [MenuItem("Tools/TileClub/Style Wisdom Text")]
    public static void RunMenu() { var l = new System.Text.StringBuilder(); Run(l); Debug.Log(l.ToString()); }

    private static void Run(System.Text.StringBuilder log)
    {
        if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets", "Fonts");

        var fa = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetPath);
        if (fa == null)
        {
            var font = AssetDatabase.LoadAssetAtPath<Font>(FontPath);
            if (font == null) { log.AppendLine("font not found " + FontPath); return; }
            fa = TMP_FontAsset.CreateFontAsset(font, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic);
            fa.name = "Fredoka-Bold SDF";
            AssetDatabase.CreateAsset(fa, AssetPath);
            fa.atlasTexture.name = "Fredoka-Bold SDF Atlas";
            AssetDatabase.AddObjectToAsset(fa.atlasTexture, fa);
            fa.material.name = "Fredoka-Bold SDF Material";
            AssetDatabase.AddObjectToAsset(fa.material, fa);
            fa.TryAddCharacters("0123456789,.kKmM+-");
            EditorUtility.SetDirty(fa);
            AssetDatabase.SaveAssets();
            log.AppendLine("font asset created");
        }

        var mat = AssetDatabase.LoadAssetAtPath<Material>(MatPath);
        if (mat == null)
        {
            mat = new Material(fa.material) { name = "Fredoka-Bold SDF - Wisdom" };
            AssetDatabase.CreateAsset(mat, MatPath);
        }
        mat.shader = Shader.Find("TextMeshPro/Distance Field");
        mat.SetTexture(ShaderUtilities.ID_MainTex, fa.atlasTexture);
        mat.SetColor(ShaderUtilities.ID_FaceColor, Color.white);
        mat.SetFloat(ShaderUtilities.ID_FaceDilate, 0.1f);
        // WISDOM jaisa gehra brown border
        mat.SetColor(ShaderUtilities.ID_OutlineColor, L(new Color32(138, 72, 16, 255)));
        mat.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.28f);
        // neeche 3D gehra brown saya
        mat.EnableKeyword("UNDERLAY_ON");
        mat.SetColor(ShaderUtilities.ID_UnderlayColor, L(new Color32(110, 52, 8, 255)));
        mat.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0f);
        mat.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -0.9f);
        mat.SetFloat(ShaderUtilities.ID_UnderlayDilate, 0.45f);
        mat.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0.05f);
        EditorUtility.SetDirty(mat);
        AssetDatabase.SaveAssets();
        log.AppendLine("material ok " + mat.shader.name);

        var stats = Object.FindObjectOfType<HomeStatsDisplay>(true);
        if (stats == null) { log.AppendLine("Home scene not open (HomeStatsDisplay not found) - font+material ready, assign by hand"); return; }
        var so = new SerializedObject(stats);
        var txt = so.FindProperty("wisdomText").objectReferenceValue as TMP_Text;
        if (txt == null) { log.AppendLine("wisdomText empty"); return; }

        Undo.RecordObject(txt, "Style Wisdom Text");
        txt.font = fa;
        txt.fontSharedMaterial = mat;
        txt.fontStyle = FontStyles.Normal;
        txt.color = Color.white;
        txt.enableVertexGradient = true;
        Color top = L(new Color32(255, 247, 178, 255));   // upar halka cream-peela
        Color bottom = L(new Color32(244, 178, 44, 255)); // neeche gold
        txt.colorGradient = new VertexGradient(top, top, bottom, bottom);
        txt.extraPadding = true;
        EditorUtility.SetDirty(txt);
        var scene = txt.gameObject.scene;
        bool wasDirty = scene.isDirty;
        EditorSceneManager.MarkSceneDirty(scene);
        log.AppendLine("applied to " + txt.name + " in " + scene.name + " (scene had unsaved changes before: " + wasDirty + ")");
        if (!wasDirty) { EditorSceneManager.SaveScene(scene); log.AppendLine("scene saved"); }
        else log.AppendLine("not saved automatically - user should press Ctrl+S");
    }
}
#endif
