using UnityEngine;
using UnityEngine.UI;

public class WaterfallFlow : MonoBehaviour
{
    [Header("Water streaks")]
    public int layers = 2;
    public Color waterColor = new Color(0.85f, 0.97f, 1f, 1f);
    [Range(0f, 1f)] public float minAlpha = 0.25f;
    [Range(0f, 1f)] public float maxAlpha = 0.7f;
    public float streakDensity = 10f;    // zyada = zyada patli lakeerein
    public float streakPower = 1.6f;     // zyada = kam lekin tez lakeerein
    public float verticalRepeat = 1.5f;  // zyada = chhoti lakeerein
    public float fallSpeed = 0.55f;      // texture per second
    public float shimmerSpeed = 0.5f;
    public float wobble = 0.015f;        // left right halka lehrana

    [Header("Splash at bottom")]
    public bool splash = true;
    public int splashPool = 16;
    public float splashInterval = 0.12f;
    public Vector2 splashSize = new Vector2(8f, 18f);   // pixels
    public float splashUp = 90f;         // pixels/sec
    public float splashGravity = 260f;
    public float splashSpread = 40f;
    public float splashLife = 0.7f;
    [Range(0f, 1f)] public float splashAlpha = 0.8f;

    [Header("Texture")]
    public int texWidth = 128;
    public int texHeight = 256;

    class Layer
    {
        public RawImage raw;
        public Texture2D tex;
        public float speed, phase, offset;
    }

    class Drop
    {
        public RectTransform rt;
        public Image img;
        public bool active;
        public float age, life, size;
        public Vector2 pos, vel;
    }

    Layer[] list;
    Drop[] drops;
    Sprite dotSprite;
    Texture2D dotTex;
    RectTransform area;
    float splashTimer;

    void Awake()
    {
        area = (RectTransform)transform;

        list = new Layer[layers];
        for (int i = 0; i < layers; i++)
        {
            var go = new GameObject("FallLayer", typeof(RectTransform));
            go.transform.SetParent(transform, false);

            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            var raw = go.AddComponent<RawImage>();
            raw.raycastTarget = false;
            var tex = MakeStreakTexture(i + 1);
            raw.texture = tex;
            raw.color = new Color(waterColor.r, waterColor.g, waterColor.b, 0f);

            list[i] = new Layer
            {
                raw = raw,
                tex = tex,
                speed = fallSpeed * Random.Range(0.8f, 1.3f) * (1f + i * 0.35f),
                phase = Random.value * 50f,
                offset = Random.value
            };
        }

        if (splash) BuildSplash();
    }

    void OnDestroy()
    {
        if (list != null)
            foreach (var l in list) if (l != null && l.tex) Destroy(l.tex);
        if (dotTex) Destroy(dotTex);
        if (dotSprite) Destroy(dotSprite);
    }

