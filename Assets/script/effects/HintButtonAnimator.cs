using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Cute "lightbulb" animation for the hint button. Put this on the hint button.
/// - Idle: soft breathing pulse
/// - Every few seconds: little hop + bulb-style wiggle to invite a tap
/// - Press: squish down, release: springy bounce
/// - PlayHintUsed(): bounce + badge pop when a hint is spent
/// Works with Time.timeScale = 0 (uses unscaled time). No external plugins.
/// </summary>
[RequireComponent(typeof(Button))]
public class HintButtonAnimator : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    [Header("Idle breathing")]
    [SerializeField] private float breatheAmount = 0.04f;
    [SerializeField] private float breatheSpeed = 2.2f;

    [Header("Attention wiggle")]
    [SerializeField] private float wiggleEvery = 4f;
    [SerializeField] private float wiggleAngle = 12f;
    [SerializeField] private float wiggleHop = 10f;
    [SerializeField] private float wiggleDuration = 0.8f;

    [Header("Press / release")]
    [SerializeField] private float pressedScale = 0.88f;
    [SerializeField] private float bounceAmount = 0.18f;

    [Header("Counter badge (optional)")]
    [SerializeField] private RectTransform badge;
    [SerializeField] private float badgePopAmount = 0.5f;

    private Button button;
    private RectTransform rt;
    private Vector3 baseScale;
    private Vector2 basePos;

    private float pressFactor = 1f;
    private float pressVel;
    private float popFactor = 1f;
    private bool pressed;
    private float idleTimer;

    private Coroutine wiggleRoutine;
    private Coroutine popRoutine;
    private Coroutine badgeRoutine;
    private Vector3 badgeBaseScale = Vector3.one;

    private void Awake()
    {
        button = GetComponent<Button>();
        rt = (RectTransform)transform;
        if (badge != null) badgeBaseScale = badge.localScale;
    }

    private void OnEnable()
    {
        baseScale = rt.localScale;
        basePos = rt.anchoredPosition;
        pressFactor = 1f;
        popFactor = 1f;
        idleTimer = 0f;
        pressed = false;
    }

    private void OnDisable()
    {
        wiggleRoutine = popRoutine = badgeRoutine = null;
        rt.localScale = baseScale;
        rt.localRotation = Quaternion.identity;
        rt.anchoredPosition = basePos;
        if (badge != null) badge.localScale = badgeBaseScale;
    }

    private void Update()
    {
        float dt = Time.unscaledDeltaTime;
        bool active = button.interactable;

        // Idle breathing
        float breathe = active ? 1f + Mathf.Sin(Time.unscaledTime * breatheSpeed) * breatheAmount : 1f;

        // Press squish
        float target = (pressed && active) ? pressedScale : 1f;
        pressFactor = Mathf.SmoothDamp(pressFactor, target, ref pressVel, 0.06f, Mathf.Infinity, dt);

        rt.localScale = baseScale * (breathe * pressFactor * popFactor);

        // Attention wiggle timer
        if (active && wiggleRoutine == null && !pressed)
        {
            idleTimer += dt;
            if (idleTimer >= wiggleEvery)
            {
                idleTimer = 0f;
                wiggleRoutine = StartCoroutine(WiggleRoutine());
            }
        }
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (!button.interactable) return;
        pressed = true;
        idleTimer = 0f;
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (!pressed) return;
        pressed = false;
        if (button.interactable) PlayPop(bounceAmount);
    }

    /// <summary>Call this right after a hint is actually used.</summary>
    public void PlayHintUsed()
    {
        PlayPop(bounceAmount * 1.3f);
        if (badge != null)
        {
            if (badgeRoutine != null) StopCoroutine(badgeRoutine);
            badgeRoutine = StartCoroutine(BadgePopRoutine());
        }
    }

    private void PlayPop(float amount)
    {
        if (popRoutine != null) StopCoroutine(popRoutine);
        popRoutine = StartCoroutine(PopRoutine(amount));
    }

    // Springy overshoot that settles back to 1
    private IEnumerator PopRoutine(float amount)
    {
        float t = 0f;
        const float duration = 0.5f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            popFactor = 1f + amount * Mathf.Exp(-7f * t) * Mathf.Cos(20f * t);
            yield return null;
        }
        popFactor = 1f;
        popRoutine = null;
    }

    // Little hop + damped left-right tilt, like a bulb shaking to say "psst!"
    private IEnumerator WiggleRoutine()
    {
        float t = 0f;
        while (t < wiggleDuration)
        {
            t += Time.unscaledDeltaTime;
            float n = Mathf.Clamp01(t / wiggleDuration);
            float fade = 1f - n;

            float angle = Mathf.Sin(n * Mathf.PI * 6f) * wiggleAngle * fade;
            float hop = Mathf.Abs(Mathf.Sin(n * Mathf.PI * 2f)) * wiggleHop * fade;

            rt.localRotation = Quaternion.Euler(0f, 0f, angle);
            rt.anchoredPosition = basePos + new Vector2(0f, hop);
            yield return null;
        }
        rt.localRotation = Quaternion.identity;
        rt.anchoredPosition = basePos;
        wiggleRoutine = null;
    }

    private IEnumerator BadgePopRoutine()
    {
        float t = 0f;
        const float duration = 0.45f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            float f = 1f + badgePopAmount * Mathf.Exp(-6f * t) * Mathf.Cos(18f * t);
            badge.localScale = badgeBaseScale * f;
            yield return null;
        }
        badge.localScale = badgeBaseScale;
        badgeRoutine = null;
    }
}