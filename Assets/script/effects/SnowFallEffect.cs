using UnityEngine;
using UnityEngine.UI;

public class SnowFallEffect : MonoBehaviour
{
    [Header("Snow")]
    public int count = 100;
    public Color snowColor = new Color(0.93f, 0.97f, 1f, 1f);

    [Header("Size (pixels)")]
    public Vector2 farSize = new Vector2(5f, 9f);
    public Vector2 nearSize = new Vector2(16f, 30f);

    [Header("Fall speed (pixels/sec)")]
    public Vector2 farSpeed = new Vector2(50f, 80f);
    public Vector2 nearSpeed = new Vector2(150f, 230f);

    [Header("Alpha")]
    [Range(0f, 1f)] public float farAlpha = 0.55f;
    [Range(0f, 1f)] public float nearAlpha = 0.85f;
    [Range(0f, 1f)] public float twinkle = 0.25f;     // halka chamakna
    public float twinkleSpeed = 2f;

    [Header("Sway (left right lehrana)")]
    public float swayPixels = 22f;
    public Vector2 swaySpeedRange = new Vector2(0.6f, 1.6f);

    [Header("Wind (hawa ka jhonka)")]
    public float windStrength = 40f;     // pixels/sec
    public float windBias = 0f;          // hamesha ek taraf dhakela (+ right, - left)
    public float windChangeSpeed = 0.12f;

    class Flake
    {
        public RectTransform rt;
        public Image img;
        public float x, y, size, speed, depth;
        public float swayAmp, swaySpeed, phase, baseAlpha;
    }

    Flake[] flakes;
    RectTransform area;
    Texture2D sharpTex, softTex;
    Sprite sharpSprite, softSprite;
    const float Margin = 60f;

    void Awake()
    {
        area = (RectTransform)transform;
        sharpSprite = MakeDot(false, out sharpTex);
        softSprite = MakeDot(true, out softTex);

        flakes = new Flake[count];
        for (int i = 0; i < count; i++)
        {
            var go = new GameObject("Flake", typeof(RectTransform));
            go.transform.SetParent(transform, false);

            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);

            var img = go.AddComponent<Image>();
            img.raycastTarget = false;

            var f = new Flake { rt = rt, img = img };
            ResetFlake(f, true);
            flakes[i] = f;
        }
    }

    void OnDestroy()
    {
        if (sharpTex) Destroy(sharpTex);
        if (softTex) Destroy(softTex);
        if (sharpSprite) Destroy(sharpSprite);
        if (softSprite) Destroy(softSprite);
    }

    Sprite MakeDot(bool soft, out Texture2D tex)
    {
        int s = 64;
        tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;

        var px = new Color32[s * s];
        float c = (s - 1) * 0.5f;
        for (int y = 0; y < s; y++)
        {
            for (int x = 0; x < s; x++)
            {
                float d = Mathf.Clamp01(Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c)) / c);
                float a;
                if (soft)
                    a = Mathf.Pow(1f - d, 2f);                                   // dhundla, naram
                else
                    a = Mathf.Clamp01(Mathf.Exp(-d * d * 5f) * 1.2f)             // roshan beech
                        * (1f - Mathf.SmoothStep(0.6f, 1f, d));

                px[y * s + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
        }
        tex.SetPixels32(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f);
    }

    void ResetFlake(Flake f, bool randomY)
    {
        Rect r = area.rect;

        // Zyada barf door ki ho, kam paas ki
        f.depth = Mathf.Pow(Random.value, 1.5f);

        f.size = Mathf.Lerp(Random.Range(farSize.x, farSize.y),
                            Random.Range(nearSize.x, nearSize.y), f.depth);
        f.speed = Mathf.Lerp(Random.Range(farSpeed.x, farSpeed.y),
                             Random.Range(nearSpeed.x, nearSpeed.y), f.depth);

        bool near = f.depth > 0.8f;     // paas wali barf dhundli (focus se bahar)
        f.baseAlpha = Mathf.Lerp(farAlpha, nearAlpha, f.depth) * (near ? 0.8f : 1f);
        f.img.sprite = near ? softSprite : sharpSprite;

        f.swayAmp = Random.Range(swayPixels * 0.4f, swayPixels) * Mathf.Lerp(0.6f, 1.2f, f.depth);
        f.swaySpeed = Random.Range(swaySpeedRange.x, swaySpeedRange.y);
        f.phase = Random.value * 6.28f;

        f.x = Random.Range(r.xMin - Margin, r.xMax + Margin);
        f.y = randomY ? Random.Range(r.yMin, r.yMax) : r.yMax + f.size;

        f.rt.sizeDelta = new Vector2(f.size, f.size);
    }

    void Update()
    {
        Rect r = area.rect;
        float t = Time.time;
        float dt = Time.deltaTime;

        // Hawa: kabhi tez, kabhi halki, kabhi ulti simt
        float wind = windBias +
            (Mathf.PerlinNoise(t * windChangeSpeed, 0.5f) - 0.5f) * 2f * windStrength;

        foreach (var f in flakes)
        {
            f.y -= f.speed * dt;
            f.x += wind * Mathf.Lerp(0.4f, 1f, f.depth) * dt;

            // Left right kinare se bahar jaye to doosri taraf se wapas
            if (f.x > r.xMax + Margin) f.x = r.xMin - Margin;
            else if (f.x < r.xMin - Margin) f.x = r.xMax + Margin;

            if (f.y < r.yMin - f.size)
            {
                ResetFlake(f, false);
                continue;
            }

            float sway = Mathf.Sin(t * f.swaySpeed + f.phase) * f.swayAmp;
            f.rt.localPosition = new Vector3(f.x + sway, f.y, 0f);

            float tw = 1f - twinkle + twinkle * (Mathf.Sin(t * twinkleSpeed + f.phase * 3f) + 1f) * 0.5f;
            f.img.color = new Color(snowColor.r, snowColor.g, snowColor.b, f.baseAlpha * tw);
        }
    }
}