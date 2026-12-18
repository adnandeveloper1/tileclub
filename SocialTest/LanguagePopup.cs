using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Setting scene ke "LANGUAGE" button (PillButton_Language) par khud lag jata hai.
/// Reference jaisa popup: LANGUAGE title, X, scroll list (chuni hui zaban green), CONFIRM.
/// Sab code se banta hai, scene edit ki zaroorat nahi.
/// </summary>
public class LanguagePopup : MonoBehaviour
{
    private const string ButtonName = "PillButton_Language";

    // Rang (reference jaise)
    private static readonly Color Dim = new Color(0f, 0.03f, 0.12f, 0.72f);
    private static readonly Color PanelTop = Hex("#4FD2FF");
    private static readonly Color PanelBottom = Hex("#1E9BE8");
    private static readonly Color Navy = Hex("#0D2A66");
    private static readonly Color Selected = Hex("#2FA84F");
    private static readonly Color ListBg = new Color(1f, 1f, 1f, 0.16f);

    private static Sprite round, gradient;
    private TMP_FontAsset font;
    private GameObject root;
    private string pending;
    private readonly List<(string code, Image fill)> rows = new List<(string, Image)>();
    private TMP_Text title, confirmLabel;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    private static void OnSceneLoaded(Scene s, LoadSceneMode m)
    {
        var go = GameObject.Find(ButtonName);
        if (go == null) return;
        var btn = go.GetComponent<Button>();
        if (btn == null || go.GetComponent<LanguagePopup>() != null) return;
        var p = go.AddComponent<LanguagePopup>();
        var label = go.GetComponentInChildren<TMP_Text>(true);
        p.font = label != null ? label.font : TMP_Settings.defaultFontAsset;
        btn.onClick.AddListener(p.Show);
    }

    /// <summary>Test ke liye bhi (Editor).</summary>
    public void Show()
    {
        if (root == null) Build();
        pending = Localization.Current;
        RefreshRows();
        RefreshTexts();
        root.SetActive(true);
    }

    private void Hide() { if (root != null) root.SetActive(false); }

    private void Confirm()
    {
        Localization.SetLanguage(pending);
        RefreshTexts();
        Hide();
    }

    private void Update()
    {
        if (root != null && root.activeSelf && Input.GetKeyDown(KeyCode.Escape)) Hide();
    }

    private void OnDestroy() { if (root != null) Destroy(root); }

    // ---------------- build ----------------

    private void Build()
    {
        MakeSprites();

        root = new GameObject("LanguagePopupCanvas", typeof(RectTransform));
        var canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 300;
        var scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080, 1920);
        scaler.matchWidthOrHeight = Screen.height / (float)Screen.width > 1920f / 1080f ? 0f : 1f;
        root.AddComponent<GraphicRaycaster>();

        // andhera background (bahar click = band)
        var dim = Rect("Dim", root.transform);
        Stretch(dim, 0);
        var dimImg = Img(dim, null, Dim);
        dimImg.gameObject.AddComponent<Button>().onClick.AddListener(Hide);

        // panel: white border + cyan gradient
        var panel = Rect("Panel", root.transform);
        Center(panel, new Vector2(0, 0), new Vector2(860, 1260));
        Img(panel, round, Color.white).type = Image.Type.Sliced;
        var inner = Rect("Inner", panel);
        Stretch(inner, 8);
        var innerImg = Img(inner, round, PanelBottom); innerImg.type = Image.Type.Sliced;
        // upar halki chamak (reference jaisa gradient feel)
        var shine = Rect("Shine", inner);
        shine.anchorMin = new Vector2(0, 0.55f); shine.anchorMax = Vector2.one;
        shine.offsetMin = Vector2.zero; shine.offsetMax = Vector2.zero;
        var sh = Img(shine, gradient, Color.white); sh.type = Image.Type.Sliced; sh.raycastTarget = false;
        innerImg.raycastTarget = true; // panel ke andar click se band na ho

        title = Text(inner, Localization.Tr("LANGUAGE"), 70, Color.white);
        Top(title.rectTransform, -40, 100);

        // X button
        var x = Rect("Close", inner);
        x.anchorMin = x.anchorMax = new Vector2(1, 1);
        x.pivot = new Vector2(1, 1);
        x.anchoredPosition = new Vector2(-24, -24);
        x.sizeDelta = new Vector2(100, 100);
        var xi = Img(x, null, new Color(0, 0, 0, 0));
        var xt = Text(x, "X", 72, Color.white);
        Stretch(xt.rectTransform, 0);
        x.gameObject.AddComponent<Button>().targetGraphic = xi;
        x.GetComponent<Button>().onClick.AddListener(Hide);

        // list area
        var area = Rect("ListArea", inner);
        area.anchorMin = new Vector2(0, 0); area.anchorMax = new Vector2(1, 1);
        area.offsetMin = new Vector2(40, 200); area.offsetMax = new Vector2(-40, -160);
        Img(area, round, ListBg).type = Image.Type.Sliced;

        var viewport = Rect("Viewport", area);
        Stretch(viewport, 14);
        Img(viewport, null, new Color(0, 0, 0, 0));
        viewport.gameObject.AddComponent<RectMask2D>();

        var content = Rect("Content", viewport);
        content.anchorMin = new Vector2(0, 1); content.anchorMax = new Vector2(1, 1);
        content.pivot = new Vector2(0.5f, 1);
        content.offsetMin = Vector2.zero; content.offsetMax = Vector2.zero;
        var vlg = content.gameObject.AddComponent<VerticalLayoutGroup>();
        vlg.spacing = 22; vlg.padding = new RectOffset(16, 16, 10, 10);
        vlg.childControlHeight = true; vlg.childControlWidth = true;
        vlg.childForceExpandHeight = false; vlg.childForceExpandWidth = true;
        content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var scroll = area.gameObject.AddComponent<ScrollRect>();
        scroll.viewport = viewport; scroll.content = content;
        scroll.horizontal = false; scroll.movementType = ScrollRect.MovementType.Elastic;
        scroll.scrollSensitivity = 30;

