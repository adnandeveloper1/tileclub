using UnityEngine;
using UnityEngine.UI;

public class WaterRipple : MonoBehaviour
{
    [Header("Automatic ripples")]
    public Vector2 intervalRange = new Vector2(0.6f, 1.8f);  // do ripples ke beech ka waqt (random)
    public Vector2Int ringsRange = new Vector2Int(2, 3);     // ek ripple mein kitne ring
    public float ringDelay = 0.2f;
    public Vector2 sizeMulRange = new Vector2(0.5f, 1.1f);   // har ripple ka random size

    [Header("Kabhi kabhi ek saath 2 ripples")]
    [Range(0f, 1f)] public float doubleChance = 0.2f;

    [Header("Look")]
    public Color ringColor = new Color(0.85f, 0.96f, 1f, 1f);
    public float maxAlpha = 0.75f;
    public float startSize = 30f;      // pixels
    public float endSize = 380f;
    public float flatten = 0.4f;       // 1 = gol, chhota = chapta (paani ki satah jaisa)
    public float duration = 1.8f;
    [Range(0.2f, 1f)] public float farScale = 0.45f;   // upar (door) ke ripple chhote

    [Header("Pool")]
    public int poolSize = 30;

    class Ring
    {
        public RectTransform rt;
        public Image img;
        public bool active;
        public float age, scale;
    }

    Ring[] pool;
    Sprite sprite;
    Texture2D tex;
    RectTransform area;
    float timer, nextTime;

    void Awake()
    {
        area = (RectTransform)transform;
        sprite = MakeRingSprite();

        pool = new Ring[poolSize];
        for (int i = 0; i < poolSize; i++)
        {
            var go = new GameObject("Ring", typeof(RectTransform));
            go.transform.SetParent(transform, false);

            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);

            var img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.raycastTarget = false;
            img.color = new Color(ringColor.r, ringColor.g, ringColor.b, 0f);
            go.SetActive(false);

            pool[i] = new Ring { rt = rt, img = img };
        }

        nextTime = Random.Range(0.2f, 0.8f);   // pehla ripple jaldi aaye
    }

    void OnDestroy()
    {
        if (tex) Destroy(tex);
        if (sprite) Destroy(sprite);
    }

    Sprite MakeRingSprite()
    {
        int s = 256;
        tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;

        var px = new Color32[s * s];
        float c = (s - 1) * 0.5f;

        for (int y = 0; y < s; y++)
        {
            for (int x = 0; x < s; x++)
            {
                float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c)) / c;

                float ring1 = Mathf.Exp(-Mathf.Pow((d - 0.85f) / 0.06f, 2f));          // mota bahar ka ring
                float ring2 = Mathf.Exp(-Mathf.Pow((d - 0.65f) / 0.035f, 2f)) * 0.45f; // patla andar ka ring
                float edge = 1f - Mathf.SmoothStep(0.94f, 1f, d);

                float a = Mathf.Clamp01(ring1 + ring2) * edge;
                px[y * s + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
        }

        tex.SetPixels32(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f);
    }

    Ring GetFree()
    {
        foreach (var r in pool) if (!r.active) return r;
        return null;
    }

    void Emit(Vector2 localPos, int rings, float sizeMul)
    {
        // 0 = upar (door), 1 = neeche (paas)
        float t = Mathf.InverseLerp(area.rect.yMax, area.rect.yMin, localPos.y);
        float persp = Mathf.Lerp(farScale, 1f, t);

        for (int i = 0; i < rings; i++)
        {
            var r = GetFree();
            if (r == null) return;

            r.active = true;
            r.age = -i * ringDelay;          // minus = thora intezar
            r.scale = persp * sizeMul;
            r.rt.localPosition = localPos;
            r.img.color = new Color(ringColor.r, ringColor.g, ringColor.b, 0f);
            r.rt.gameObject.SetActive(true);
        }
    }

    void SpawnRandom()
    {
        Rect r = area.rect;
        Vector2 pos = new Vector2(Random.Range(r.xMin, r.xMax), Random.Range(r.yMin, r.yMax));
        Emit(pos, Random.Range(ringsRange.x, ringsRange.y + 1),
             Random.Range(sizeMulRange.x, sizeMulRange.y));
    }

    void Update()
    {
        timer += Time.deltaTime;
        if (timer >= nextTime)
        {
            timer = 0f;
            nextTime = Random.Range(intervalRange.x, intervalRange.y);

            SpawnRandom();
            if (Random.value < doubleChance) SpawnRandom();
        }

        foreach (var r in pool)
        {
            if (!r.active) continue;

            r.age += Time.deltaTime;
            if (r.age < 0f) continue;

            float k = r.age / duration;
            if (k >= 1f)
            {
                r.active = false;
                r.rt.gameObject.SetActive(false);
                continue;
            }

            float e = 1f - (1f - k) * (1f - k);                  // shuru mein tez, phir ahista
            float s = Mathf.Lerp(startSize, endSize, e) * r.scale;
            r.rt.sizeDelta = new Vector2(s, s * flatten);

            float a = Mathf.Clamp01(k / 0.08f) * Mathf.Pow(1f - k, 1.5f);
            r.img.color = new Color(ringColor.r, ringColor.g, ringColor.b, a * maxAlpha);
        }
    }
}