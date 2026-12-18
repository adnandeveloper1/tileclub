using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Drives the loading-screen progress bar. Works in two modes:
///
///  A) Simulated loading (default) — fills 0 -> 1 over `simulatedDuration`
///     seconds, then invokes `onLoadingComplete` (hook this up to show your
///     main menu / start button in the Inspector).
///
///  B) Real scene load — set `loadSceneOnComplete = true` and type the
///     scene name in `sceneToLoad`. The bar will then reflect Unity's
///     actual async scene-loading progress instead of a fake timer.
/// </summary>
public class LoadingBarController : MonoBehaviour
{
    [Header("References")]
    [Tooltip("The Image with Image Type = Filled that visually represents progress.")]
    [SerializeField] private Image fillImage;

    [Tooltip("Optional TMP text that shows the percent, e.g. \"Loading... 75%\".")]
    [SerializeField] private TMP_Text percentText;
    [Tooltip("{0} = percent number (0-100).")]
    [SerializeField] private string percentFormat = "Loading... {0}%";
    [Tooltip("Dark outline around the percent text (0 = none).")]
    [SerializeField, Range(0f, 0.5f)] private float percentOutline = 0.25f;
    [SerializeField] private Color percentOutlineColor = new Color(0.05f, 0.2f, 0.45f, 1f);
    [Tooltip("Gol mota font (Resources path). Khali = scene wala font.")]
    [SerializeField] private string percentFontResource = "Fonts/Fredoka-Bold";
    [Tooltip("Loading text ka rang.")]
    [SerializeField] private Color percentTextColor = new Color(0.55f, 0.88f, 1f, 1f); // #8CE0FF sky blue
    [Tooltip("Text ke neeche halka gehra saya (reference jaisa).")]
    [SerializeField] private Color percentShadowColor = new Color(0.01f, 0.06f, 0.18f, 0.92f);
    [SerializeField] private Vector2 percentShadowPixels = new Vector2(3f, -7f);
    [Tooltip("Text ka size (reference jaisa bara).")]
    [SerializeField] private float percentFontSize = 60f;

    [Tooltip("Optional chamakti tip (fill ke aage chalti hai). Parent = bar, anchor left-middle.")]
    [SerializeField] private RectTransform tipImage;

    [Header("Mode")]
    [SerializeField] private bool loadSceneOnComplete = false;
    [SerializeField] private string sceneToLoad = "GameScene";

    [Header("Timing")]
    [Tooltip("Used in simulated mode, and as a MINIMUM time in real-load mode so the bar never just flashes full instantly.")]
    [SerializeField] private float simulatedDuration = 2.5f;

    [Tooltip("Higher = fill catches up to target progress faster (snappier). Lower = smoother/slower catch-up.")]
    [SerializeField] private float fillSmoothSpeed = 1.5f;

    [Header("Events")]
    public UnityEvent onLoadingComplete;

    private float displayedProgress = 0f;

    private void Start()
    {
        if (fillImage == null)
        {
            Debug.LogError("LoadingBarController: fillImage is not assigned in the Inspector.");
            return;
        }

        fillImage.fillAmount = 0f;
        if (percentText != null)
            StylePercentText();
        UpdatePercentText(0f);

        if (loadSceneOnComplete)
            StartCoroutine(RealSceneLoadRoutine());
        else
            StartCoroutine(SimulatedLoadRoutine());
    }

    /// <summary>Fake progress bar: just fills up smoothly over `simulatedDuration` seconds.</summary>
    private IEnumerator SimulatedLoadRoutine()
    {
        float elapsed = 0f;

        while (elapsed < simulatedDuration)
        {
            elapsed += Time.deltaTime;
            float target = Mathf.Clamp01(elapsed / simulatedDuration);

            displayedProgress = Mathf.MoveTowards(displayedProgress, target, fillSmoothSpeed * Time.deltaTime);
            fillImage.fillAmount = displayedProgress;
            UpdatePercentText(displayedProgress);
            yield return null;
        }

        // Make sure it visually lands exactly on full before continuing.
        fillImage.fillAmount = 1f;
        UpdatePercentText(1f);
        onLoadingComplete?.Invoke();
    }

