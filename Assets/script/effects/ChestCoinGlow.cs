using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Khuli chest ke coins se nikalti hui glow (sirf glow, koi rays nahi).
/// Poora code se banta hai, koi image/prefab nahi chahiye:
///   1) coins ke dher par ek naram, chamakti sunehri glow (halka pulse)
///   2) coins par chhote chhote glow spots jo jhilmilate hain (jaise coins chamak rahe hon)
///
/// Setup:
/// - Is script ko ek empty GameObject par lagao jo Hierarchy mein chest root ke BAAD (neeche) ho.
/// - Glow Point = chest ke andar coins ke dher ke beech par rakha hua empty RectTransform.
/// - Watch Image = khuli chest wali Image ("opened"). Chest poori khulne ke baad glow khud shuru hogi
///   aur Setup() par reset hone par khud band. Ye khali ho to code se Play() / Stop() call karo.
/// </summary>
public class ChestCoinGlow : MonoBehaviour
{
    [Header("Kahan se nikle")]
    [SerializeField] private RectTransform glowPoint;      // coins ke dher ke beech mein
    [SerializeField] private Image watchImage;             // "opened" image (auto start/stop)
    [SerializeField] private float startDelay = 0.15f;     // chest khulne ke baad itni der baad
    [SerializeField] private bool playOnEnable = false;    // Watch Image ke bina seedha chalana ho to

    [Header("Badi glow (coins ke dher par)")]
    [SerializeField] private Color glowColor = new Color(1f, 0.8f, 0.2f, 1f);
    [SerializeField] private Vector2 glowSize = new Vector2(560f, 320f);
    [SerializeField, Range(0f, 1f)] private float glowAlpha = 0.75f;
    [SerializeField] private float pulseSpeed = 2.5f;

    [Header("Coins par jhilmil (chhote glow spots)")]
    [SerializeField] private bool showSpots = true;
    [SerializeField] private Color spotColor = new Color(1f, 0.93f, 0.55f, 1f);
    [SerializeField] private int spotCount = 10;
    [Tooltip("Coins ke dher ka area (Width x Height) jahan spots bikhrein.")]
    [SerializeField] private Vector2 spotArea = new Vector2(300f, 110f);
    [SerializeField] private Vector2 spotSize = new Vector2(70f, 130f);
    [SerializeField] private float twinkleSpeed = 2.2f;

    [Header("Fade")]
    [SerializeField] private float fadeSpeed = 3f;

    private class Spot
    {
        public Image img;
        public Vector2 offset;   // canvas units
        public float size;
        public float speed;
        public float phase;
    }

    private Canvas canvas;
    private bool playing;
    private bool armed;
    private float openTimer;
    private float intensity;
    private float time;

    private Image glowImg;
    private Sprite glowSprite;
    private Spot[] spots;

    // ---------------- Public ----------------

    public void Play() { playing = true; }
    public void Stop() { playing = false; }

    // ---------------- Unity ----------------

    private void Awake()
    {
        Canvas c = GetComponentInParent<Canvas>();
        canvas = c != null ? c.rootCanvas : null;

        glowSprite = MakeGlowSprite();

        glowImg = CreateImage("coin glow", glowSize);

        spots = new Spot[Mathf.Max(0, spotCount)];
        for (int i = 0; i < spots.Length; i++)
        {
            float size = Random.Range(spotSize.x, spotSize.y);
            spots[i] = new Spot
            {
                img = CreateImage("spot", new Vector2(size, size)),
                offset = new Vector2(Random.Range(-0.5f, 0.5f) * spotArea.x, Random.Range(-0.5f, 0.5f) * spotArea.y),
                size = size,
                speed = Random.Range(0.7f, 1.4f),
                phase = Random.Range(0f, 6.28f)
            };
        }

        Hide();
    }

    private void OnEnable()
    {
        if (playOnEnable) playing = true;
    }

    private void Update()
    {
        float dt = Time.unscaledDeltaTime;
        time += dt;

        // Watch Image se auto start/stop (chest band dekhe, phir poori khule, phir delay)
        if (watchImage != null)
        {
            float a = watchImage.color.a;

            if (a <= 0.05f)
            {
                armed = true;
                openTimer = 0f;
                playing = false;
            }
            else if (armed && !playing && a >= 0.95f)
            {
                openTimer += dt;
                if (openTimer >= startDelay) playing = true;
            }
        }

        intensity = Mathf.MoveTowards(intensity, playing ? 1f : 0f, fadeSpeed * dt);

        if (intensity <= 0.001f || glowPoint == null)
        {
            Hide();
            return;
        }

        Show();
        float s = canvas != null ? canvas.scaleFactor : 1f;
        Vector3 center = glowPoint.position;

        // badi glow
        float pulse = 0.85f + 0.15f * Mathf.Sin(time * pulseSpeed);
        glowImg.rectTransform.position = center;
        glowImg.rectTransform.localScale = Vector3.one * (0.96f + 0.06f * Mathf.Sin(time * pulseSpeed * 0.8f));
        glowImg.color = new Color(glowColor.r, glowColor.g, glowColor.b, glowAlpha * pulse * intensity);

        // chhote jhilmil spots
        if (showSpots)
        {
            foreach (Spot sp in spots)
            {
                float tw = Mathf.Sin(time * twinkleSpeed * sp.speed + sp.phase) * 0.5f + 0.5f;   // 0..1
                tw = tw * tw;                                                                     // kabhi tez, kabhi bujhi
                sp.img.rectTransform.position = center + new Vector3(sp.offset.x, sp.offset.y, 0f) * s;
                sp.img.rectTransform.localScale = Vector3.one * (0.6f + 0.6f * tw);
                sp.img.color = new Color(spotColor.r, spotColor.g, spotColor.b, tw * intensity);
            }
        }
    }

    // ---------------- Helpers ----------------

    private Image CreateImage(string name, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(transform, false);
        var img = go.GetComponent<Image>();
        img.sprite = glowSprite;
        img.raycastTarget = false;
        img.rectTransform.sizeDelta = size;
        return img;
    }

    private void Show() { SetVisible(true); }
    private void Hide() { SetVisible(false); }

    private void SetVisible(bool v)
    {
        if (glowImg != null) glowImg.enabled = v;
        if (spots == null) return;
        foreach (Spot sp in spots) if (sp.img != null) sp.img.enabled = v && showSpots;
    }

    // Naram gol glow texture (beech tez, kinare par fade)
    private Sprite MakeGlowSprite()
    {
        const int size = 128;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        float c = (size - 1) * 0.5f;

        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(c, c)) / c;
                float a = d >= 1f ? 0f : Mathf.Pow(1f - d, 2f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }

        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
    }
}