using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

/// <summary>
/// Chhupa hua unlock: kisi UI object (jaise game ka logo) par kam waqt mein kai baar tap karo
/// to saare levels unlock ho jate hain. Phone par testing ke liye.
///
/// Setup:
/// - Home scene mein jis Image par tap karna hai (jaise "TILE CLUB" logo) us par ye script lagao.
/// - Us Image ka Raycast Target tick ho.
/// - "Only In Development Build" tick rakho: tab ye sirf Development Build mein chalega,
///   release build mein khud band, to isko hatana bhi zaroori nahi.
/// </summary>
public class DebugUnlockTap : MonoBehaviour, IPointerClickHandler
{
    [SerializeField] private int tapsNeeded = 5;
    [SerializeField] private float withinSeconds = 3f;
    [Tooltip("Apne game ke asli total levels.")]
    [SerializeField] private int totalLevels = 10;
    [Tooltip("Tick = sirf Development Build / Editor mein chalega. Release build mein kuch nahi karega.")]
    [SerializeField] private bool onlyInDevelopmentBuild = true;

    private int taps;
    private float firstTapTime;

    public void OnPointerClick(PointerEventData eventData)
    {
        if (onlyInDevelopmentBuild && !Debug.isDebugBuild) return;

        float now = Time.unscaledTime;
        if (taps == 0 || now - firstTapTime > withinSeconds)
        {
            taps = 0;
            firstTapTime = now;
        }

        taps++;
        if (taps < tapsNeeded) return;

        taps = 0;
        UnlockAll();
    }

    private void UnlockAll()
    {
        if (GameManager.Instance == null) return;

        GameManager.Instance.UnlockLevel(totalLevels);
        Debug.Log("DebugUnlockTap: levels 1 se " + totalLevels + " tak unlock.");

        // selector ke buttons naye unlock ke hisaab se dikhein, is liye scene dobara load
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}