    /// <summary>Real progress bar: reflects Unity's actual async scene load.</summary>
    private IEnumerator RealSceneLoadRoutine()
    {
        float elapsed = 0f;
        AsyncOperation operation = SceneManager.LoadSceneAsync(sceneToLoad);
        operation.allowSceneActivation = false;

        while (operation.progress < 0.9f || elapsed < simulatedDuration)
        {
            elapsed += Time.deltaTime;

            // Unity reports 0 -> 0.9 while loading; the final 0.9 -> 1 only
            // happens once we allow scene activation, so we remap to 0-1 here.
            float realProgress = Mathf.Clamp01(operation.progress / 0.9f);
            float timeProgress = Mathf.Clamp01(elapsed / simulatedDuration);
            float target = Mathf.Min(realProgress, timeProgress);

            displayedProgress = Mathf.MoveTowards(displayedProgress, target, fillSmoothSpeed * Time.deltaTime);
            fillImage.fillAmount = displayedProgress;
            UpdatePercentText(displayedProgress);
            yield return null;
        }

        // Smoothly finish the last stretch to 100% before switching scenes.
        while (displayedProgress < 1f)
        {
            displayedProgress = Mathf.MoveTowards(displayedProgress, 1f, fillSmoothSpeed * Time.deltaTime);
            fillImage.fillAmount = displayedProgress;
            UpdatePercentText(displayedProgress);
            yield return null;
        }

        onLoadingComplete?.Invoke();
        operation.allowSceneActivation = true;
    }

    private int lastPercent = -1;
    private static TMP_FontAsset roundFont;
    private TextMeshProUGUI percentShadow;

    /// <summary>Reference jaisa: gol bold font, safed face, patla outline, neeche naram saya.</summary>
    private void StylePercentText()
    {
        if (!string.IsNullOrEmpty(percentFontResource))
        {
            if (roundFont == null)
            {
                Font f = Resources.Load<Font>(percentFontResource);
                if (f != null)
                    roundFont = TMP_FontAsset.CreateFontAsset(f, 90, 9,
                        UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 1024, 1024,
                        AtlasPopulationMode.Dynamic);
            }
            if (roundFont != null) percentText.font = roundFont;
        }

        percentText.fontStyle = FontStyles.Normal; // font khud bold hai
        if (percentFontSize > 0f) { percentText.enableAutoSizing = false; percentText.fontSize = percentFontSize; }
        percentText.extraPadding = true;
        percentText.color = percentTextColor;

        // Saya: text ki dark copy, thora neeche/daayein, asal text ke peeche
        if (percentShadow == null)
        {
            var go = new GameObject("LoadingText Shadow", typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            var src = percentText.rectTransform;
            rt.SetParent(src.parent, false);
            rt.SetSiblingIndex(src.GetSiblingIndex());
            rt.anchorMin = src.anchorMin; rt.anchorMax = src.anchorMax; rt.pivot = src.pivot;
            rt.sizeDelta = src.sizeDelta; rt.localScale = src.localScale;
            rt.anchoredPosition = src.anchoredPosition + percentShadowPixels;
            percentShadow = go.AddComponent<TextMeshProUGUI>();
            percentShadow.raycastTarget = false;
        }
        percentShadow.font = percentText.font;
        percentShadow.fontSize = percentText.fontSize;
        percentShadow.fontStyle = percentText.fontStyle;
        percentShadow.alignment = percentText.alignment;
        percentShadow.enableWordWrapping = false;
        percentShadow.color = percentShadowColor;
        percentShadow.text = percentText.text;
    }

    /// <summary>TMP text mein "Loading... 75%" likhta hai (sirf jab number badle).</summary>
    private void LateUpdate()
    {
        if (tipImage == null || fillImage == null) return;
        var bar = tipImage.parent as RectTransform;
        float p = fillImage.fillAmount;
        tipImage.gameObject.SetActive(p > 0.02f);
        if (bar != null)
            tipImage.anchoredPosition = new Vector2(bar.rect.width * p, 0f);
        // halki si chamak (pulse)
        float s = 1f + 0.12f * Mathf.Sin(Time.unscaledTime * 6f);
        tipImage.localScale = new Vector3(s, s, 1f);
    }

    private void UpdatePercentText(float progress)
    {
        if (percentText == null) return;
        int percent = Mathf.Clamp(Mathf.RoundToInt(progress * 100f), 0, 100);
        if (percent == lastPercent) return;
        lastPercent = percent;
        percentText.text = string.Format(percentFormat.Replace("Loading...", Localization.Tr("Loading...")), percent);
        if (percentShadow != null) percentShadow.text = percentText.text;
    }
}
