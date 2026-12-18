using TMPro;
using UnityEngine;

/// <summary>Khud lagta hai (Localization). Asal English yaad rakhta hai aur zaban badalne par text badal deta hai.</summary>
[DisallowMultipleComponent]
public class LocalizedTMP : MonoBehaviour
{
    [SerializeField] private string english;
    private TMP_Text text;

    public void Init(string englishText)
    {
        english = englishText;
        text = GetComponent<TMP_Text>();
        Apply();
    }

    private void OnEnable() { Localization.OnLanguageChanged += Apply; if (text != null) Apply(); }
    private void OnDisable() { Localization.OnLanguageChanged -= Apply; }

    private void Apply()
    {
        if (text == null) text = GetComponent<TMP_Text>();
        if (text == null || string.IsNullOrEmpty(english)) return;
        Localization.TryTranslate(english, out string t);
        text.text = t;
    }
}