        rows.Clear();
        foreach (var lang in Localization.Languages)
        {
            string code = lang.code;
            var fill = Pill(content, lang.name, 50, out var b);
            b.GetComponent<LayoutElement>().preferredHeight = 104;
            b.onClick.AddListener(() => { pending = code; RefreshRows(); });
            rows.Add((code, fill));
        }

        // CONFIRM
        var confirmHolder = Rect("ConfirmHolder", inner);
        confirmHolder.anchorMin = confirmHolder.anchorMax = new Vector2(0.5f, 0);
        confirmHolder.pivot = new Vector2(0.5f, 0);
        confirmHolder.anchoredPosition = new Vector2(0, 50);
        confirmHolder.sizeDelta = new Vector2(440, 120);
        Pill(confirmHolder, Localization.Tr("CONFIRM"), 56, out var cb, true);
        confirmLabel = cb.GetComponentInChildren<TMP_Text>();
        cb.onClick.AddListener(Confirm);

        root.SetActive(false);
    }

    /// <summary>Navy pill + safed border (Setting ke buttons jaisa). Andar wali fill Image return.</summary>
    private Image Pill(RectTransform parent, string label, float size, out Button button, bool stretch = false)
    {
        var b = Rect(label + "Button", parent);
        if (stretch) Stretch(b, 0);
        b.gameObject.AddComponent<LayoutElement>();
        var ring = Img(b, round, Color.white); ring.type = Image.Type.Sliced;
        var f = Rect("Fill", b);
        Stretch(f, 6);
        var fill = Img(f, round, Navy); fill.type = Image.Type.Sliced; fill.raycastTarget = false;
        fill.pixelsPerUnitMultiplier = 1.15f;
        var t = Text(f, label, size, Color.white);
        Stretch(t.rectTransform, 8);
        button = b.gameObject.AddComponent<Button>();
        button.targetGraphic = ring;
        var c = button.colors; c.pressedColor = new Color(0.8f, 0.8f, 0.8f); button.colors = c;
        return fill;
    }

    private void RefreshRows()
    {
        foreach (var r in rows) r.fill.color = r.code == pending ? Selected : Navy;
    }

    private void RefreshTexts()
    {
        if (title != null) title.text = Localization.Tr("LANGUAGE");
        if (confirmLabel != null) confirmLabel.text = Localization.Tr("CONFIRM");
    }

    // ---------------- helpers ----------------

    private TMP_Text Text(RectTransform parent, string s, float size, Color c)
    {
        var rt = Rect("Text", parent);
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.text = s; t.fontSize = size; t.color = c;
        t.fontStyle = FontStyles.Bold;
        t.alignment = TextAlignmentOptions.Center;
        t.enableWordWrapping = false;
        t.enableAutoSizing = true; t.fontSizeMin = 24; t.fontSizeMax = size;
        t.raycastTarget = false;
        return t;
    }

    private static RectTransform Rect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = 5;
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        return rt;
    }

    private static Image Img(RectTransform rt, Sprite s, Color c)
    {
        var i = rt.gameObject.AddComponent<Image>();
        i.sprite = s; i.color = c;
        return i;
    }

    private static void Stretch(RectTransform rt, float inset)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(inset, inset); rt.offsetMax = new Vector2(-inset, -inset);
    }

    private static void Center(RectTransform rt, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos; rt.sizeDelta = size;
    }

    private static void Top(RectTransform rt, float y, float h)
    {
        rt.anchorMin = new Vector2(0, 1); rt.anchorMax = new Vector2(1, 1);
        rt.pivot = new Vector2(0.5f, 1);
        rt.offsetMin = new Vector2(120, y - h); rt.offsetMax = new Vector2(-120, y);
    }

    private static Color Hex(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }

    private static void MakeSprites()
    {
        if (round != null) return;
        // gol kono wala 9-slice sprite (radius 48)
        const int S = 128, R = 48;
        var tex = new Texture2D(S, S, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var px = new Color32[S * S];
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float cx = Mathf.Clamp(x + 0.5f, R, S - R), cy = Mathf.Clamp(y + 0.5f, R, S - R);
                float d = Mathf.Sqrt((x + 0.5f - cx) * (x + 0.5f - cx) + (y + 0.5f - cy) * (y + 0.5f - cy));
                byte a = (byte)(Mathf.Clamp01(R - d + 0.5f) * 255);
                px[y * S + x] = new Color32(255, 255, 255, a);
            }
        tex.SetPixels32(px); tex.Apply();
        round = Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100, 0, SpriteMeshType.FullRect, new Vector4(R, R, R, R));

        // panel gradient (upar halka, neeche gehra cyan) gol kono ke saath
        var g = new Texture2D(S, S, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var gp = new Color32[S * S];
        for (int y = 0; y < S; y++)
        {
            Color c = Color.Lerp(PanelBottom, PanelTop, Mathf.Clamp01((y - R) / (float)(S - 2 * R)) * 0.5f + (y >= S - R ? 0.5f : 0f));
            for (int x = 0; x < S; x++) { c.a = px[y * S + x].a / 255f; gp[y * S + x] = c; }
        }
        g.SetPixels32(gp); g.Apply();
        gradient = Sprite.Create(g, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100, 0, SpriteMeshType.FullRect, new Vector4(R, R, R, R));
    }
}
