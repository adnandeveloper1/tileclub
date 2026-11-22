using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Khuli chest ke munh se roshni nikalne ka effect (alag script, ChestRewardScreen se independent).
/// Poora code se banta hai, koi image/prefab nahi chahiye:
///   1) munh par chamakti peeli glow + tez beech ki chamak
///   2) chhoti chhoti kirnein (sirf upar ki taraf, kam lambai)
///   3) upar uthte hue chamakdar zarre (sparkles)
///
/// Setup:
/// - Is script ko ek empty GameObject par lagao jo Hierarchy mein chest root ke BAAD (neeche) ho,
///   taake effect chest ke upar dikhe. Coins ke neeche rahe to behtar hai.
/// - Emit Point = chest ke khule munh par rakha hua empty RectTransform (coin spawn point bhi chalega).
/// - Watch Image = khuli chest wali Image ("opened"). Jaise hi ye dikhne lage, effect khud shuru ho jayega,
///   aur jab wo wapas chhup jaye (Setup() par) effect khud band. ChestRewardScreen mein kuch badalna nahi.
///   Agar Watch Image khali ho to code se Play() / Stop() call karo.
/// </summary>
public class ChestLightEmitter : MonoBehaviour
{
    [Header("Kahan se nikle")]
    [SerializeField] private RectTransform emitPoint;       // chest ke khule munh par
    [SerializeField] private Image watchImage;              // "opened" image (optional, auto start/stop)
    [SerializeField] private bool playOnEnable = false;     // Watch Image ke bina seedha chalana ho to (isko tick mat rakho warna foran shuru hoga)
    [Tooltip("Chest poori khulne ke itne second baad roshni shuru ho.")]
    [SerializeField] private float startDelay = 0.15f;

    [Header("Rang")]
    [SerializeField] private Color glowColor = new Color(1f, 0.75f, 0.15f, 1f);
    [SerializeField] private Color coreColor = new Color(1f, 0.95f, 0.65f, 1f);
    [SerializeField] private Color rayColor = new Color(1f, 0.88f, 0.4f, 1f);
    [SerializeField] private Color sparkleColor = new Color(1f, 0.92f, 0.55f, 1f);

    [Header("Glow (munh par)")]
    [SerializeField] private Vector2 glowSize = new Vector2(520f, 260f);
    [SerializeField] private Vector2 coreSize = new Vector2(260f, 120f);
    [SerializeField, Range(0f, 1f)] private float glowAlpha = 0.8f;

    [Header("Kirnein (kam lambai)")]
    [SerializeField] private bool showRays = true;
    [Tooltip("Kirnon ki lambai (canvas units). Chhota number = chhoti kirnein.")]
    [SerializeField] private float rayLength = 240f;
    [SerializeField] private int rayCount = 14;
    [SerializeField, Range(0f, 1f)] private float rayAlpha = 0.7f;
    [SerializeField] private float rayShimmerSpeed = 3f;

    [Header("Sparkles (uthte zarre)")]
    [SerializeField] private bool showSparkles = true;
    [SerializeField] private float sparklesPerSecond = 22f;
    [SerializeField] private int maxSparkles = 40;
    [SerializeField] private float openingWidth = 260f;      // munh ki chaurai, jahan se zarre nikalen
    [SerializeField] private Vector2 sparkleSize = new Vector2(16f, 38f);
    [SerializeField] private Vector2 sparkleRiseSpeed = new Vector2(110f, 280f);
    [SerializeField] private Vector2 sparkleLife = new Vector2(0.8f, 1.6f);

    [Header("Fade")]
    [SerializeField] private float fadeSpeed = 3f;

    private class Sparkle
    {
        public RectTransform rt;
        public Image img;
        public Vector3 pos;
        public Vector2 vel;
        public float age, life, size, spin, phase;
    }

    private Canvas canvas;
    private bool playing;
    private float intensity;
    private float spawnAcc;
    private float time;
    private bool armed;        // chest band dekh li gayi, ab khulne ka intezar
    private float openTimer;

    private Image glowImg, coreImg, rayA, rayB;
    private Sprite glowSprite, raySprite, sparkleSprite;
    private readonly List<Sparkle> sparkles = new List<Sparkle>();

    // ---------------- Public ----------------

    public void Play() { playing = true; }
    public void Stop() { playing = false; }

    // ---------------- Unity ----------------

