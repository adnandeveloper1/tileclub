using System.Collections;
using UnityEngine;

/// <summary>
/// UI icon ko "motion ke saath" dikhane ka effect: side se phisal kar aata hai, chhota se bada hokar
/// halka sa uchhalta hai (overshoot), fade in hota hai, phir dheere dheere upar neeche tairta rehta hai.
///
/// Setup: jis icon par lagana hai (jaise hint refill / undo refill ka icon) us object par script lagao. Bas.
/// - Left wale icon par Slide From = Left, right wale par Right.
/// - Jab bhi ye object active hoga (scene load par, ya timer chalne par dobara dikhne par), animation chalegi.
/// - Icon jahan Scene view mein rakha hai wahi final jagah rahegi, usko haath se rakhne ki zaroorat nahi badalni.
/// </summary>
[RequireComponent(typeof(RectTransform))]
public class UiPopin : MonoBehaviour
{
    public enum Direction { None, Left, Right, Top, Bottom }

    [Header("Entrance")]
    [SerializeField] private Direction slideFrom = Direction.Left;
    [Tooltip("Kitni door se aaye (canvas units).")]
    [SerializeField] private float slideDistance = 260f;
    [SerializeField] private float delay = 0.25f;
    [SerializeField] private float duration = 0.65f;
    [Tooltip("Shuru mein kitna chhota ho (1 = chhota nahi).")]
    [SerializeField, Range(0f, 1f)] private float startScale = 0.35f;
    [Tooltip("Zyada = zyada uchhal kar rukta hai.")]
    [SerializeField] private float overshoot = 1.9f;
    [SerializeField] private bool fadeIn = true;

    [Header("Idle (aane ke baad halka tairna)")]
    [SerializeField] private bool floatAfterArrival = true;
    [SerializeField] private float floatAmount = 7f;     // canvas units
    [SerializeField] private float floatSpeed = 2f;
    [SerializeField, Range(0f, 0.1f)] private float pulseAmount = 0.025f;

    private RectTransform rt;
    private CanvasGroup group;
    private Vector2 homePos;
    private Vector3 homeScale;
    private bool homeCaptured;

    private void Awake()
    {
        rt = (RectTransform)transform;

        // Final (Scene view wali) jagah aur size yaad rakho
        homePos = rt.anchoredPosition;
        homeScale = rt.localScale;
        homeCaptured = true;

        if (fadeIn)
        {
            group = GetComponent<CanvasGroup>();
            if (group == null) group = gameObject.AddComponent<CanvasGroup>();
        }
    }

    private void OnEnable()
    {
        if (!homeCaptured) return;
        StartCoroutine(Play());
    }

    private void OnDisable()
    {
        // band hote waqt apni asli jagah par chhod do, taake dobara active hone par jagah na bigre
        if (!homeCaptured) return;
        rt.anchoredPosition = homePos;
        rt.localScale = homeScale;
        if (group != null) group.alpha = 1f;
    }

    private IEnumerator Play()
    {
        Vector2 startPos = homePos + GetOffset();

        // shuruaati halat
        rt.anchoredPosition = startPos;
        rt.localScale = homeScale * startScale;
        if (group != null) group.alpha = 0f;

        float wait = 0f;
        while (wait < delay)
        {
            wait += Time.unscaledDeltaTime;
            yield return null;
        }

        // aane ka motion
        float t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            float p = Mathf.Clamp01(t / duration);
            float eased = EaseOutBack(p);

            rt.anchoredPosition = Vector2.LerpUnclamped(startPos, homePos, eased);
            rt.localScale = Vector3.LerpUnclamped(homeScale * startScale, homeScale, eased);
            if (group != null) group.alpha = Mathf.Clamp01(p * 3f);
            yield return null;
        }

        rt.anchoredPosition = homePos;
        rt.localScale = homeScale;
        if (group != null) group.alpha = 1f;

        // halka tairna
        if (!floatAfterArrival) yield break;

        float clock = 0f;
        while (true)
        {
            clock += Time.unscaledDeltaTime;
            float wave = Mathf.Sin(clock * floatSpeed);
            rt.anchoredPosition = homePos + new Vector2(0f, wave * floatAmount);
            rt.localScale = homeScale * (1f + wave * pulseAmount);
            yield return null;
        }
    }

    private Vector2 GetOffset()
    {
        switch (slideFrom)
        {
            case Direction.Left:   return new Vector2(-slideDistance, 0f);
            case Direction.Right:  return new Vector2(slideDistance, 0f);
            case Direction.Top:    return new Vector2(0f, slideDistance);
            case Direction.Bottom: return new Vector2(0f, -slideDistance);
            default:               return Vector2.zero;
        }
    }

    private float EaseOutBack(float x)
    {
        float c1 = overshoot;
        float c3 = c1 + 1f;
        float a = x - 1f;
        return 1f + c3 * a * a * a + c1 * a * a;
    }
}