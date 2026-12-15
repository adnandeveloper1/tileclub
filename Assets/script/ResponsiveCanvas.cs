using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Har phone screen pe UI ko sahi fit karta hai: lambe phones (19.5:9, 20:9), 16:9, tablets, aur notch wale phones.
///
/// Kaise kaam karta hai (simple):
/// - Hamare saare scenes 1080x1920 "design box" me bane hain.
/// - Ye script har scene load pe khud har Canvas pe lag jati hai (koi scene edit nahi chahiye,
///   naye levels bhi automatically cover ho jate hain).
/// - Ye UI ka scale aisa set karti hai ke poora design box hamesha screen ke SAFE AREA ke andar aaye
///   (notch / camera cut-out / gesture bar se bahar), kuch bhi cut ya stretch nahi hota.
/// - Background images ("bg" / "background" naam wali) poori screen cover karti hain bina stretch ke
///   (thora sa side se crop ho sakta hai, lekin kabhi pichki ya kheenchi hui nahi lagti).
///
/// - Jo cheezein screen ke top edge se chipki hain (jaise Settings ka Header) unhe notch ke neeche le aati hai.
///
/// Kisi canvas pe ye na lagani ho to us Canvas GameObject pe "ResponsiveCanvasIgnore" component laga do.
/// </summary>
[DisallowMultipleComponent]
public class ResponsiveCanvas : MonoBehaviour
{
    // Design box: scenes 1080x1920 me bane hain. Height me 20 units extra margin, kyun ke kuch top/bottom
    // buttons design box ke edge se thora bahar nikle hue hain.
    public static readonly Vector2 DefaultDesignSize = new Vector2(1080f, 1940f);

    private Canvas canvas;
    private CanvasScaler scaler;
    private Vector2 designSize;

    private Rect lastSafeArea;
    private int lastScreenW, lastScreenH;

    private class CoverImage
    {
        public RectTransform rect;
        public Vector2 baseSize;
    }
    private readonly List<CoverImage> coverImages = new List<CoverImage>();

    // Screen ke top edge se chipke hue elements (jaise Settings ka Header): notch ke neeche shift karne hain.
    private class TopEdgeItem
    {
        public RectTransform rect;
        public Vector2 baseOffsetMax;
        public Vector2 baseOffsetMin;
        public bool moveWhole; // true = poora element neeche, false = sirf upar wala edge neeche
    }
    private readonly List<TopEdgeItem> topEdgeItems = new List<TopEdgeItem>();

    // Design box ke upar wali patti mein center-anchored cheezein (Settings, coins, Back, "SHOP" title):
    // lambe phones par inhein screen ke upar (safe area ke top) tak le jao, taake neeche na lagein.
    private class TopBandItem
    {
        public RectTransform rect;
        public Vector2 basePos;
        public float unitsPerCanvasUnit; // parent ki scale (aksar 1)
    }
    private readonly List<TopBandItem> topBandItems = new List<TopBandItem>();

    // ---------------- Auto setup (har scene pe khud chalta hai) ----------------

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap()
    {
        // Game sirf portrait me chale, phone ghumane pe UI landscape me na toote.
        Screen.autorotateToLandscapeLeft = false;
        Screen.autorotateToLandscapeRight = false;
        Screen.autorotateToPortraitUpsideDown = false;
        Screen.orientation = ScreenOrientation.Portrait;

        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        CanvasScaler[] scalers = Object.FindObjectsByType<CanvasScaler>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (CanvasScaler s in scalers)
        {
            if (s.GetComponent<ResponsiveCanvas>() != null) continue;
            if (s.GetComponent<ResponsiveCanvasIgnore>() != null) continue;

            Canvas c = s.GetComponent<Canvas>();
            if (c == null || !c.isRootCanvas || c.renderMode == RenderMode.WorldSpace) continue;

            s.gameObject.AddComponent<ResponsiveCanvas>();
        }
    }

    // ---------------- Per-canvas logic ----------------

    private void Awake()
    {
        canvas = GetComponent<Canvas>();
        scaler = GetComponent<CanvasScaler>();

        designSize = PickDesignSize(scaler);

        // Scale hum khud calculate karenge (safe area ke hisaab se), is liye Constant Pixel Size mode.
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;

        CollectTopEdgeItems(); // pehle ye, taake background ka AspectRatioFitter isay confuse na kare
        CollectBackgrounds();
        CollectTopBandItems();
        Apply();
    }

    private void Update()
    {
        if (Screen.width != lastScreenW || Screen.height != lastScreenH || Screen.safeArea != lastSafeArea)
            Apply();
    }

    private static Vector2 PickDesignSize(CanvasScaler s)
    {
        if (s.uiScaleMode != CanvasScaler.ScaleMode.ScaleWithScreenSize)
            return DefaultDesignSize; // jaise reward scene (Constant Pixel Size tha)

        Vector2 r = s.referenceResolution;
        if (Mathf.Approximately(r.x, 1080f) && Mathf.Approximately(r.y, 1920f))
            return DefaultDesignSize;

        if (r.y >= r.x)
            return r; // koi aur portrait reference

        // Landscape reference (jaise Purchase scene ka 800x600, width match): scene ko width ke hisaab
        // se 16:9 portrait me design kiya gaya hai.
        return new Vector2(r.x, r.x * 1920f / 1080f);
    }

