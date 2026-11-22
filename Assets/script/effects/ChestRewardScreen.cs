using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>
/// Chest reward screen.
/// Background static rehta hai, sirf chest hilta hai (chestRoot).
/// Sequence: tap -> chest shake -> closed se opened crossfade -> pop ->
/// coins uchhal kar girte hain -> coins coin badge ki taraf udte hain -> counter barhta hai.
///
/// Hierarchy:
/// chest reward panel (ye script)
///  |- background
///  |- chest root  (closed + opened iske child, dono ka size/position same)
///  |- coin spawn point
///  |- coin target
///  |- chest button (alpha 0 Image + Button)
/// </summary>
public class ChestRewardScreen : MonoBehaviour
{
    [Header("Chest (sirf ye hilega)")]
    [SerializeField] private RectTransform chestRoot;   // closed + opened ka parent
    [SerializeField] private Image closedImage;         // band chest sprite
    [SerializeField] private Image openImage;           // khuli chest sprite (alpha 0 se shuru)
    [SerializeField] private GameObject chestButton;    // tap ke baad band kar diya jayega (optional)

    [Header("Coins")]
    [SerializeField] private Sprite coinSprite;
    [SerializeField] private RectTransform coinSpawnPoint;  // khuli chest ke munh par
    [SerializeField] private RectTransform coinTarget;      // top-right coin badge
    [SerializeField] private TMP_Text coinText;             // badge ka number
    [SerializeField] private Vector2 coinSize = new Vector2(90, 90);
    [SerializeField] private int coinCount = 14;
    [SerializeField] private float groundOffset = 180f;     // spawn point se kitna neeche zameen

    [Header("Timing")]
    [SerializeField] private float shakeDuration = 0.45f;
    [SerializeField] private float fadeDuration = 0.3f;
    [SerializeField] private float popDuration = 0.15f;
    [SerializeField] private float spawnInterval = 0.04f;
    [SerializeField] private float restTime = 0.5f;
    [SerializeField] private float flyStagger = 0.06f;
    [SerializeField] private float flyDuration = 0.7f;

    [Header("After animation (optional)")]
    [Tooltip("Animation khatam hone par ye button dikhega (Continue). Khali chhodo to kuch nahi.")]
    [SerializeField] private GameObject continueButton;
    public UnityEvent onFinished;

    [Header("Testing (sirf is scene ko alag chalane ke liye)")]
    [SerializeField] private bool testOnStart = false;
    [SerializeField] private int testCoinsBefore = 100;
    [SerializeField] private int testBonus = 200;

    private Canvas canvas;
    private bool opened;
    private int startValue;
    private int amount;
    private int arrived;
    private int claimedAtStart;
    private int coinsInAnimation;

    private void Awake()
    {
        canvas = GetComponentInParent<Canvas>().rootCanvas;
        ResetVisuals();
    }

    private void Start()
    {
        GameManager gm = GameManager.Instance;
        if (gm != null && gm.HasPendingChestReward)
        {
            claimedAtStart = gm.PendingChestCoinsClaimed;
            Setup(gm.Coins, gm.PendingChestCoins - claimedAtStart);
        }
        else if (testOnStart)
        {
            claimedAtStart = 0;
            Setup(testCoinsBefore, testBonus);
        }
    }

