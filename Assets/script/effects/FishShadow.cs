using UnityEngine;
using UnityEngine.UI;

public class FishShadow : MonoBehaviour
{
    [Header("Fish")]
    public int count = 3;
    public Vector2 lengthRange = new Vector2(110f, 190f);   // pixels
    public float heightRatio = 0.32f;                       // jism ki motai (length ka hissa)
    public Vector2 speedRange = new Vector2(22f, 40f);      // pixels/sec (ahista)
    public Vector2 respawnDelay = new Vector2(1.5f, 6f);    // guzarne ke baad intezar

    [Header("Look")]
    public Color shadowColor = new Color(0.02f, 0.12f, 0.2f, 1f);   // gehra neela-hara
    [Range(0f, 1f)] public float maxAlpha = 0.4f;
    [Range(0.2f, 1f)] public float farScale = 0.55f;        // upar (door) ki machhli chhoti
    [Range(0.05f, 0.4f)] public float edgeFade = 0.15f;     // kinaron par ghayab/zaahir hona

    [Header("Swim motion")]
    public float wanderPixels = 18f;                        // upar neeche lehrana
    public Vector2 wanderSpeedRange = new Vector2(0.25f, 0.5f);
    public float tailAngle = 22f;                           // dum kitni hile (degrees)
    public float tailSpeed = 3.2f;
    public float bodyWobble = 3f;                           // jism ka halka mur'na (degrees)

    class Fish
    {
        public RectTransform root, tail;
        public Image bodyImg, tailImg;
        public bool active;
        public float wait, age, life, speed;
        public float startX, endX, baseY, dir;
        public float len, wanderAmp, wanderFreq, wanderPhase, tailPhase, wobblePhase;
    }

    Fish[] fish;
    Texture2D bodyTex, tailTex;
    Sprite bodySprite, tailSprite;
    RectTransform area;

