using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Background ke lamp se halki, garam roshni (thori thori).
/// Poora code se banta hai, koi image/prefab nahi chahiye:
///   1) lamp ke aas-paas naram garam glow, jo halka halka tim-timati hai (diye jaisi)
///   2) kuch gine chune chhote roshni ke zarre jo dheere dheere upar uthte hain (optional)
///
/// Setup:
/// - Canvas mein ek empty GameObject banao (UI wala, RectTransform ke saath), naam "lamp glow".
/// - Isko Hierarchy mein "background" ke BAAD (neeche) rakho, aur Scene view mein lamp ke bilkul upar le jao.
/// - Is par ye script lagao. Bas, kuch assign nahi karna.
/// - Doosra lamp ho to is object ko Ctrl+D se duplicate karke us lamp par rakh do.
/// </summary>
[RequireComponent(typeof(RectTransform))]
public class LampGlow : MonoBehaviour
{
    [Header("Glow")]
    [SerializeField] private Color glowColor = new Color(1f, 0.72f, 0.22f, 1f);
    [SerializeField] private Vector2 glowSize = new Vector2(260f, 260f);
    [SerializeField, Range(0f, 1f)] private float glowAlpha = 0.45f;   // thori si roshni, zyada chahiye to badhao

    [Header("Tim-timahat (flicker)")]
    [SerializeField, Range(0f, 1f)] private float flickerAmount = 0.2f;
    [SerializeField] private float flickerSpeed = 1.6f;

    [Header("Roshni ke zarre (thore se)")]
    [SerializeField] private bool showSpecks = true;
    [SerializeField] private int speckCount = 5;
    [SerializeField] private Color speckColor = new Color(1f, 0.85f, 0.45f, 1f);
    [SerializeField] private Vector2 speckSize = new Vector2(6f, 13f);
    [SerializeField] private Vector2 speckRiseSpeed = new Vector2(20f, 50f);
    [SerializeField] private Vector2 speckLife = new Vector2(2f, 3.5f);
    [Tooltip("Zarre lamp ke kitne aas-paas se shuru hon (canvas units).")]
    [SerializeField] private float speckSpread = 35f;

    private class Speck
    {
        public Image img;
        public Vector2 start;
        public float rise, life, age, size, phase, sway;
    }

    private Image glowImg;
    private Sprite glowSprite;
    private Speck[] specks;
    private float seed;

    private void Awake()
    {
        seed = Random.Range(0f, 100f);
        glowSprite = MakeGlowSprite();

        glowImg = CreateImage("glow", glowSize);

        int n = showSpecks ? Mathf.Max(0, speckCount) : 0;
        specks = new Speck[n];
        for (int i = 0; i < n; i++)
        {
            specks[i] = new Speck { img = CreateImage("speck", Vector2.one * 10f) };
            ResetSpeck(specks[i], Random.value);   // alag alag waqt par shuru
        }
    }

    private void Update()
    {
        float t = Time.unscaledTime;

        // diye jaisi tim-timahat (Perlin noise se, natural lagti hai)
        float n = Mathf.PerlinNoise(seed, t * flickerSpeed) * 2f - 1f;          // -1..1
        float flicker = 1f + n * flickerAmount;
        glowImg.color = new Color(glowColor.r, glowColor.g, glowColor.b, Mathf.Clamp01(glowAlpha * flicker));
        glowImg.rectTransform.localScale = Vector3.one * (1f + n * 0.05f);

        for (int i = 0; i < specks.Length; i++)
        {
            Speck s = specks[i];
            s.age += Time.unscaledDeltaTime;
            float p = s.age / s.life;
            if (p >= 1f)
            {
                ResetSpeck(s, 0f);
                p = 0f;
            }

            float x = s.start.x + Mathf.Sin(t * 1.5f + s.phase) * s.sway;
            float y = s.start.y + s.rise * s.age;
            s.img.rectTransform.anchoredPosition = new Vector2(x, y);

            float fade = Mathf.Sin(p * Mathf.PI);                               // aata hai, phir ghul jata hai
            float twinkle = 0.75f + 0.25f * Mathf.Sin(t * 8f + s.phase);
            s.img.color = new Color(speckColor.r, speckColor.g, speckColor.b, fade * twinkle * 0.8f);
        }
    }

    // ---------------- Helpers ----------------

    private void ResetSpeck(Speck s, float startProgress)
    {
        s.size = Random.Range(speckSize.x, speckSize.y);
        s.img.rectTransform.sizeDelta = new Vector2(s.size, s.size);
        s.start = new Vector2(Random.Range(-speckSpread, speckSpread), Random.Range(-speckSpread * 0.4f, speckSpread * 0.4f));
        s.rise = Random.Range(speckRiseSpeed.x, speckRiseSpeed.y);
        s.life = Random.Range(speckLife.x, speckLife.y);
        s.age = startProgress * s.life;
        s.phase = Random.Range(0f, 6.28f);
        s.sway = Random.Range(6f, 16f);
    }

    private Image CreateImage(string name, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(transform, false);
        var img = go.GetComponent<Image>();
        img.sprite = glowSprite;
        img.raycastTarget = false;
        img.rectTransform.anchoredPosition = Vector2.zero;
        img.rectTransform.sizeDelta = size;
        return img;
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
                float a = d >= 1f ? 0f : Mathf.Pow(1f - d, 2.2f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }

        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
    }
}