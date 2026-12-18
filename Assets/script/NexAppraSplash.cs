using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// "Powered by NexAppra" splash. Unity ke "Made with Unity" ke baad, loading scene se pehle dikhta hai.
/// Kisi scene mein kuch add nahi karna: game khulte hi (sirf pehli dafa, jab pehla scene "loading" ho)
/// ye khud ban jata hai. Is dauran game ka time ruka rehta hai (Time.timeScale = 0), is liye loading bar
/// aur logo animation splash khatam hone ke baad hi chalte hain.
/// Tasveer: Assets/Resources/NexAppraSplash.png (badalni ho to isi naam se nayi rakh do).
/// </summary>
public class NexAppraSplash : MonoBehaviour
{
    private const string FirstScene = "loading";
    private const string ImageName = "NexAppraSplash";

    // Timing (seconds) - video jaisa: thora andhera, logo fade in, rukta hai, fade out
    private const float StartDark = 0.4f;
    private const float FadeIn = 0.7f;
    private const float Hold = 1.6f;
    private const float FadeOut = 0.6f;
    private const float Reveal = 0.35f;

    private static readonly Color BgColor = new Color32(17, 17, 23, 255);

    private CanvasGroup panelGroup;
    private CanvasGroup imageGroup;
    private float savedTimeScale = 1f;

    /// <summary>true karo to start mein "Powered by NexAppra" screen phir se aayegi.</summary>
    public static bool Enabled = false;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Show()
    {
        if (!Enabled) return; // user ne 2026-12-17 ko start wali screen band karwai
        if (SceneManager.GetActiveScene().name != FirstScene) return;
        var tex = Resources.Load<Texture2D>(ImageName);
        if (tex == null) return;

        var go = new GameObject("NexAppraSplash");
        DontDestroyOnLoad(go);
        go.AddComponent<NexAppraSplash>().Build(tex);
    }

    private void Build(Texture2D tex)
    {
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 32000;
        gameObject.AddComponent<GraphicRaycaster>(); // neeche wale buttons touch na hon
        gameObject.AddComponent<ResponsiveCanvasIgnore>();

        // Poori screen ka dark panel
        var panel = new GameObject("Panel", typeof(RectTransform));
        panel.transform.SetParent(transform, false);
        Stretch(panel.GetComponent<RectTransform>());
        var bg = panel.AddComponent<Image>();
        bg.color = BgColor;
        panelGroup = panel.AddComponent<CanvasGroup>();

        // Tasveer: screen ko cover kare, shape kharab na ho (background same rang ka hai)
        var imgGo = new GameObject("Logo", typeof(RectTransform));
        imgGo.transform.SetParent(panel.transform, false);
        var rt = imgGo.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        var raw = imgGo.AddComponent<RawImage>();
        raw.texture = tex;
        raw.raycastTarget = false;
        var fit = imgGo.AddComponent<AspectRatioFitter>();
        fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        fit.aspectRatio = (float)tex.width / tex.height;
        imageGroup = imgGo.AddComponent<CanvasGroup>();
        imageGroup.alpha = 0f;

        savedTimeScale = Time.timeScale;
        Time.timeScale = 0f;
        StartCoroutine(Run());
    }

    private static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
    }

    private IEnumerator Run()
    {
        yield return Wait(StartDark);
        yield return Fade(imageGroup, 0f, 1f, FadeIn);
        yield return Wait(Hold);
        yield return Fade(imageGroup, 1f, 0f, FadeOut);

        Time.timeScale = savedTimeScale <= 0f ? 1f : savedTimeScale;
        yield return Fade(panelGroup, 1f, 0f, Reveal);
        Destroy(gameObject);
    }

    // Game khulte waqt pehle frames atak sakte hain; ek frame mein zyada se zyada 1/30 sec ginte hain
    // taake fade-in chhoot na jaye.
    private static float Step() => Mathf.Min(Time.unscaledDeltaTime, 1f / 30f);

    private static IEnumerator Wait(float seconds)
    {
        float t = 0f;
        while (t < seconds) { t += Step(); yield return null; }
    }

    private static IEnumerator Fade(CanvasGroup g, float from, float to, float seconds)
    {
        float t = 0f;
        while (t < seconds)
        {
            t += Step();
            float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / seconds));
            g.alpha = Mathf.Lerp(from, to, k);
            yield return null;
        }
        g.alpha = to;
    }

    private void OnDestroy()
    {
        if (Time.timeScale == 0f) Time.timeScale = savedTimeScale <= 0f ? 1f : savedTimeScale;
    }
}