    static float S(float e0, float e1, float x)
    {
        return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(e0, e1, x));
    }

    void Awake()
    {
        area = (RectTransform)transform;
        BuildSprites();

        fish = new Fish[count];
        for (int i = 0; i < count; i++)
        {
            var root = new GameObject("Fish", typeof(RectTransform));
            root.transform.SetParent(transform, false);
            var rt = root.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);

            var bodyImg = root.AddComponent<Image>();
            bodyImg.sprite = bodySprite;
            bodyImg.raycastTarget = false;

            var tailGo = new GameObject("Tail", typeof(RectTransform));
            tailGo.transform.SetParent(root.transform, false);
            var trt = tailGo.GetComponent<RectTransform>();
            trt.anchorMin = trt.anchorMax = new Vector2(0.5f, 0.5f);
            trt.pivot = new Vector2(1f, 0.5f);   // dum jism se jahan judti hai wahin se hilti hai

            var tailImg = tailGo.AddComponent<Image>();
            tailImg.sprite = tailSprite;
            tailImg.raycastTarget = false;

            root.SetActive(false);

            fish[i] = new Fish
            {
                root = rt, tail = trt, bodyImg = bodyImg, tailImg = tailImg,
                wait = Random.Range(0f, respawnDelay.y + i * 2f)    // sab ek saath na aayein
            };
        }
    }

    void OnDestroy()
    {
        if (bodyTex) Destroy(bodyTex);
        if (tailTex) Destroy(tailTex);
        if (bodySprite) Destroy(bodySprite);
        if (tailSprite) Destroy(tailSprite);
    }

    // ---------- Procedural fish textures ----------
    void BuildSprites()
    {
        // Jism: right ki taraf munh, left mein patli dum ki jagah
        int w = 128, h = 48;
        bodyTex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        bodyTex.wrapMode = TextureWrapMode.Clamp;
        bodyTex.filterMode = FilterMode.Bilinear;
        var px = new Color32[w * h];

        for (int y = 0; y < h; y++)
        {
            float ny = ((y + 0.5f) / h - 0.5f) * 2f;     // -1..1
            for (int x = 0; x < w; x++)
            {
                float nx = (x + 0.5f) / w;
                float hh;
                if (nx < 0.62f)
                {
                    float t = nx / 0.62f;
                    hh = Mathf.Lerp(0.18f, 1f, Mathf.SmoothStep(0f, 1f, t));
                }
                else
                {
                    float t = (nx - 0.62f) / 0.38f;
                    hh = Mathf.Sqrt(Mathf.Max(0f, 1f - t * t));
                }

                float d = Mathf.Abs(ny) - hh;
                float a = 1f - S(-0.14f, 0.14f, d);
                a *= S(0f, 0.04f, nx);
                a *= 0.75f + 0.25f * (1f - Mathf.Abs(ny));       // beech zyada gehra

                px[y * w + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(a) * 255f));
            }
        }
        bodyTex.SetPixels32(px);
        bodyTex.Apply();
        bodySprite = Sprite.Create(bodyTex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);

        // Dum: left ki taraf phaili hui aur beech se kati (fork)
        int tw = 48, th = 48;
        tailTex = new Texture2D(tw, th, TextureFormat.RGBA32, false);
        tailTex.wrapMode = TextureWrapMode.Clamp;
        tailTex.filterMode = FilterMode.Bilinear;
        var tp = new Color32[tw * th];

        for (int y = 0; y < th; y++)
        {
            float ny = ((y + 0.5f) / th - 0.5f) * 2f;
            for (int x = 0; x < tw; x++)
            {
                float nx = (x + 0.5f) / tw;                  // 0 = dum ka sira, 1 = jism se judta hissa
                float hh = Mathf.Lerp(1f, 0.2f, nx);
                float main = 1f - S(-0.14f, 0.14f, Mathf.Abs(ny) - hh);

                float notch = Mathf.Max(0f, 0.45f - nx) * 1.2f;
                float cut = Mathf.Lerp(1f, S(-0.1f, 0.1f, Mathf.Abs(ny) - notch),
                                       Mathf.Clamp01(notch * 8f));

                float a = main * cut * S(0f, 0.08f, nx + 0.04f);
                tp[y * tw + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(a) * 255f));
            }
        }
        tailTex.SetPixels32(tp);
        tailTex.Apply();
        tailSprite = Sprite.Create(tailTex, new Rect(0, 0, tw, th), new Vector2(1f, 0.5f), 100f);
    }

    // ---------- Spawn ----------
    void Spawn(Fish f)
    {
        Rect r = area.rect;

        f.len = Random.Range(lengthRange.x, lengthRange.y);
        f.dir = Random.value < 0.5f ? 1f : -1f;
        f.speed = Random.Range(speedRange.x, speedRange.y);

        float margin = f.len * 1.2f;
        f.startX = f.dir > 0f ? r.xMin - margin : r.xMax + margin;
        f.endX   = f.dir > 0f ? r.xMax + margin : r.xMin - margin;
        f.baseY = Random.Range(r.yMin + r.height * 0.1f, r.yMax - r.height * 0.1f);

        f.life = Mathf.Abs(f.endX - f.startX) / f.speed;
        f.age = 0f;
        f.wanderAmp = Random.Range(wanderPixels * 0.5f, wanderPixels);
        f.wanderFreq = Random.Range(wanderSpeedRange.x, wanderSpeedRange.y);
        f.wanderPhase = Random.value * 6.28f;
        f.tailPhase = Random.value * 6.28f;
        f.wobblePhase = Random.value * 6.28f;

        float hgt = f.len * heightRatio;
        f.root.sizeDelta = new Vector2(f.len, hgt);
        f.tail.sizeDelta = new Vector2(f.len * 0.38f, hgt * 1.15f);
        f.tail.anchoredPosition = new Vector2(-f.len * 0.48f, 0f);

        f.active = true;
        f.root.gameObject.SetActive(true);
    }

    // ---------- Update ----------
    void Update()
    {
        Rect r = area.rect;

        foreach (var f in fish)
        {
            if (!f.active)
            {
                f.wait -= Time.deltaTime;
                if (f.wait <= 0f) Spawn(f);
                continue;
            }

            f.age += Time.deltaTime;
            float p = f.age / f.life;
            if (p >= 1f)
            {
                f.active = false;
                f.root.gameObject.SetActive(false);
                f.wait = Random.Range(respawnDelay.x, respawnDelay.y);
                continue;
            }

            // Position: aage barhna + halka upar neeche lehrana
            float x = Mathf.Lerp(f.startX, f.endX, p);
            float wp = f.age * f.wanderFreq + f.wanderPhase;
            float y = f.baseY + Mathf.Sin(wp) * f.wanderAmp;
            f.root.localPosition = new Vector3(x, y, 0f);

            // Rukh: jis taraf tair rahi hai usi taraf jism thora jhukta hai
            float vy = Mathf.Cos(wp) * f.wanderAmp * f.wanderFreq;
            float angle = Mathf.Atan2(vy * f.dir, f.speed) * Mathf.Rad2Deg
                        + Mathf.Sin(f.age * tailSpeed * 0.5f + f.wobblePhase) * bodyWobble;

            // Door (upar) ki machhli chhoti, paas (neeche) ki badi
            float depth = Mathf.InverseLerp(r.yMax, r.yMin, y);
            float sc = Mathf.Lerp(farScale, 1f, depth);

            f.root.localRotation = Quaternion.Euler(0f, 0f, angle);
            f.root.localScale = new Vector3(f.dir * sc, sc, 1f);

            // Dum hilana
            f.tail.localRotation = Quaternion.Euler(0f, 0f,
                Mathf.Sin(f.age * tailSpeed + f.tailPhase) * tailAngle);

            // Kinaron par naram aana jana
            float fade = S(0f, edgeFade, p) * S(0f, edgeFade, 1f - p);
            Color c = new Color(shadowColor.r, shadowColor.g, shadowColor.b, fade * maxAlpha);
            f.bodyImg.color = c;
            f.tailImg.color = c;
        }
    }
}