    private void Awake()
    {
        canvas = GetComponentInParent<Canvas>() != null ? GetComponentInParent<Canvas>().rootCanvas : null;

        glowSprite = MakeGlowSprite();
        raySprite = MakeRaySprite();
        sparkleSprite = MakeSparkleSprite();

        glowImg = CreateImage("glow", glowSprite, glowSize);
        coreImg = CreateImage("core", glowSprite, coreSize);
        rayA = CreateImage("rays A", raySprite, new Vector2(rayLength * 2f, rayLength * 2f));
        rayB = CreateImage("rays B", raySprite, new Vector2(rayLength * 2f, rayLength * 2f));

        ApplyVisuals(0f);
    }

    private void OnEnable()
    {
        if (playOnEnable) playing = true;
    }

    private void Update()
    {
        float dt = Time.unscaledDeltaTime;
        time += dt;

        // Watch Image se auto start/stop
        if (watchImage != null)
        {
            float a = watchImage.color.a;

            if (a <= 0.05f)
            {
                // chest band hai: effect band, aur khulne ka intezar shuru
                armed = true;
                openTimer = 0f;
                playing = false;
            }
            else if (armed && !playing && a >= 0.95f)
            {
                // chest poori khul gayi: thodi der baad roshni shuru
                openTimer += dt;
                if (openTimer >= startDelay) playing = true;
            }
        }

        intensity = Mathf.MoveTowards(intensity, playing ? 1f : 0f, fadeSpeed * dt);

        if (emitPoint != null)
        {
            ApplyVisuals(intensity);

            if (showSparkles && playing && intensity > 0.3f)
            {
                spawnAcc += sparklesPerSecond * dt;
                while (spawnAcc >= 1f && sparkles.Count < maxSparkles)
                {
                    spawnAcc -= 1f;
                    SpawnSparkle();
                }
                if (spawnAcc > 1f) spawnAcc = 0f;
            }
        }

        UpdateSparkles(dt);
    }

    private void OnDestroy()
    {
        foreach (var s in sparkles)
            if (s.rt != null) Destroy(s.rt.gameObject);
        sparkles.Clear();
    }

    // ---------------- Visuals ----------------

    private void ApplyVisuals(float k)
    {
        bool on = k > 0.001f && emitPoint != null;
        glowImg.enabled = on;
        coreImg.enabled = on;
        rayA.enabled = on && showRays;
        rayB.enabled = on && showRays;
        if (!on) return;

        Vector3 p = emitPoint.position;

        // glow + core: halka pulse
        float pulse = 0.88f + 0.12f * Mathf.Sin(time * 3.2f);
        Place(glowImg, p, Vector3.one * (0.96f + 0.06f * Mathf.Sin(time * 2.6f)), 0f);
        Place(coreImg, p, Vector3.one * (0.95f + 0.08f * Mathf.Sin(time * 4.1f + 1f)), 0f);
        SetColor(glowImg, glowColor, glowAlpha * pulse * k);
        SetColor(coreImg, coreColor, Mathf.Clamp01(glowAlpha + 0.15f) * pulse * k);

        // kirnein: do layers, thode alag angle/alpha par, taake jhilmil lage
        if (showRays)
        {
            float sA = 0.5f + 0.5f * Mathf.Sin(time * rayShimmerSpeed);
            float sB = 0.5f + 0.5f * Mathf.Sin(time * rayShimmerSpeed + 2.1f);
            Place(rayA, p, Vector3.one * (0.9f + 0.12f * sA), Mathf.Sin(time * 0.9f) * 5f);
            Place(rayB, p, Vector3.one * (0.85f + 0.15f * sB), 180f / rayCount + Mathf.Sin(time * 1.3f + 1f) * 5f);
            SetColor(rayA, rayColor, rayAlpha * (0.45f + 0.55f * sA) * k);
            SetColor(rayB, rayColor, rayAlpha * (0.45f + 0.55f * sB) * k);
        }
    }

    private void Place(Image img, Vector3 worldPos, Vector3 scale, float zRot)
    {
        RectTransform rt = img.rectTransform;
        rt.position = worldPos;
        rt.localScale = scale;
        rt.localRotation = Quaternion.Euler(0f, 0f, zRot);
    }

    private void SetColor(Image img, Color c, float a)
    {
        img.color = new Color(c.r, c.g, c.b, Mathf.Clamp01(a));
    }

    private Image CreateImage(string name, Sprite sprite, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(transform, false);
        var img = go.GetComponent<Image>();
        img.sprite = sprite;
        img.raycastTarget = false;
        img.rectTransform.sizeDelta = size;
        return img;
    }

    // ---------------- Sparkles ----------------

