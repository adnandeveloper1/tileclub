using UnityEngine;
using UnityEngine.UI;

public class FogEffect : MonoBehaviour
{
    [Header("Layers")]
    public int layers = 3;

    [Header("Look")]
    public Color fogColor = new Color(0.72f, 0.78f, 1f, 1f);
    [Range(0f, 1f)] public float minAlpha = 0.15f;
    [Range(0f, 1f)] public float maxAlpha = 0.5f;
    public float density = 2.2f;        // zyada = ghani dhund, kam = chhote tukde
    [Range(0.05f, 0.5f)] public float softEdge = 0.28f;  // zyada = kinare zyada naram

    [Header("Motion")]
    public float driftPixels = 120f;    // left right kitna sarke
    public float driftSpeed = 0.08f;    // chhota = ahista
    public float bobPixels = 12f;       // halka upar neeche
    public float bobSpeed = 0.15f;
    public float breathe = 0.06f;       // halka phailna sikudna
    public float pulseSpeed = 0.12f;    // roshni ka kam zyada hona

    [Header("Texture")]
    public int texWidth = 256;
    public int texHeight = 128;

    class Layer
    {
        public RawImage raw;
        public RectTransform rt;
        public Texture2D tex;
        public float driftMul, phase, bobPhase, scalePhase;
    }

    Layer[] list;

    void Awake()
    {
        list = new Layer[layers];
        for (int i = 0; i < layers; i++)
        {
            var go = new GameObject("FogLayer", typeof(RectTransform));
            go.transform.SetParent(transform, false);

            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            var raw = go.AddComponent<RawImage>();
            raw.raycastTarget = false;
            var tex = MakeTexture(i + 1);
            raw.texture = tex;
            raw.color = new Color(fogColor.r, fogColor.g, fogColor.b, 0f);

            list[i] = new Layer
            {
                raw = raw, rt = rt, tex = tex,
                driftMul = Random.Range(0.6f, 1.3f) * (i % 2 == 0 ? 1f : -0.8f),
                phase = Random.value * 50f,
                bobPhase = Random.value * 6.28f,
                scalePhase = Random.value * 6.28f
            };
        }
    }

    void OnDestroy()
    {
        if (list == null) return;
        foreach (var l in list) if (l != null && l.tex) Destroy(l.tex);
    }

    Texture2D MakeTexture(int seed)
    {
        int w = texWidth, h = texHeight;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;

        var px = new Color32[w * h];
        float ox = seed * 29.3f, oy = seed * 11.9f;

        for (int y = 0; y < h; y++)
        {
            float v = (float)y / (h - 1);
            float ey = Mathf.SmoothStep(0f, 1f, v / softEdge)
                     * Mathf.SmoothStep(0f, 1f, (1f - v) / softEdge);

            for (int x = 0; x < w; x++)
            {
                float u = (float)x / (w - 1);
                float ex = Mathf.SmoothStep(0f, 1f, u / softEdge)
                         * Mathf.SmoothStep(0f, 1f, (1f - u) / softEdge);

                // Domain warp se dhund lehrati hui banti hai
                float wx = Mathf.PerlinNoise(ox + u * 2f, oy + v * 2f) - 0.5f;
                float wy = Mathf.PerlinNoise(ox + 40f + u * 2f, oy + 40f + v * 2f) - 0.5f;
                float uu = u + wx * 0.5f;
                float vv = v + wy * 0.5f;

                float n = 0f, amp = 0.5f, f = 2f;
                for (int o = 0; o < 4; o++)
                {
                    n += Mathf.PerlinNoise(ox + uu * f * 2f, oy + vv * f) * amp;
                    amp *= 0.5f;
                    f *= 2f;
                }

                float a = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((n - 0.3f) * density)) * ex * ey;
                px[y * w + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
        }

        tex.SetPixels32(px);
        tex.Apply();
        return tex;
    }

    void Update()
    {
        float t = Time.time;
        foreach (var l in list)
        {
            float x = Mathf.Sin(t * driftSpeed * l.driftMul + l.phase) * driftPixels;
            float y = Mathf.Sin(t * bobSpeed + l.bobPhase) * bobPixels;
            l.rt.anchoredPosition = new Vector2(x, y);

            float s = 1f + Mathf.Sin(t * 0.1f + l.scalePhase) * breathe;
            l.rt.localScale = new Vector3(s, s, 1f);

            float p = Mathf.PerlinNoise(t * pulseSpeed + l.phase, l.phase);
            float a = Mathf.Lerp(minAlpha, maxAlpha, Mathf.SmoothStep(0f, 1f, p));
            l.raw.color = new Color(fogColor.r, fogColor.g, fogColor.b, a);
        }
    }
}