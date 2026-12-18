using System;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Game ki zaban (language). Tarjume: Assets/Resources/Localization/strings.txt
/// (pehla column English, baqi columns har zaban ka code). Naya text add karna ho to TSV mein ek line daal do.
/// Har scene load par TMP texts khud badal jate hain (English text match ho to).
/// Code se: Localization.Tr("Loading...")
/// </summary>
public static class Localization
{
    public struct Lang { public string code, name; public Lang(string c, string n) { code = c; name = n; } }

    // Popup mein isi tarteeb se dikhti hain (naam apni zaban mein)
    public static readonly Lang[] Languages =
    {
        new Lang("en", "English"),
        new Lang("es", "Español"),
        new Lang("fr", "Français"),
        new Lang("de", "Deutsch"),
        new Lang("pt", "Português"),
        new Lang("it", "Italiano"),
        new Lang("tr", "Türkçe"),
        new Lang("id", "Bahasa Indonesia"),
        new Lang("nl", "Nederlands"),
        new Lang("pl", "Polski"),
    };

    private const string PrefKey = "Language";
    public static event Action OnLanguageChanged;

    private static string current;
    private static Dictionary<string, Dictionary<string, string>> table; // key(lower) -> code -> text
    private static bool booted;

    public static string Current
    {
        get
        {
            if (current == null) current = PlayerPrefs.GetString(PrefKey, DefaultFromDevice());
            return current;
        }
    }

    public static void SetLanguage(string code)
    {
        if (string.IsNullOrEmpty(code) || code == Current) return;
        current = code;
        PlayerPrefs.SetString(PrefKey, code);
        PlayerPrefs.Save();
        OnLanguageChanged?.Invoke();
    }

    /// <summary>English text ka tarjuma (na mile to wahi English).</summary>
    public static string Tr(string english)
    {
        if (string.IsNullOrEmpty(english) || Current == "en") return english;
        return TryTranslate(english, out string t) ? t : english;
    }

    public static bool HasKey(string english)
    {
        LoadTable();
        return english != null && table.ContainsKey(Norm(english));
    }

    public static bool TryTranslate(string english, out string result)
    {
        result = english;
        LoadTable();
        if (english == null || !table.TryGetValue(Norm(english), out var row)) return false;
        if (Current == "en") return true;
        if (!row.TryGetValue(Current, out string t) || string.IsNullOrEmpty(t)) return true;
        // Asal text BARE harfon mein tha to tarjuma bhi bare harfon mein
        string trimmed = english.Trim();
        bool allCaps = trimmed == trimmed.ToUpperInvariant() && trimmed != trimmed.ToLowerInvariant();
        result = allCaps ? t.ToUpper(Culture()) : t;
        return true;
    }

    public static CultureInfo Culture()
    {
        try { return CultureInfo.GetCultureInfo(Current); } catch { return CultureInfo.InvariantCulture; }
    }

    /// <summary>Is object (aur bachon) ke sab TMP texts par tarjuma laga do.</summary>
    public static void ApplyTo(GameObject root)
    {
        if (root == null) return;
        foreach (var t in root.GetComponentsInChildren<TMP_Text>(true))
        {
            if (t.GetComponent<LocalizedTMP>() != null) continue;
            if (!HasKey(t.text)) continue;
            t.gameObject.AddComponent<LocalizedTMP>().Init(t.text);
        }
    }

    // ---------------- internal ----------------

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Boot()
    {
        if (booted) return;
        booted = true;
        AddLatinFallbackFont();
        SceneManager.sceneLoaded += (s, m) => { foreach (var r in s.GetRootGameObjects()) ApplyTo(r); };
    }

    // Ł, ş, ğ jaise harf jo kuch fonts mein nahi: LiberationSans (dynamic) se aa jayenge
    private static void AddLatinFallbackFont()
    {
        var fb = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF - Fallback");
        if (fb == null || TMP_Settings.instance == null) return;
        if (TMP_Settings.fallbackFontAssets == null) return;
        if (!TMP_Settings.fallbackFontAssets.Contains(fb)) TMP_Settings.fallbackFontAssets.Add(fb);
    }

    private static string DefaultFromDevice()
    {
        switch (Application.systemLanguage)
        {
            case SystemLanguage.Spanish: return "es";
            case SystemLanguage.French: return "fr";
            case SystemLanguage.German: return "de";
            case SystemLanguage.Portuguese: return "pt";
            case SystemLanguage.Italian: return "it";
            case SystemLanguage.Turkish: return "tr";
            case SystemLanguage.Indonesian: return "id";
            case SystemLanguage.Dutch: return "nl";
            case SystemLanguage.Polish: return "pl";
            default: return "en";
        }
    }

    private static string Norm(string s) => System.Text.RegularExpressions.Regex.Replace(s.Trim(), @"\s+", " ").ToLowerInvariant();

    private static void LoadTable()
    {
        if (table != null) return;
        table = new Dictionary<string, Dictionary<string, string>>();
        var asset = Resources.Load<TextAsset>("Localization/strings");
        if (asset == null) { Debug.LogWarning("Localization: Resources/Localization/strings.txt nahi mili"); return; }
        string[] lines = asset.text.Replace("\r", "").Split('\n');
        if (lines.Length == 0) return;
        string[] codes = lines[0].Split('\t');
        for (int i = 1; i < lines.Length; i++)
        {
            if (string.IsNullOrWhiteSpace(lines[i]) || lines[i].StartsWith("#")) continue;
            string[] cols = lines[i].Split('\t');
            var row = new Dictionary<string, string>();
            for (int c = 0; c < cols.Length && c < codes.Length; c++) row[codes[c].Trim()] = cols[c].Trim();
            table[Norm(cols[0])] = row;
        }
    }
}
