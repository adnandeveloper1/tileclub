using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
public class ButtonActions : MonoBehaviour
{
    [Header("Scene Names")]
    [Tooltip("Exact name of your Home scene (as added in Build Settings)")]
    [SerializeField] private string homeSceneName = "Home";

    [Tooltip("Exact name of your Game/Play scene (as added in Build Settings)")]
    [SerializeField] private string gameSceneName = "Game";

    [Header("Tutorial Popup")]
    [Tooltip("Wo panel jisme tutorial video/content hota hai")]
    [SerializeField] private GameObject tutorialPopupPanel;

    [Header("Watch Ad Panel (lose hone ke baad Retry par)")]
    [Tooltip("GameLossPanel ke andar wala 'Watch Ad' panel. Khali chhodo to 'Watch Ad' naam se khud dhoond lega.")]
    [SerializeField] private GameObject watchAdPanel;
    [Tooltip("Watch Ad panel ke andar wala button. Khali chhodo to 'watch ad button' naam se khud dhoond lega.")]
    [SerializeField] private Button watchAdButton;
    [Tooltip("'NO MORE MOVES' wala panel. Khali chhodo to Watch Ad ke saath wala 'loss panel' khud dhoond lega.")]
    [SerializeField] private GameObject lossPanel;

    private const string SkipTutorialKey = "SkipTutorialOnReplay";

    private void Start()
    {
        // Scene load hote hi check karo: replay se aaye hain ya fresh start hai
        bool skipTutorial = PlayerPrefs.GetInt(SkipTutorialKey, 0) == 1;

        if (tutorialPopupPanel != null)
        {
            if (skipTutorial)
            {
                tutorialPopupPanel.SetActive(false);
            }
        }

        SetupWatchAdPanel();
    }

    public static bool ConsumeReplayTutorialSkip()
    {
        bool shouldSkip = PlayerPrefs.GetInt(SkipTutorialKey, 0) == 1;
        if (shouldSkip)
        {
            PlayerPrefs.SetInt(SkipTutorialKey, 0);
            PlayerPrefs.Save();
        }

        return shouldSkip;
    }

    /// <summary>
    /// Home button OnClick() se wire karo.
    /// </summary>
    public void OnHomeButtonPressed()
    {
        // Home jaate waqt flag clear rakho taake next fresh game mein tutorial dikhe
        PlayerPrefs.SetInt(SkipTutorialKey, 0);
        PlayerPrefs.Save();

        SceneManager.LoadScene(homeSceneName);
    }

    /// <summary>
    /// Replay button OnClick() se wire karo.
    /// Lose hone ke baad (GameLossPanel khula ho) Retry dabane par pehle "Watch Ad" panel khulta hai.
    /// Jis level mein Watch Ad panel nahi hai, wahan pehle ki tarah level dobara load hota hai.
    /// </summary>
    public void OnReplayButtonPressed()
    {
        if (watchAdPanel != null && watchAdPanel.transform.parent != null
            && watchAdPanel.transform.parent.gameObject.activeInHierarchy)
        {
            if (lossPanel != null)
                lossPanel.SetActive(false); // NO MORE MOVES wala panel chhupao
            watchAdPanel.SetActive(true);
            return;
        }

        ReplayLevel();
    }

    private void ReplayLevel()
    {
        // Flag set karo taake reload hone par tutorial panel skip ho
        PlayerPrefs.SetInt(SkipTutorialKey, 1);
        PlayerPrefs.Save();

        SceneManager.LoadScene(gameSceneName);
    }

    /// <summary>
    /// "watch ad button" OnClick(). Abhi koi ad nahi, bas level restart hota hai.
    /// (Start() mein ye khud button pe lag jata hai, Inspector mein wire karna zaroori nahi.)
    /// </summary>
    public void OnWatchAdPressed()
    {
        // Abhi koi ad nahi: Watch Ad dabane par panel band karo aur level restart karo
        if (watchAdPanel != null)
            watchAdPanel.SetActive(false);
        ReplayLevel();
    }

    private void SetupWatchAdPanel()
    {
        if (watchAdPanel == null)
            watchAdPanel = FindInScene("Watch Ad");
        if (watchAdPanel == null) return;

        if (lossPanel == null && watchAdPanel.transform.parent != null)
        {
            Transform t = watchAdPanel.transform.parent.Find("loss panel");
            if (t != null) lossPanel = t.gameObject;
        }

        if (watchAdButton == null)
        {
            foreach (Button b in watchAdPanel.GetComponentsInChildren<Button>(true))
            {
                if (b.name.ToLower().Contains("watch ad"))
                {
                    watchAdButton = b;
                    break;
                }
            }
        }

        if (watchAdButton != null)
        {
            watchAdButton.onClick.RemoveListener(OnWatchAdPressed);
            watchAdButton.onClick.AddListener(OnWatchAdPressed);
        }

        // Shuru mein panel chhupa rahe; sirf Retry dabane par khule
        watchAdPanel.SetActive(false);
    }

    private static GameObject FindInScene(string objectName)
    {
        Scene scene = SceneManager.GetActiveScene();
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == objectName)
                    return t.gameObject;
            }
        }
        return null;
    }
}