    private void SpawnSparkle()
    {
        float s = canvas != null ? canvas.scaleFactor : 1f;

        var go = new GameObject("sparkle", typeof(RectTransform), typeof(Image));
        go.transform.SetParent(transform, false);
        var img = go.GetComponent<Image>();
        img.sprite = sparkleSprite;
        img.raycastTarget = false;

        float size = Random.Range(sparkleSize.x, sparkleSize.y);
        img.rectTransform.sizeDelta = new Vector2(size, size);

        var sp = new Sparkle
        {
            rt = img.rectTransform,
            img = img,
            pos = emitPoint.position + new Vector3(Random.Range(-0.5f, 0.5f) * openingWidth * s, Random.Range(-10f, 10f) * s, 0f),
            vel = new Vector2(Random.Range(-40f, 40f), Random.Range(sparkleRiseSpeed.x, sparkleRiseSpeed.y)) * s,
            life = Random.Range(sparkleLife.x, sparkleLife.y),
            size = size,
            spin = Random.Range(-90f, 90f),
            phase = Random.Range(0f, 6.28f)
        };
        sp.rt.position = sp.pos;
        sparkles.Add(sp);
    }

    private void UpdateSparkles(float dt)
    {
        float s = canvas != null ? canvas.scaleFactor : 1f;

        for (int i = sparkles.Count - 1; i >= 0; i--)
        {
            Sparkle sp = sparkles[i];
            sp.age += dt;
            float p = sp.age / sp.life;

            if (p >= 1f || sp.rt == null)
            {
                if (sp.rt != null) Destroy(sp.rt.gameObject);
                sparkles.RemoveAt(i);
                continue;
            }

            sp.vel.x += Mathf.Sin(time * 3f + sp.phase) * 60f * s * dt;   // halka lehrata hua
            sp.pos += (Vector3)(sp.vel * dt);
            sp.rt.position = sp.pos;
            sp.rt.localRotation = Quaternion.Euler(0f, 0f, sp.spin * sp.age);

            float fade = Mathf.Sin(p * Mathf.PI);                           // fade in phir fade out
            float twinkle = 0.7f + 0.3f * Mathf.Sin(time * 14f + sp.phase); // jhilmil
            sp.rt.localScale = Vector3.one * Mathf.Lerp(1f, 0.4f, p);
            sp.img.color = new Color(sparkleColor.r, sparkleColor.g, sparkleColor.b, fade * twinkle);
        }
    }

    // ---------------- Textures (code se) ----------------

    private Sprite MakeGlowSprite()
    {
        const int size = 128;
        var tex = NewTex(size);
        float c = (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(c, c)) / c;
                float a = d >= 1f ? 0f : Mathf.Pow(1f - d, 2f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        return Finish(tex, size);
    }

    // Sirf upar ki taraf phailti hui chhoti kirnein
    private Sprite MakeRaySprite()
    {
        const int size = 256;
        var tex = NewTex(size);
        float c = (size - 1) * 0.5f;
        int rays = Mathf.Max(3, rayCount);

        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = (x - c) / c;
                float dy = (y - c) / c;
                float d = Mathf.Sqrt(dx * dx + dy * dy);

                float a = 0f;
                if (d < 1f)
                {
                    float angle = Mathf.Atan2(dy, dx);                                  // -pi..pi
                    float wave = Mathf.Pow(Mathf.Cos(angle * rays) * 0.5f + 0.5f, 4f); // patli kirnein
                    float fall = Mathf.Pow(1f - d, 1.3f);                               // jaldi fade (chhoti lagen)
                    float up = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((dy + 0.05f) / 0.25f)); // neeche ki taraf nahi
                    a = wave * fall * up;
                }
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        return Finish(tex, size);
    }

    // Chhota 4-point sitara
    private Sprite MakeSparkleSprite()
    {
        const int size = 64;
        var tex = NewTex(size);
        float c = (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = Mathf.Abs((x - c) / c);
                float dy = Mathf.Abs((y - c) / c);
                float star = Mathf.Clamp01(1f - (Mathf.Sqrt(dx) + Mathf.Sqrt(dy)));    // 4 nok wala shape
                float dot = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy) * 2.2f);   // beech ka dot
                float a = Mathf.Clamp01(Mathf.Pow(star, 1.3f) * 1.4f + dot * dot);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        return Finish(tex, size);
    }

    private Texture2D NewTex(int size)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        return tex;
    }

    private Sprite Finish(Texture2D tex, int size)
    {
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
    }
}