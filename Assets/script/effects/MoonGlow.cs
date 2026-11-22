using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Chand ke liye effect (koi image assign nahi karni, sab code se banta hai):
///   1) chand ke ird-gird naram nili-safed halo jo dheere dheere saans leti hai (bada chota hota hai)
///   2) halka sa chamakta hua "shine" jo chand ko thoda roshan karta hai
///   3) chand ke aas-paas kuch chhote taare jo jhilmilate hain
///
/// Setup:
/// - Canvas mein empty UI object banao, naam "moon glow", Hierarchy mein "background" ke BAAD rakho.
/// - Isse Scene view mein chand ke bilkul beech par rakho.
/// - Script lagao. Bas, kuch assign nahi karna.
/// </summary>
[RequireComponent(typeof(RectTransform))]
public class MoonGlow : MonoBehaviour
{
    [Header("Chand ka size")]
    [Tooltip("Chand ka (lagbhag) diameter canvas units mein. Halo isi ke hisaab se banegi.")]
    [SerializeField] private float moonDiameter = 220f;

    [Header("Halo (ird-gird ki roshni)")]
    [SerializeField] private Color haloColor = new Color(0.8f, 0.88f, 1f, 1f);
    [SerializeField] private float haloScale = 2.6f;                    // chand se kitni guna badi
    [SerializeField, Range(0f, 1f)] private float haloAlpha = 0.45f;
    [SerializeField] private float breathSpeed = 0.8f;
    [SerializeField, Range(0f, 0.3f)] private float breathAmount = 0.08f;

    [Header("Shine (chand ke upar halki chamak)")]
    [SerializeField] private bool showShine = true;
    [SerializeField] private Color shineColor = new Color(1f, 1f, 0.95f, 1f);
    [SerializeField, Range(0f, 1f)] private float shineAlpha = 0.18f;

    [Header("Taare (jhilmil)")]
    [SerializeField] private bool showStars = true;
    [SerializeField] private int starCount = 8;
    [SerializeField] private Color starColor = new Color(1f, 1f, 1f, 1f);
    [SerializeField] private Vector2 starSize = new Vector2(18f, 34f);
    [Tooltip("Taare chand ke kendr se kitni door tak bikhren (min, max) canvas units.")]
    [SerializeField] private Vector2 starDistance = new Vector2(150f, 320f);
    [SerializeField] private Vector2 starTwinkleSpeed = new Vector2(0.8f, 2f);

    private class Star
    {
        public Image img;
        public float speed, phase;
    }

    private Image halo, shine;
    private Star[] stars;

    private void Awake()
    {
        Sprite glow = MakeGlowSprite();

        halo = CreateImage("halo", glow, Vector2.one * moonDiameter * haloScale);

        shine = CreateImage("shine", glow, Vector2.one * moonDiameter * 1.05f);
        shine.enabled = showShine;

        int n = showStars ? Mathf.Max(0, starCount) : 0;
        stars = new Star[n];
        if (n > 0)
        {
            Sprite starSprite = MakeStarSprite();
            for (int i = 0; i < n; i++)
            {
                float s = Random.Range(starSize.x, starSize.y);
                Image img = CreateImage("star", starSprite, new Vector2(s, s));

                // chand ke aas-paas kisi bhi disha mein
                float ang = Random.Range(0f, Mathf.PI * 2f);
                float dist = Random.Range(starDistance.x, starDistance.y);
                img.rectTransform.anchoredPosition = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * dist;

                stars[i] = new Star
                {
                    img = img,
                    speed = Random.Range(starTwinkleSpeed.x, starTwinkleSpeed.y),
                    phase = Random.Range(0f, 6.28f)
                };
            }
        }
    }

    private void Update()
    {
        float t = Time.unscaledTime;

        // halo: dheere dheere saans leti hui
        float breath = Mathf.Sin(t * breathSpeed) * 0.5f + 0.5f;            // 0..1
        halo.color = new Color(haloColor.r, haloColor.g, haloColor.b, haloAlpha * (0.8f + 0.2f * breath));
        halo.rectTransform.localScale = Vector3.one * (1f + (breath - 0.5f) * 2f * breathAmount);

        if (showShine)
            shine.color = new Color(shineColor.r, shineColor.g, shineColor.b, shineAlpha * (0.6f + 0.4f * breath));

        // taare: jhilmil
        foreach (Star s in stars)
        {
            float tw = Mathf.Sin(t * s.speed * 2.5f + s.phase) * 0.5f + 0.5f;
            tw = tw * tw;
            s.img.color = new Color(starColor.r, starColor.g, starColor.b, tw);
            s.img.rectTransform.localScale = Vector3.one * (0.6f + 0.5f * tw);
        }
    }

    private Image CreateImage(string name, Sprite sprite, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(transform, false);
        var img = go.GetComponent<Image>();
        img.sprite = sprite;
        img.raycastTarget = false;
        img.rectTransform.anchoredPosition = Vector2.zero;
        img.rectTransform.sizeDelta = size;
        return img;
    }

    // Naram gol roshni ki texture (beech tez, kinare par fade)
    private Sprite MakeGlowSprite()
    {
        const int res = 128;
        var tex = new Texture2D(res, res, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        float c = (res - 1) * 0.5f;

        for (int y = 0; y < res; y++)
            for (int x = 0; x < res; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(c, c)) / c;
                float a = d >= 1f ? 0f : Mathf.Pow(1f - d, 2f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }

        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, res, res), new Vector2(0.5f, 0.5f));
    }

    // Chhota 4-nok wala sitara
    private Sprite MakeStarSprite()
    {
        const int res = 64;
        var tex = new Texture2D(res, res, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        float c = (res - 1) * 0.5f;

        for (int y = 0; y < res; y++)
            for (int x = 0; x < res; x++)
            {
                float dx = Mathf.Abs((x - c) / c);
                float dy = Mathf.Abs((y - c) / c);
                float star = Mathf.Clamp01(1f - (Mathf.Sqrt(dx) + Mathf.Sqrt(dy)));
                float dot = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy) * 2.2f);
                float a = Mathf.Clamp01(Mathf.Pow(star, 1.3f) * 1.4f + dot * dot);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }

        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, res, res), new Vector2(0.5f, 0.5f));
    }
}