    Texture2D MakeStreakTexture(int seed)
    {
        int w = texWidth, h = texHeight;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.wrapModeU = TextureWrapMode.Repeat;
        tex.wrapModeV = TextureWrapMode.Repeat;   // upar neeche seamless
        tex.filterMode = FilterMode.Bilinear;

        var px = new Color32[w * h];
        float ox = seed * 23.7f, oy = seed * 9.1f;

        for (int y = 0; y < h; y++)
        {
            // Gol ghoomte hue noise se texture ke upar neeche kinare mil jate hain
            float ang = (float)y / h * Mathf.PI * 2f;
            float cy = Mathf.Cos(ang);
            float sy = Mathf.Sin(ang);

            for (int x = 0; x < w; x++)
            {
                float nx = (float)x / (w - 1);

                float n = 0f, amp = 0.55f, f = 1f;
                for (int o = 0; o < 3; o++)
                {
                    float sc = 0.45f * f;   // chhota = lambi lakeerein
                    n += Mathf.PerlinNoise(ox + nx * streakDensity * f + cy * sc, oy + sy * sc) * amp;
                    amp *= 0.5f;
                    f *= 1.9f;
                }

                float s = Mathf.Pow(Mathf.Clamp01((n - 0.3f) / 0.55f), streakPower);

                // Dono kinare naram, to waterfall ki chaurai saaf rahe
                float e = Mathf.SmoothStep(0f, 1f, nx / 0.18f)
                        * Mathf.SmoothStep(0f, 1f, (1f - nx) / 0.18f);

                float a = Mathf.Clamp01(s * e * 1.3f);
                px[y * w + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
        }

        tex.SetPixels32(px);
        tex.Apply();
        return tex;
    }

    void BuildSplash()
    {
        int s = 32;
        dotTex = new Texture2D(s, s, TextureFormat.RGBA32, false);
        dotTex.wrapMode = TextureWrapMode.Clamp;
        var px = new Color32[s * s];
        float c = (s - 1) * 0.5f;
        for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float d = Mathf.Clamp01(Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c)) / c);
                float a = Mathf.Pow(1f - d, 2f);
                px[y * s + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
        dotTex.SetPixels32(px);
        dotTex.Apply();
        dotSprite = Sprite.Create(dotTex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f);

        drops = new Drop[splashPool];
        for (int i = 0; i < splashPool; i++)
        {
            var go = new GameObject("Splash", typeof(RectTransform));
            go.transform.SetParent(transform, false);

            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);

            var img = go.AddComponent<Image>();
            img.sprite = dotSprite;
            img.raycastTarget = false;
            img.color = new Color(waterColor.r, waterColor.g, waterColor.b, 0f);
            go.SetActive(false);

            drops[i] = new Drop { rt = rt, img = img };
        }
    }

    void SpawnDrop()
    {
        foreach (var d in drops)
        {
            if (d.active) continue;

            Rect r = area.rect;
            d.active = true;
            d.age = 0f;
            d.life = splashLife * Random.Range(0.7f, 1.2f);
            d.size = Random.Range(splashSize.x, splashSize.y);
            d.pos = new Vector2(Random.Range(r.xMin + r.width * 0.1f, r.xMax - r.width * 0.1f), r.yMin);
            d.vel = new Vector2(Random.Range(-splashSpread, splashSpread),
                                splashUp * Random.Range(0.6f, 1.2f));

            d.rt.sizeDelta = new Vector2(d.size, d.size);
            d.rt.localPosition = d.pos;
            d.img.color = new Color(waterColor.r, waterColor.g, waterColor.b, 0f);
            d.rt.gameObject.SetActive(true);
            return;
        }
    }

    void Update()
    {
        float t = Time.time;

        // Girta paani
        foreach (var l in list)
        {
            l.offset = Mathf.Repeat(l.offset + l.speed * Time.deltaTime, 1f);
            float x = Mathf.Sin(t * 0.7f + l.phase) * wobble;
            l.raw.uvRect = new Rect(x, l.offset, 1f, verticalRepeat);

            float p = Mathf.PerlinNoise(t * shimmerSpeed + l.phase, l.phase);
            float a = Mathf.Lerp(minAlpha, maxAlpha, Mathf.SmoothStep(0f, 1f, p));
            l.raw.color = new Color(waterColor.r, waterColor.g, waterColor.b, a);
        }

        // Neeche splash
        if (!splash) return;

        splashTimer += Time.deltaTime;
        if (splashTimer >= splashInterval)
        {
            splashTimer = 0f;
            SpawnDrop();
        }

        foreach (var d in drops)
        {
            if (!d.active) continue;

            d.age += Time.deltaTime;
            float k = d.age / d.life;
            if (k >= 1f)
            {
                d.active = false;
                d.rt.gameObject.SetActive(false);
                continue;
            }

            d.vel.y -= splashGravity * Time.deltaTime;
            d.pos += d.vel * Time.deltaTime;
            d.rt.localPosition = d.pos;

            float s = Mathf.Lerp(1f, 0.4f, k);
            d.rt.localScale = new Vector3(s, s, 1f);

            float a = Mathf.Clamp01(k / 0.1f) * (1f - k);
            d.img.color = new Color(waterColor.r, waterColor.g, waterColor.b, a * splashAlpha);
        }
    }
}