    /// <summary>Reward screen dikhate waqt call karo. coinsBeforeBonus = bonus se pehle ke coins.</summary>
    public void Setup(int coinsBeforeBonus, int bonusAmount)
    {
        startValue = coinsBeforeBonus;
        amount = bonusAmount;
        opened = false;
        arrived = 0;
        coinsInAnimation = Mathf.Max(1, coinCount);

        ResetVisuals();
        if (coinText != null) coinText.text = startValue.ToString();
    }
    public void OnContinue()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.ContinueAfterChestReward();
    }

    private void ResetVisuals()
    {
        SetAlpha(closedImage, 1f);
        SetAlpha(openImage, 0f);

        if (chestRoot != null)
        {
            chestRoot.localRotation = Quaternion.identity;
            chestRoot.localScale = Vector3.one;
        }

        if (chestButton != null) chestButton.SetActive(true);
        if (continueButton != null) continueButton.SetActive(false);
    }

    // Chest Button ke OnClick() mein ye lagao
    public void OnChestTapped()
    {
        if (opened) return;
        opened = true;

        if (chestButton != null) chestButton.SetActive(false);
        StartCoroutine(OpenSequence());
    }

    private IEnumerator OpenSequence()
    {
        // 1) shake (sirf chest, background nahi)
        float t = 0f;
        while (t < shakeDuration)
        {
            t += Time.unscaledDeltaTime;
            float fade = 1f - t / shakeDuration;
            float z = Mathf.Sin(t * 55f) * 6f * fade;
            float sc = 1f + Mathf.Sin(t * 30f) * 0.03f * fade;   // halka pulse
            chestRoot.localRotation = Quaternion.Euler(0, 0, z);
            chestRoot.localScale = Vector3.one * sc;
            yield return null;
        }
        chestRoot.localRotation = Quaternion.identity;
        chestRoot.localScale = Vector3.one;

        // 2) crossfade band -> khuli
        t = 0f;
        while (t < fadeDuration)
        {
            t += Time.unscaledDeltaTime;
            SetAlpha(openImage, Mathf.Clamp01(t / fadeDuration));
            yield return null;
        }
        SetAlpha(openImage, 1f);
        SetAlpha(closedImage, 0f);

        // 3) chhota pop jab chest khule
        for (float k = 0f; k < popDuration; k += Time.unscaledDeltaTime)
        {
            chestRoot.localScale = Vector3.one * (1f + Mathf.Sin(k / popDuration * Mathf.PI) * 0.08f);
            yield return null;
        }
        chestRoot.localScale = Vector3.one;

        // 4) coins spawn
        for (int i = 0; i < coinsInAnimation; i++)
        {
            StartCoroutine(CoinRoutine(i));
            yield return new WaitForSecondsRealtime(spawnInterval);
        }
    }

    private IEnumerator CoinRoutine(int index)
    {
        float s = canvas.scaleFactor;

        var go = new GameObject("coin", typeof(RectTransform), typeof(Image));
        go.transform.SetParent(transform, false);
        go.transform.SetAsLastSibling();   // sab ke upar dikhe

        RectTransform c = go.GetComponent<RectTransform>();
        c.sizeDelta = coinSize;
        var img = go.GetComponent<Image>();
        img.sprite = coinSprite;
        img.raycastTarget = false;

        Vector3 pos = coinSpawnPoint.position;
        c.position = pos;

        Vector2 vel = new Vector2(Random.Range(-260f, 260f), Random.Range(550f, 850f)) * s;
        float gravity = -2400f * s;
        float groundY = pos.y - (groundOffset + Random.Range(-40f, 40f)) * s;
        int bounces = 0;
        float rot = 0f;

        // girna + bounce
        while (true)
        {
            float dt = Time.unscaledDeltaTime;
            vel.y += gravity * dt;
            pos += (Vector3)(vel * dt);

            if (pos.y <= groundY && vel.y < 0f)
            {
                pos.y = groundY;
                if (bounces >= 1) break;
                vel.y = -vel.y * 0.4f;
                vel.x *= 0.5f;
                bounces++;
            }

            rot += vel.x * dt * 0.3f;
            c.position = pos;
            c.localRotation = Quaternion.Euler(0, 0, rot);
            yield return null;
        }
        c.position = pos;

        // zameen par thodi der
        yield return new WaitForSecondsRealtime(restTime + index * flyStagger);

        // coin badge ki taraf
        Vector3 from = pos;
        float t = 0f;
        while (t < flyDuration)
        {
            t += Time.unscaledDeltaTime;
            float p = Mathf.Clamp01(t / flyDuration);
            float eased = p * p;
            Vector3 arc = Vector3.up * Mathf.Sin(p * Mathf.PI) * 90f * s;
            c.position = Vector3.Lerp(from, coinTarget.position, eased) + arc;
            c.localScale = Vector3.one * Mathf.Lerp(1f, 0.5f, p);
            yield return null;
        }

        Destroy(go);
        arrived++;

        GameManager gm = GameManager.Instance;
        if (gm != null && gm.HasPendingChestReward)
            gm.ClaimChestRewardCoins(claimedAtStart + Mathf.RoundToInt(amount * (arrived / (float)coinsInAnimation)));

        if (coinText != null)
            coinText.text = gm != null
                ? gm.Coins.ToString()
                : (startValue + Mathf.RoundToInt(amount * (arrived / (float)coinsInAnimation))).ToString();

        if (arrived >= coinsInAnimation)
            Finish();
    }

    private void Finish()
    {
        GameManager gm = GameManager.Instance;
        if (gm != null && gm.HasPendingChestReward)
            gm.ClaimChestRewardCoins(claimedAtStart + amount);

        if (coinText != null)
            coinText.text = gm != null ? gm.Coins.ToString() : (startValue + amount).ToString();
        if (continueButton != null) continueButton.SetActive(true);
        onFinished?.Invoke();
    }

    private void SetAlpha(Image img, float a)
    {
        if (img == null) return;
        Color c = img.color;
        c.a = a;
        img.color = c;
    }
}