using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Home scene mein Hint / Undo chest ke upar:
/// - Kitne Hint / Undo bache hain (count), hamesha dikhta hai aur game khelne ke baad khud update hota hai.
/// - Refill ka countdown (jaise 23:59), sirf tab dikhta hai jab timer chal raha ho (sirf us booster ka jo 0 ho chuka ho).
/// - Stars hamesha dikhte hain (pehle timer ke saath chhup jaate the).
///
/// Setup:
/// - Is script ko "refill hint" / "refill undo" object par lagao.
/// - Timer Text = andar wala TMP text (timer).
/// - Booster = Hint ya Undo (Auto rakho to object ke naam se khud pehchan leta hai).
/// - Count Text = khali chhod do to script timer text ki copy bana kar chest ke upar-right count dikhati hai.
///   Apna khud ka TMP text banana ho to yahan laga do.
/// </summary>
public class BoosterTimerDisplay : MonoBehaviour
{
    public enum BoosterType { Auto, Hint, Undo }

    [SerializeField] private TMP_Text timerText;
    [Tooltip("Off = timer peeche chalta rahega lekin screen par nahi dikhega (naya Home UI). Count laal circle mein dikhta hai.")]
    [SerializeField] private bool showTimer = false;
    [Tooltip("Timer nahi chal raha to ye object chhup jata hai. Khali chhodo to sirf Timer Text chhupega (stars nahi).")]
    [SerializeField] private GameObject container;
    [Tooltip("Text ke aage kuch likhna ho, jaise 'Refill in '. Khali chhod sakti ho.")]
    [SerializeField] private string prefix = "";

    [Header("Count (kitne bache hain)")]
    [SerializeField] private BoosterType booster = BoosterType.Auto;
    [Tooltip("Khali chhodo to timer text ki copy se khud ban jayega.")]
    [SerializeField] private TMP_Text countText;
    [SerializeField] private Vector2 autoCountPosition = new Vector2(66f, 62f);
    [SerializeField] private float autoCountBadgeSize = 70f;
    [SerializeField] private float autoCountFontSize = 50f;
    [SerializeField] private Color autoBadgeColor = new Color32(226, 45, 60, 255);

    private static Sprite circleSprite;

    private bool shown = true;
    private int lastCount = -1;

    private void Awake()
    {
        if (booster == BoosterType.Auto)
            booster = gameObject.name.ToLowerInvariant().Contains("undo") ? BoosterType.Undo : BoosterType.Hint;

        if (countText == null && timerText != null)
            CreateCountText();
    }

    private void Update()
    {
        GameManager gm = GameManager.Instance;

        UpdateCount(gm);

        // Har chest sirf apna timer dikhata hai (Hint ka alag, Undo ka alag)
        bool isUndo = booster == BoosterType.Undo;
        bool running = gm != null && (isUndo ? gm.IsUndoRefillRunning : gm.IsHintRefillRunning);
        if (!showTimer) running = false; // timer hidden: GameManager mein chalta rahta hai, sirf dikhta nahi

        if (shown != running)
        {
            shown = running;
            SetVisible(running);
        }

        if (!running || timerText == null) return;

        int total = Mathf.CeilToInt(isUndo ? gm.UndoRefillRemainingSeconds : gm.HintRefillRemainingSeconds);
        int minutes = total / 60;
        int seconds = total % 60;
        timerText.text = prefix + minutes.ToString("00") + ":" + seconds.ToString("00");
    }

    private void UpdateCount(GameManager gm)
    {
        if (countText == null || gm == null) return;

        int count = booster == BoosterType.Undo ? gm.UndosLeft : gm.HintsLeft;
        if (count == lastCount) return;

        lastCount = count;
        countText.text = count.ToString();
    }

    // Is script ka apna object band nahi karte, warna Update ruk jata aur timer dobara dikhta hi nahi.
    // Stars aur count kabhi nahi chhupte, sirf timer.
    private void SetVisible(bool visible)
    {
        if (container != null && container != gameObject)
        {
            container.SetActive(visible);
            return;
        }

        if (timerText != null && timerText.gameObject != gameObject)
            timerText.gameObject.SetActive(visible);
    }

    private void CreateCountText()
    {
        // Laal gol badge (jaise mobile games mein notification count)
        GameObject badge = new GameObject("booster count badge (auto)", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        badge.layer = gameObject.layer;
        RectTransform brt = (RectTransform)badge.transform;
        brt.SetParent(transform, false);
        brt.anchorMin = brt.anchorMax = new Vector2(0.5f, 0.5f);
        brt.pivot = new Vector2(0.5f, 0.5f);
        brt.anchoredPosition = autoCountPosition;
        brt.sizeDelta = new Vector2(autoCountBadgeSize, autoCountBadgeSize);

        Image img = badge.GetComponent<Image>();
        img.sprite = GetCircleSprite();
        img.color = autoBadgeColor;
        img.raycastTarget = false;

        // Number: timer text ki copy (same font)
        GameObject go = Instantiate(timerText.gameObject, brt);
        go.name = "count";
        go.SetActive(true);

        RectTransform rt = (RectTransform)go.transform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        rt.localScale = Vector3.one;

        countText = go.GetComponent<TMP_Text>();
        countText.enableAutoSizing = false;
        countText.fontSize = autoCountFontSize;
        countText.alignment = TextAlignmentOptions.Center;
        countText.fontStyle = FontStyles.Bold;
        countText.color = Color.white;
        countText.enableWordWrapping = false;
        countText.margin = Vector4.zero;
        countText.raycastTarget = false;
    }

    private static Sprite GetCircleSprite()
    {
        if (circleSprite != null) return circleSprite;

        const int size = 128;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        float r = size * 0.5f;
        Color32[] px = new Color32[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = x + 0.5f - r, dy = y + 0.5f - r;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                // Gol, smooth kinare (rang Image ke color se aata hai)
                float a = Mathf.Clamp01(r - d);
                px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255));
            }
        }
        tex.SetPixels32(px);
        tex.Apply();
        circleSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        return circleSprite;
    }
}
