using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Light ka sirf ON / OFF effect. Koi image assign nahi karni, script khud sab banata hai.
/// Lamp, fanoos, window, kisi bhi jagah par lagao.
///
/// Setup: canvas mein empty UI object banao, jahan light chahiye wahan rakho, script lagao. Bas.
/// Ek se zyada light ho to object ko Ctrl+D se duplicate karo (har ek alag waqt par jalegi bujhegi).
/// </summary>
[RequireComponent(typeof(RectTransform))]
public class BuildingLight : MonoBehaviour
{
    [Header("Light")]
    [SerializeField] private Color color = new Color(1f, 0.75f, 0.25f, 1f);
    [SerializeField] private Vector2 size = new Vector2(240f, 240f);
    [SerializeField, Range(0f, 1f)] private float brightness = 0.5f;

    [Header("On / Off (seconds)")]
    [SerializeField] private Vector2 onDuration = new Vector2(1.5f, 3f);    // kitni der jale (min, max)
    [SerializeField] private Vector2 offDuration = new Vector2(0.8f, 2f);   // kitni der bujhi rahe (min, max)
    [Tooltip("Kam = jhat se on/off (switch jaisa). Zyada = naram fade.")]
    [SerializeField] private float fadeTime = 0.15f;
    [SerializeField] private bool startOn = true;

    private Image glow;
    private bool isOn;
    private float timer;
    private float alpha;

    private void Awake()
    {
        var go = new GameObject("on off light", typeof(RectTransform), typeof(Image));
        go.transform.SetParent(transform, false);

        glow = go.GetComponent<Image>();
        glow.sprite = MakeGlowSprite();
        glow.raycastTarget = false;
        glow.rectTransform.anchoredPosition = Vector2.zero;
        glow.rectTransform.sizeDelta = size;

        isOn = startOn;
        alpha = isOn ? 1f : 0f;
        timer = Random.Range(0f, isOn ? onDuration.y : offDuration.y);   // duplicate lights ek saath na badlein
        Apply();
    }

    private void Update()
    {
        timer -= Time.unscaledDeltaTime;
        if (timer <= 0f)
        {
            isOn = !isOn;
            timer = isOn
                ? Random.Range(onDuration.x, onDuration.y)
                : Random.Range(offDuration.x, offDuration.y);
        }

        float target = isOn ? 1f : 0f;
        alpha = Mathf.MoveTowards(alpha, target, Time.unscaledDeltaTime / Mathf.Max(0.01f, fadeTime));
        Apply();
    }

    private void Apply()
    {
        glow.color = new Color(color.r, color.g, color.b, alpha * brightness);
        glow.enabled = alpha > 0.002f;
    }

    // Naram gol roshni ki texture code se banti hai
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
                float a = d >= 1f ? 0f : Mathf.Pow(1f - d, 2.2f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }

        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, res, res), new Vector2(0.5f, 0.5f));
    }
}