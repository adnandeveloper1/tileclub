using TMPro;
using UnityEngine;

/// <summary>
/// Home scene mein Hint / Undo refill ka countdown dikhata hai (jaise 23:59).
/// Timer tabhi dikhta hai jab chal raha ho (hint ya undo 0 ho chuka ho), warna container chhup jata hai.
///
/// Setup:
/// - Home scene mein ek empty object "booster timer" banao, uske andar ek TMP text.
/// - Is script ko "booster timer" par lagao.
/// - Timer Text = andar wala TMP text.
/// - Container = jo poora object chhupana hai (khali chhodo to ye object hi chhupega).
/// </summary>
public class BoosterTimerDisplay : MonoBehaviour
{
    [SerializeField] private TMP_Text timerText;
    [Tooltip("Timer nahi chal raha to ye object chhup jata hai. Ye is script wale object ka CHILD hona chahiye. Khali chhodo to is object ke saare children chhupenge.")]
    [SerializeField] private GameObject container;
    [Tooltip("Text ke aage kuch likhna ho, jaise 'Refill in '. Khali chhod sakti ho.")]
    [SerializeField] private string prefix = "";

    private bool shown = true;

    private void Update()
    {
        GameManager gm = GameManager.Instance;
        bool running = gm != null && gm.IsRefillRunning;

        if (shown != running)
        {
            shown = running;
            SetVisible(running);
        }

        if (!running || timerText == null) return;

        int total = Mathf.CeilToInt(gm.RefillRemainingSeconds);
        int minutes = total / 60;
        int seconds = total % 60;
        timerText.text = prefix + minutes.ToString("00") + ":" + seconds.ToString("00");
    }

    // Is script ka apna object band nahi karte, warna Update ruk jata aur timer dobara dikhta hi nahi
    private void SetVisible(bool visible)
    {
        if (container != null && container != gameObject)
        {
            container.SetActive(visible);
            return;
        }

        foreach (Transform child in transform)
            child.gameObject.SetActive(visible);
    }
}