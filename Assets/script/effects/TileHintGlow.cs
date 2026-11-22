using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Hint ke waqt tile ke ird-gird peeli chamakti glow (pulse karti hai, kuch der baad khud band).
/// Ye script tile par khud lagti hai (TileHintGlow.Show), kisi object par haath se lagane ki zaroorat nahi.
/// Glow raycast block nahi karti, to tile par tap phir bhi chalta hai.
/// </summary>
public class TileHintGlow : MonoBehaviour
{
    private static Sprite glowSprite;

    private Image glow;
    private RectTransform glowRect;
    private float duration;
    private float age;

    /// <summary>Is tile par hint glow dikhao. Wapas wahi component milta hai.</summary>
    public static TileHintGlow Show(BoardTile tile, float duration)
    {
        TileHintGlow g = tile.GetComponent<TileHintGlow>();
        if (g == null) g = tile.gameObject.AddComponent<TileHintGlow>();
        g.Begin(duration);
        return g;
    }

    /// <summary>Glow foran hata do.</summary>
    public void Hide()
    {
        if (glow != null) Destroy(glow.gameObject);
        Destroy(this);
    }

    private void Begin(float seconds)
    {
        duration = seconds;
        age = 0f;

        if (glow != null) return;

        if (glowSprite == null) glowSprite = MakeGlowSprite();

        var go = new GameObject("hint glow", typeof(RectTransform), typeof(Image));
        go.transform.SetParent(transform, false);

        glow = go.GetComponent<Image>();
        glow.sprite = glowSprite;
        glow.raycastTarget = false;
        glow.color = new Color(1f, 0.85f, 0.2f, 0f);

        // tile ke size se thoda bada
        RectTransform tileRect = (RectTransform)transform;
        float pad = Mathf.Min(tileRect.rect.width, tileRect.rect.height) * 0.28f;

        glowRect = glow.rectTransform;
        glowRect.anchorMin = Vector2.zero;
        glowRect.anchorMax = Vector2.one;
        glowRect.offsetMin = new Vector2(-pad, -pad);
        glowRect.offsetMax = new Vector2(pad, pad);
    }

    private void Update()
    {
        if (glow == null) return;

        age += Time.unscaledDeltaTime;
        if (age >= duration)
        {
            Hide();
            return;
        }

        float fadeIn = Mathf.Clamp01(age / 0.2f);
        float fadeOut = Mathf.Clamp01((duration - age) / 0.3f);
        float pulse = 0.65f + 0.35f * (Mathf.Sin(age * 7f) * 0.5f + 0.5f);

        glow.color = new Color(1f, 0.85f, 0.2f, fadeIn * fadeOut * pulse);
        glowRect.localScale = Vector3.one * (1f + 0.06f * Mathf.Sin(age * 7f));
    }

    private void OnDisable()
    {
        // tile board se hat gayi (tray mein gayi) to glow bhi saaf
        if (glow != null) Destroy(glow.gameObject);
        Destroy(this);
    }

    // Chaukor glow: beech halka, kinaron par tez, bahar fade
    private static Sprite MakeGlowSprite()
    {
        const int res = 128;
        var tex = new Texture2D(res, res, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        float c = (res - 1) * 0.5f;
        const float inner = 0.66f;   // tile ka kinara

        for (int y = 0; y < res; y++)
            for (int x = 0; x < res; x++)
            {
                float dx = Mathf.Abs((x - c) / c);
                float dy = Mathf.Abs((y - c) / c);
                float d = Mathf.Pow(Mathf.Pow(dx, 4f) + Mathf.Pow(dy, 4f), 0.25f);   // naram chaukor

                float a;
                if (d < inner) a = 0.12f + 0.5f * Mathf.Pow(d / inner, 3f);
                else a = Mathf.Pow(Mathf.Clamp01(1f - (d - inner) / (1f - inner)), 1.8f);

                tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(a)));
            }

        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, res, res), new Vector2(0.5f, 0.5f));
    }
}