    private void Apply()
    {
        int w = Screen.width;
        int h = Screen.height;
        if (w <= 0 || h <= 0) return;

        lastScreenW = w;
        lastScreenH = h;
        lastSafeArea = Screen.safeArea;

        // Screen ke center se safe area ka sab se chhota faasla (dono taraf barabar rakhne ke liye,
        // kyun ke hamari UI center-anchored hai).
        Rect safe = lastSafeArea;
        float cx = w * 0.5f, cy = h * 0.5f;
        float halfW = Mathf.Min(cx - safe.xMin, safe.xMax - cx);
        float halfH = Mathf.Min(cy - safe.yMin, safe.yMax - cy);
        if (halfW <= 1f || halfH <= 1f) { halfW = cx; halfH = cy; }

        float scale = Mathf.Min(2f * halfW / designSize.x, 2f * halfH / designSize.y);
        scale = Mathf.Max(0.01f, scale);

        scaler.scaleFactor = scale;
        canvas.scaleFactor = scale; // turant apply ho, agle frame ka wait na kare

        // Background images ko poori screen cover karwao (aspect same rakh ke).
        float canvasW = w / scale;
        float canvasH = h / scale;
        foreach (CoverImage ci in coverImages)
        {
            if (ci.rect == null) continue;
            float k = Mathf.Max(1f, Mathf.Max(canvasW / ci.baseSize.x, canvasH / ci.baseSize.y)) * 1.02f;
            ci.rect.sizeDelta = ci.baseSize * k;
        }

        // Top se chipke elements ko notch / status bar ke neeche le aao.
        float topInset = Mathf.Max(0f, (h - safe.yMax) / scale);
        foreach (TopEdgeItem item in topEdgeItems)
        {
            if (item.rect == null) continue;
            Vector2 down = new Vector2(0f, topInset);
            item.rect.offsetMax = item.baseOffsetMax - down;
            item.rect.offsetMin = item.moveWhole ? item.baseOffsetMin - down : item.baseOffsetMin;
        }

        // Lambe phone: design box ke upar jitni khaali jagah hai, top patti ke items utna upar.
        float safeTopFromCenter = (safe.yMax - h * 0.5f) / scale;
        float extraUp = Mathf.Max(0f, safeTopFromCenter - designSize.y * 0.5f);
        foreach (TopBandItem item in topBandItems)
        {
            if (item.rect == null) continue;
            item.rect.anchoredPosition = item.basePos + new Vector2(0f, extraUp * item.unitsPerCanvasUnit);
        }
    }

    private void CollectTopEdgeItems()
    {
        RectTransform[] rects = GetComponentsInChildren<RectTransform>(true);
        foreach (RectTransform rt in rects)
        {
            if (rt == transform) continue;
            if (!Mathf.Approximately(rt.anchorMax.y, 1f)) continue;
            if (rt.GetComponent<ResponsiveCanvasIgnore>() != null) continue;
            if (!ParentsAreFullScreen(rt, false)) continue;

            bool topAnchored = Mathf.Approximately(rt.anchorMin.y, 1f);
            // Stretch wale (jaise Scroll View) tabhi, jab unka top edge pehle se top se neeche ho (header ke neeche).
            bool stretchBelowTop = !topAnchored && rt.offsetMax.y < -0.5f;
            if (!topAnchored && !stretchBelowTop) continue;

            topEdgeItems.Add(new TopEdgeItem
            {
                rect = rt,
                baseOffsetMax = rt.offsetMax,
                baseOffsetMin = rt.offsetMin,
                moveWhole = topAnchored
            });
        }
    }

    private void CollectTopBandItems()
    {
        float halfH = designSize.y * 0.5f;
        float bandBottom = halfH - 170f;      // item ka upar wala kinara is se upar ho
        float minCenter = halfH * 0.6f;       // aur item ka center design ke upar wale hisse mein
        float maxHeight = designSize.y * 0.25f;

        var picked = new HashSet<Transform>();
        RectTransform[] rects = GetComponentsInChildren<RectTransform>(true);
        foreach (RectTransform rt in rects) // parent pehle aata hai, phir bachche
        {
            if (rt == transform) continue;
            if (rt.anchorMin != rt.anchorMax || !Mathf.Approximately(rt.anchorMin.y, 0.5f)) continue;
            if (rt.GetComponent<ResponsiveCanvasIgnore>() != null) continue;
            if (HasPickedParent(rt, picked)) continue;
            if (!ParentsKeepCenter(rt)) continue;
            bool isCover = false;
            foreach (CoverImage ci in coverImages) if (ci.rect == rt) { isCover = true; break; }
            if (isCover) continue;

            Rect r = rt.rect;
            if (r.height > maxHeight) continue;
            Vector3 topLocal = transform.InverseTransformPoint(rt.TransformPoint(new Vector3(r.center.x, r.yMax, 0f)));
            Vector3 midLocal = transform.InverseTransformPoint(rt.TransformPoint(new Vector3(r.center.x, r.center.y, 0f)));
            float canvasScale = transform.lossyScale.y;
            if (canvasScale <= 0f) canvasScale = 1f;
            // InverseTransformPoint canvas ki local units deta hai (design units).
            if (topLocal.y < bandBottom || midLocal.y < minCenter) continue;

            float parentScale = rt.parent != null ? rt.parent.lossyScale.y / canvasScale : 1f;
            topBandItems.Add(new TopBandItem
            {
                rect = rt,
                basePos = rt.anchoredPosition,
                unitsPerCanvasUnit = parentScale > 0.0001f ? 1f / parentScale : 1f
            });
            picked.Add(rt);
        }
    }

    private bool HasPickedParent(Transform t, HashSet<Transform> picked)
    {
        for (Transform p = t.parent; p != null && p != transform; p = p.parent)
            if (picked.Contains(p)) return true;
        return false;
    }

    // Parent chain canvas tak: ya poori screen pe stretch (bina margin), ya center pe chhota container.
    // Aisi chain mein item ki jagah canvas ke center se fix rehti hai.
    private bool ParentsKeepCenter(RectTransform rt)
    {
        Transform p = rt.parent;
        while (p != null && p != transform)
        {
            RectTransform prt = p as RectTransform;
            if (prt == null) return false;
            if (prt.GetComponent<SafeAreaFitter>() != null) return false; // wo khud notch sambhalta hai
            if (prt.GetComponent<ScrollRect>() != null || prt.GetComponent<Mask>() != null || prt.GetComponent<RectMask2D>() != null) return false;
            bool stretch = prt.anchorMin == Vector2.zero && prt.anchorMax == Vector2.one
                           && prt.offsetMin.sqrMagnitude < 0.25f && prt.offsetMax.sqrMagnitude < 0.25f;
            bool centerPoint = prt.anchorMin == prt.anchorMax && prt.anchorMin == new Vector2(0.5f, 0.5f)
                               && Mathf.Abs(prt.anchoredPosition.y) < 1f;
            if (!stretch && !centerPoint) return false;
            p = p.parent;
        }
        return p == transform;
    }

    private void CollectBackgrounds()
    {
        Image[] images = GetComponentsInChildren<Image>(true);
        foreach (Image img in images)
        {
            string n = img.gameObject.name.ToLowerInvariant();
            if (!n.Contains("bg") && !n.Contains("background")) continue;

            RectTransform rt = img.rectTransform;
            if (img.GetComponent<AspectRatioFitter>() != null) continue; // pehle se envelope laga hua hai
            if (img.GetComponent<ResponsiveCanvasIgnore>() != null) continue;

            bool fullStretch = rt.anchorMin == Vector2.zero && rt.anchorMax == Vector2.one;
            bool centered = rt.anchorMin == rt.anchorMax;

            if (fullStretch)
            {
                // Screen pe kheench ke lagi hui picture: aspect fix karo (envelope = cover).
                if (img.sprite == null || img.type != Image.Type.Simple || img.preserveAspect) continue;
                if (!ParentsAreFullScreen(rt, true)) continue;

                Rect sr = img.sprite.rect;
                if (sr.width <= 0f || sr.height <= 0f) continue;

                AspectRatioFitter fitter = img.gameObject.AddComponent<AspectRatioFitter>();
                fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                fitter.aspectRatio = sr.width / sr.height;
            }
            else if (centered)
            {
                // Fixed size full-screen picture / dark overlay (jaise 1080x1920): bada karke cover karwao.
                Vector2 size = rt.sizeDelta;
                if (size.x < designSize.x * 0.9f || size.y < designSize.y * 0.9f) continue;
                coverImages.Add(new CoverImage { rect = rt, baseSize = size });
            }
        }
    }

    // Parent chain canvas tak full-screen hai? (warna envelope kisi chhote card ko bigaad sakta hai)
    private bool ParentsAreFullScreen(RectTransform rt, bool allowSafeAreaFitter)
    {
        Transform p = rt.parent;
        while (p != null && p != transform)
        {
            RectTransform prt = p as RectTransform;
            if (prt == null) return false;
            bool stretch = prt.anchorMin == Vector2.zero && prt.anchorMax == Vector2.one;
            bool hasFitter = prt.GetComponent<SafeAreaFitter>() != null;
            if (hasFitter && !allowSafeAreaFitter) return false; // wo panel notch khud handle karta hai
            if (!stretch && !hasFitter) return false;
            // Top-edge check ke liye parent bilkul poori screen ka ho (koi margin nahi), warna double shift hoga.
            if (!allowSafeAreaFitter && (prt.offsetMin.sqrMagnitude > 0.25f || prt.offsetMax.sqrMagnitude > 0.25f)) return false;
            p = p.parent;
        }
        return p == transform;
    }
}
