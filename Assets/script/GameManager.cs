using System;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Central singleton. Ek hi GameObject pe laga do (e.g. Home scene mein "GameManager" naam ka empty object),
/// aur DontDestroyOnLoad ki wajah se ye har scene mein persist karega.
/// Coins, Sound, Level Progress aur Chest Reward teeno yahin se control hote hain.
/// </summary>
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    private const string HighestUnlockedLevelKey = "HighestUnlockedLevel";
    private const string CurrentLevelNumberKey = "CurrentLevelNumber";
    private const string CoinsKey = "PlayerCoins";
    private const string WisdomKey = "PlayerWisdom";
    private const string PreviousWisdomKey = "PreviousPlayerWisdom";
    private const string LastRewardedLevelKey = "LastRewardedWisdomLevel";
    private const string LastRewardedCoinLevelKey = "LastRewardedCoinLevel";
    private const string SoundMutedKey = "SoundMuted";
    private const string LastChestRewardedLevelKey = "LastChestRewardedLevel";
    private const string PendingChestLevelKey = "PendingChestLevel";
    private const string PendingChestCoinsKey = "PendingChestCoins";
    private const string HintsLeftKey = "HintsLeft";
    private const string UndosLeftKey = "UndosLeft";
    private const string RefillEndKey = "BoosterRefillEndUtc";          // purana (dono ka ek) timer, sirf migration ke liye
    private const string HintRefillEndKey = "HintRefillEndUtc";
    private const string UndoRefillEndKey = "UndoRefillEndUtc";
    private const string PendingChestCoinsClaimedKey = "PendingChestCoinsClaimed";
    private const string PendingLevelSceneKey = "PendingLevelScene";
    private const int InitialWisdom = 83;

    public int Coins { get; private set; }
    public int Wisdom { get; private set; }
    public int PreviousWisdom { get; private set; }
    public int LastRewardedLevel { get; private set; }
    public int LastRewardedCoinLevel { get; private set; }
    public bool IsSoundMuted { get; private set; }
    public int HighestUnlockedLevel { get; private set; }

    /// <summary>Aakhri level jiska chest reward mil chuka hai (claim ho chuka).</summary>
    public int LastChestRewardedLevel { get; private set; }
    /// <summary>Jis level ka chest reward abhi milna baaki hai (0 = koi nahi).</summary>
    public int PendingChestLevel { get; private set; }
    /// <summary>Chest se milne wale coins jo abhi claim nahi hue.</summary>
    public int PendingChestCoins { get; private set; }
    public int PendingChestCoinsClaimed { get; private set; }
    public bool HasPendingChestReward => PendingChestLevel > 0 && PendingChestCoins > PendingChestCoinsClaimed;
    public int HintsLeft { get; private set; }
    public int UndosLeft { get; private set; }
    // Hint aur Undo ke alag alag timer. Jo booster 0 hota hai sirf usi ka timer chalta hai.
    public bool IsHintRefillRunning { get; private set; }
    public bool IsUndoRefillRunning { get; private set; }
    private DateTime hintRefillEndUtc;
    private DateTime undoRefillEndUtc;

    /// <summary>Hint timer mein kitne second baqi hain (na chal raha ho to 0).</summary>
    public float HintRefillRemainingSeconds =>
        IsHintRefillRunning ? Mathf.Max(0f, (float)(hintRefillEndUtc - DateTime.UtcNow).TotalSeconds) : 0f;
    /// <summary>Undo timer mein kitne second baqi hain (na chal raha ho to 0).</summary>
    public float UndoRefillRemainingSeconds =>
        IsUndoRefillRunning ? Mathf.Max(0f, (float)(undoRefillEndUtc - DateTime.UtcNow).TotalSeconds) : 0f;

    /// <summary>Koi bhi ek timer chal raha ho (purane code ke liye).</summary>
    public bool IsRefillRunning => IsHintRefillRunning || IsUndoRefillRunning;
    /// <summary>Jo timer pehle khatam hoga uske second (purane code ke liye).</summary>
    public float RefillRemainingSeconds =>
        IsHintRefillRunning && IsUndoRefillRunning ? Mathf.Min(HintRefillRemainingSeconds, UndoRefillRemainingSeconds)
        : IsHintRefillRunning ? HintRefillRemainingSeconds : UndoRefillRemainingSeconds;

    [Header("Hint / Undo refill")]
    [SerializeField] private int maxHints = 3;
    [SerializeField] private int maxUndos = 3;
    [Tooltip("Hint 0 ho to itne minute baad sirf Hint full hoga; Undo 0 ho to sirf Undo (dono ka alag timer).")]
    [SerializeField] private float refillMinutes = 24f;
    private string PendingLevelScene { get; set; }

    [Header("Wisdom reward per level")]
    [SerializeField] private int[] wisdomRewardsByLevel = { 13, 6 };

    [Header("Coin reward per level")]
    [Tooltip("Level 1 ka reward pehle number par, level 2 ka doosre number par, and so on. Last value baqi levels ke liye reuse hogi.")]
    [SerializeField] private int[] coinRewardsByLevel = { 0 };

    [Header("Chest reward (har N levels ke baad)")]
    [Tooltip("Itne levels poore hone par chest reward scene aayega (4 = level 4, 8, 12...).")]
    [SerializeField] private int levelsPerReward = 4;
    [Tooltip("Pehle chest (level 4) ke coins pehle number par, doosre chest (level 8) ke doosre par, and so on. Last value baqi chests ke liye reuse hogi.")]
    [SerializeField] private int[] chestRewardCoins = { 200 };
    [Tooltip("Har chest ke saath kitne free Hint / Undo milenge.")]
    [SerializeField] private int chestBonusHints = 1;
    [SerializeField] private int chestBonusUndos = 1;
    [SerializeField] private string rewardSceneName = "reward1";
    [SerializeField] private string homeSceneName = "Home";

    /// <summary>The level the player is currently on / most recently completed. Used for things like the reward-bar portion calculation.</summary>
    public int CurrentLevelNumber { get; private set; }

    public event Action<int> OnCoinsChanged;
    public event Action<int> OnWisdomChanged;
    public event Action<bool> OnSoundToggled;
    public event Action<int> OnLevelUnlocked;
    public event Action<int> OnCurrentLevelChanged;
    public event Action OnBoostersChanged;

    private void Awake()
    {
        // Agar scene reload hone pe dusra GameManager aa jaye to usse hata do (singleton).
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        if (wisdomRewardsByLevel == null || wisdomRewardsByLevel.Length == 0)
            wisdomRewardsByLevel = new[] { 13, 6 };

        if (coinRewardsByLevel == null || coinRewardsByLevel.Length == 0)
            coinRewardsByLevel = new[] { 0 };

        if (chestRewardCoins == null || chestRewardCoins.Length == 0)
            chestRewardCoins = new[] { 200 };

        LoadAll();
    }

    private void LoadAll()
    {
        HighestUnlockedLevel = PlayerPrefs.GetInt(HighestUnlockedLevelKey, 1);
        CurrentLevelNumber = PlayerPrefs.GetInt(CurrentLevelNumberKey, 1);
        Coins = PlayerPrefs.GetInt(CoinsKey, 0);
        Wisdom = PlayerPrefs.GetInt(WisdomKey, InitialWisdom);
        PreviousWisdom = PlayerPrefs.GetInt(PreviousWisdomKey, Wisdom);
        LastRewardedLevel = PlayerPrefs.GetInt(LastRewardedLevelKey, 0);
        LastRewardedCoinLevel = PlayerPrefs.GetInt(LastRewardedCoinLevelKey, 0);
        IsSoundMuted = PlayerPrefs.GetInt(SoundMutedKey, 0) == 1;
        LastChestRewardedLevel = PlayerPrefs.GetInt(LastChestRewardedLevelKey, 0);
        PendingChestLevel = PlayerPrefs.GetInt(PendingChestLevelKey, 0);
        PendingChestCoins = PlayerPrefs.GetInt(PendingChestCoinsKey, 0);
        PendingChestCoinsClaimed = PlayerPrefs.GetInt(PendingChestCoinsClaimedKey, 0);
        PendingLevelScene = PlayerPrefs.GetString(PendingLevelSceneKey, string.Empty);
        HintsLeft = Mathf.Clamp(PlayerPrefs.GetInt(HintsLeftKey, maxHints), 0, maxHints);
        UndosLeft = Mathf.Clamp(PlayerPrefs.GetInt(UndosLeftKey, maxUndos), 0, maxUndos);
        LoadRefillTimer();
        AudioListener.volume = IsSoundMuted ? 0f : 1f;
    }
    private void Update()
{
    if (IsRefillRunning) CheckRefill();
}

/// <summary>Hint use karo. false = koi hint nahi bacha.</summary>
public bool UseHint()
{
    if (HintsLeft <= 0) return false;
    HintsLeft--;
    AfterBoosterUsed();
    return true;
}

/// <summary>Undo use karo. false = koi undo nahi bacha.</summary>
public bool UseUndo()
{
    if (UndosLeft <= 0) return false;
    UndosLeft--;
    AfterBoosterUsed();
    return true;
}

private void AfterBoosterUsed()
{
    PlayerPrefs.SetInt(HintsLeftKey, HintsLeft);
    PlayerPrefs.SetInt(UndosLeftKey, UndosLeft);

    // Sirf wahi timer shuru ho jo booster 0 hua hai
    if (HintsLeft <= 0 && !IsHintRefillRunning) StartHintTimer();
    if (UndosLeft <= 0 && !IsUndoRefillRunning) StartUndoTimer();

    PlayerPrefs.Save();
    OnBoostersChanged?.Invoke();
}

private void StartHintTimer()
{
    hintRefillEndUtc = DateTime.UtcNow.AddMinutes(refillMinutes);
    IsHintRefillRunning = true;
    PlayerPrefs.SetString(HintRefillEndKey, hintRefillEndUtc.Ticks.ToString());
}

private void StartUndoTimer()
{
    undoRefillEndUtc = DateTime.UtcNow.AddMinutes(refillMinutes);
    IsUndoRefillRunning = true;
    PlayerPrefs.SetString(UndoRefillEndKey, undoRefillEndUtc.Ticks.ToString());
}

private bool LoadTimer(string key, out DateTime endUtc)
{
    endUtc = default;
    string saved = PlayerPrefs.GetString(key, "");
    if (string.IsNullOrEmpty(saved) || !long.TryParse(saved, out long ticks)
        || ticks <= DateTime.MinValue.Ticks || ticks >= DateTime.MaxValue.Ticks)
        return false;

    endUtc = new DateTime(ticks, DateTimeKind.Utc);

    // Phone ki clock peeche kar di ho to timer poore waqt se zyada nahi ho sakta
    double maxSeconds = refillMinutes * 60.0;
    if ((endUtc - DateTime.UtcNow).TotalSeconds > maxSeconds)
    {
        endUtc = DateTime.UtcNow.AddSeconds(maxSeconds);
        PlayerPrefs.SetString(key, endUtc.Ticks.ToString());
    }
    return true;
}

private void LoadRefillTimer()
{
    // Purane version ka ek hi timer save tha: usay jo booster 0 hai usko de do
    if (PlayerPrefs.HasKey(RefillEndKey))
    {
        string old = PlayerPrefs.GetString(RefillEndKey, "");
        if (HintsLeft <= 0 && !PlayerPrefs.HasKey(HintRefillEndKey)) PlayerPrefs.SetString(HintRefillEndKey, old);
        if (UndosLeft <= 0 && !PlayerPrefs.HasKey(UndoRefillEndKey)) PlayerPrefs.SetString(UndoRefillEndKey, old);
        PlayerPrefs.DeleteKey(RefillEndKey);
    }

    IsHintRefillRunning = LoadTimer(HintRefillEndKey, out hintRefillEndUtc);
    IsUndoRefillRunning = LoadTimer(UndoRefillEndKey, out undoRefillEndUtc);

    // safety: booster 0 hai lekin timer save nahi tha
    if (HintsLeft <= 0 && !IsHintRefillRunning) StartHintTimer();
    if (UndosLeft <= 0 && !IsUndoRefillRunning) StartUndoTimer();

    PlayerPrefs.Save();
    CheckRefill();   // game band thi aur waqt poora ho chuka ho to foran refill
}

private void CheckRefill()
{
    bool changed = false;
    DateTime now = DateTime.UtcNow;

    if (IsHintRefillRunning && now >= hintRefillEndUtc)
    {
        HintsLeft = maxHints;
        IsHintRefillRunning = false;
        PlayerPrefs.SetInt(HintsLeftKey, HintsLeft);
        PlayerPrefs.DeleteKey(HintRefillEndKey);
        changed = true;
    }

    if (IsUndoRefillRunning && now >= undoRefillEndUtc)
    {
        UndosLeft = maxUndos;
        IsUndoRefillRunning = false;
        PlayerPrefs.SetInt(UndosLeftKey, UndosLeft);
        PlayerPrefs.DeleteKey(UndoRefillEndKey);
        changed = true;
    }

    if (!changed) return;
    PlayerPrefs.Save();
    OnBoostersChanged?.Invoke();
}

    // ---------------- Level Progress ----------------

    public int GetHighestUnlockedLevel() => HighestUnlockedLevel;

    public int GetCurrentLevelNumber() => CurrentLevelNumber;

    public void UnlockLevel(int levelNumber)
    {
        if (levelNumber > HighestUnlockedLevel)
        {
            HighestUnlockedLevel = levelNumber;
            PlayerPrefs.SetInt(HighestUnlockedLevelKey, HighestUnlockedLevel);
            PlayerPrefs.Save();
            OnLevelUnlocked?.Invoke(HighestUnlockedLevel);
        }
    }

    /// <summary>Saves which level the player is currently on / just completed. Call this any time it changes (e.g. picking a level from the map, or right when a level completes).</summary>
    public void SetCurrentLevel(int levelNumber)
    {
        if (levelNumber == CurrentLevelNumber) return;

        CurrentLevelNumber = levelNumber;
        PlayerPrefs.SetInt(CurrentLevelNumberKey, CurrentLevelNumber);
        PlayerPrefs.Save();
        OnCurrentLevelChanged?.Invoke(CurrentLevelNumber);
    }

    /// <summary>Level complete hone pe call karo — current level save hota hai, agla level automatically unlock ho jayega.</summary>
    public void CompleteLevel(int completedLevelNumber)
    {
        if (completedLevelNumber > CurrentLevelNumber)
            SetCurrentLevel(completedLevelNumber);

        UnlockLevel(completedLevelNumber + 1);
        TryQueueChestReward(completedLevelNumber);
    }

    // ---------------- Wisdom ----------------

    /// <summary>Adds wisdom, stores the value from before the reward, and saves both totals.</summary>
    public int AddWisdom(int amount)
    {
        PreviousWisdom = Wisdom;
        PlayerPrefs.SetInt(PreviousWisdomKey, PreviousWisdom);

        if (amount == 0)
        {
            PlayerPrefs.Save();
            return Wisdom;
        }

        Wisdom = Mathf.Max(0, Wisdom + amount);
        PlayerPrefs.SetInt(WisdomKey, Wisdom);
        PlayerPrefs.Save();
        OnWisdomChanged?.Invoke(Wisdom);
        return Wisdom;
    }

    /// <summary>Rewards wisdom only the first time a level is completed.</summary>
    public bool TryAwardWisdomForLevel(int levelNumber, out int wisdomBefore, out int wisdomAfter)
    {
        wisdomBefore = Wisdom;
        wisdomAfter = Wisdom;

        if (levelNumber <= 0 || levelNumber <= LastRewardedLevel)
            return false;

        int reward = GetWisdomReward(levelNumber);
        PreviousWisdom = Wisdom;
        Wisdom = Mathf.Max(0, Wisdom + reward);
        LastRewardedLevel = levelNumber;

        PlayerPrefs.SetInt(PreviousWisdomKey, PreviousWisdom);
        PlayerPrefs.SetInt(WisdomKey, Wisdom);
        PlayerPrefs.SetInt(LastRewardedLevelKey, LastRewardedLevel);
        PlayerPrefs.Save();

        wisdomAfter = Wisdom;
        OnWisdomChanged?.Invoke(Wisdom);
        return true;
    }

    private int GetWisdomReward(int levelNumber)
    {
        if (wisdomRewardsByLevel == null || wisdomRewardsByLevel.Length == 0)
            return 0;

        int rewardIndex = Mathf.Min(levelNumber - 1, wisdomRewardsByLevel.Length - 1);
        return Mathf.Max(0, wisdomRewardsByLevel[rewardIndex]);
    }

    // ---------------- Coins ----------------

    public void AddCoins(int amount)
    {
        if (amount == 0) return;
        Coins = Mathf.Max(0, Coins + amount);
        PlayerPrefs.SetInt(CoinsKey, Coins);
        PlayerPrefs.Save();
        OnCoinsChanged?.Invoke(Coins);
    }

    /// <summary>Rewards coins only the first time a level is completed.</summary>
    public bool TryAwardCoinsForLevel(int levelNumber, out int coinsBefore, out int coinsAfter)
    {
        coinsBefore = Coins;
        coinsAfter = Coins;

        if (levelNumber <= 0 || levelNumber <= LastRewardedCoinLevel)
            return false;

        int reward = GetCoinReward(levelNumber);
        Coins = Mathf.Max(0, Coins + reward);
        LastRewardedCoinLevel = levelNumber;

        PlayerPrefs.SetInt(CoinsKey, Coins);
        PlayerPrefs.SetInt(LastRewardedCoinLevelKey, LastRewardedCoinLevel);
        PlayerPrefs.Save();

        coinsAfter = Coins;
        OnCoinsChanged?.Invoke(Coins);
        return true;
    }

    private int GetCoinReward(int levelNumber)
    {
        if (coinRewardsByLevel == null || coinRewardsByLevel.Length == 0)
            return 0;

        int rewardIndex = Mathf.Min(levelNumber - 1, coinRewardsByLevel.Length - 1);
        return Mathf.Max(0, coinRewardsByLevel[rewardIndex]);
    }

    /// <returns>true agar spend ho gaye, false agar coins kam the.</returns>
    public bool SpendCoins(int amount)
    {
        if (amount <= 0 || Coins < amount) return false;
        Coins -= amount;
        PlayerPrefs.SetInt(CoinsKey, Coins);
        PlayerPrefs.Save();
        OnCoinsChanged?.Invoke(Coins);
        return true;
    }

    // ---------------- Chest Reward (har N levels ke baad) ----------------

    /// <summary>
    /// Level win par (level ke normal coins milne ke BAAD) call karo.
    /// Agar ye level chest reward wala hai (4, 8, 12...) aur pehle nahi mila, to reward "pending" ban jata hai.
    /// Coins abhi add NAHI hote, isliye win panel mein sirf level ke coins dikhte hain.
    /// </summary>
    /// <returns>true agar is level ke baad chest reward aana hai.</returns>
    public bool TryQueueChestReward(int levelNumber)
    {
        if (levelsPerReward <= 0 || levelNumber <= 0) return false;
        if (levelNumber % levelsPerReward != 0) return false;
        if (levelNumber <= LastChestRewardedLevel) return false;   // pehle mil chuka

        int amount = GetChestReward(levelNumber);
        if (amount <= 0) return false;

        if (PendingChestLevel == levelNumber && PendingChestCoins > PendingChestCoinsClaimed)
            return true;

        PendingChestLevel = levelNumber;
        PendingChestCoins = amount;
        PendingChestCoinsClaimed = 0;
        PlayerPrefs.SetInt(PendingChestLevelKey, PendingChestLevel);
        PlayerPrefs.SetInt(PendingChestCoinsKey, PendingChestCoins);
        PlayerPrefs.SetInt(PendingChestCoinsClaimedKey, PendingChestCoinsClaimed);
        PlayerPrefs.Save();
        return true;
    }

    /// <summary>
    /// Reward scene ki animation khatam hone par call karo.
    /// Pending chest coins, level ke coins ke saath jama ho jate hain (Coins = level coins + chest coins).
    /// </summary>
    public void ClaimChestReward()
    {
        if (!HasPendingChestReward) return;

        ClaimChestRewardCoins(PendingChestCoins);
    }

    public void ClaimChestRewardCoins(int totalClaimed)
    {
        if (!HasPendingChestReward) return;

        int targetClaimed = Mathf.Clamp(totalClaimed, PendingChestCoinsClaimed, PendingChestCoins);
        int newlyClaimed = targetClaimed - PendingChestCoinsClaimed;
        if (newlyClaimed <= 0) return;

        Coins = Mathf.Max(0, Coins + newlyClaimed);
        PendingChestCoinsClaimed = targetClaimed;

        PlayerPrefs.SetInt(CoinsKey, Coins);
        if (PendingChestCoinsClaimed >= PendingChestCoins)
        {
            GiveChestBoosters();
            LastChestRewardedLevel = PendingChestLevel;
            PendingChestLevel = 0;
            PendingChestCoins = 0;
            PendingChestCoinsClaimed = 0;
            PlayerPrefs.SetInt(LastChestRewardedLevelKey, LastChestRewardedLevel);
            PlayerPrefs.SetInt(PendingChestLevelKey, 0);
            PlayerPrefs.SetInt(PendingChestCoinsKey, 0);
            PlayerPrefs.SetInt(PendingChestCoinsClaimedKey, 0);
        }
        else
        {
            PlayerPrefs.SetInt(PendingChestCoinsClaimedKey, PendingChestCoinsClaimed);
        }

        PlayerPrefs.Save();
        OnCoinsChanged?.Invoke(Coins);
    }

    /// <summary>Har chest ke saath 1 free Hint aur 1 free Undo (max limit tak).</summary>
    private void GiveChestBoosters()
    {
        HintsLeft = Mathf.Min(maxHints, HintsLeft + chestBonusHints);
        UndosLeft = Mathf.Min(maxUndos, UndosLeft + chestBonusUndos);
        PlayerPrefs.SetInt(HintsLeftKey, HintsLeft);
        PlayerPrefs.SetInt(UndosLeftKey, UndosLeft);
        OnBoostersChanged?.Invoke();
    }

    private int GetChestReward(int levelNumber)
    {
        if (chestRewardCoins == null || chestRewardCoins.Length == 0 || levelsPerReward <= 0)
            return 0;

        int chestNumber = levelNumber / levelsPerReward;                     // level 4 -> 1, level 8 -> 2
        int index = Mathf.Min(chestNumber - 1, chestRewardCoins.Length - 1);
        return Mathf.Max(0, chestRewardCoins[index]);
    }

    /// <summary>
    /// Level khatam hone ke baad kahan jana hai: chest reward pending ho to reward scene, warna Home.
    /// Level complete ke "Continue / Home" button ya LevelCompleteHandler se ye call karo.
    /// </summary>
    public void LoadSceneAfterLevel()
    {
        if (HasPendingChestReward && !string.IsNullOrEmpty(rewardSceneName))
            SceneManager.LoadScene(rewardSceneName);
        else
            SceneManager.LoadScene(homeSceneName);
    }

    public void LoadLevelOrShowReward(string levelSceneName)
    {
        if (string.IsNullOrEmpty(levelSceneName))
        {
            Debug.LogError("GameManager: level scene name is empty.");
            return;
        }

        if (HasPendingChestReward && !string.IsNullOrEmpty(rewardSceneName))
        {
            PendingLevelScene = levelSceneName;
            PlayerPrefs.SetString(PendingLevelSceneKey, PendingLevelScene);
            PlayerPrefs.Save();
            SceneManager.LoadScene(rewardSceneName);
            return;
        }

        SceneManager.LoadScene(levelSceneName);
    }

    public void ContinueAfterChestReward()
    {
        string levelSceneName = PendingLevelScene;
        PendingLevelScene = string.Empty;
        PlayerPrefs.DeleteKey(PendingLevelSceneKey);
        PlayerPrefs.Save();

        if (!string.IsNullOrEmpty(levelSceneName))
            SceneManager.LoadScene(levelSceneName);
        else
            LoadHomeScene();
    }

    public void LoadHomeScene() => SceneManager.LoadScene(homeSceneName);

    // ---------------- Sound ----------------

    public void SetSoundMuted(bool muted)
    {
        IsSoundMuted = muted;
        PlayerPrefs.SetInt(SoundMutedKey, muted ? 1 : 0);
        PlayerPrefs.Save();
        AudioListener.volume = muted ? 0f : 1f;
        OnSoundToggled?.Invoke(muted);
    }

    public void ToggleSound() => SetSoundMuted(!IsSoundMuted);

    // ---------------- Reset ----------------

    /// <summary>Poori game ko fresh-install state par le aata hai.
    /// Coins 0, Wisdom 83 (InitialWisdom), Level 1 start, sirf Level 1 unlocked, chest rewards bhi reset.</summary>
    public void ResetAllProgress(bool keepSoundSetting = true)
    {
        bool wasMuted = IsSoundMuted;

        PlayerPrefs.DeleteAll();

        Coins = 0;
        Wisdom = InitialWisdom;
        PreviousWisdom = InitialWisdom;
        LastRewardedLevel = 0;
        LastRewardedCoinLevel = 0;
        LastChestRewardedLevel = 0;
        PendingChestLevel = 0;
        PendingChestCoins = 0;
        HintsLeft = maxHints;
        UndosLeft = maxUndos;
        IsHintRefillRunning = false;
        IsUndoRefillRunning = false;
        PendingChestCoinsClaimed = 0;
        PendingLevelScene = string.Empty;
        HighestUnlockedLevel = 1;
        CurrentLevelNumber = 1;
        IsSoundMuted = keepSoundSetting ? wasMuted : false;

        PlayerPrefs.SetInt(HighestUnlockedLevelKey, HighestUnlockedLevel);
        PlayerPrefs.SetInt(CurrentLevelNumberKey, CurrentLevelNumber);
        PlayerPrefs.SetInt(CoinsKey, Coins);
        PlayerPrefs.SetInt(WisdomKey, Wisdom);
        PlayerPrefs.SetInt(PreviousWisdomKey, PreviousWisdom);
        PlayerPrefs.SetInt(LastRewardedLevelKey, LastRewardedLevel);
        PlayerPrefs.SetInt(LastRewardedCoinLevelKey, LastRewardedCoinLevel);
        PlayerPrefs.SetInt(LastChestRewardedLevelKey, 0);
        PlayerPrefs.SetInt(PendingChestLevelKey, 0);
        PlayerPrefs.SetInt(PendingChestCoinsKey, 0);
        PlayerPrefs.SetInt(PendingChestCoinsClaimedKey, 0);
        PlayerPrefs.DeleteKey(PendingLevelSceneKey);
        PlayerPrefs.SetInt(HintsLeftKey, HintsLeft);
        PlayerPrefs.SetInt(UndosLeftKey, UndosLeft);
        PlayerPrefs.SetInt(SoundMutedKey, IsSoundMuted ? 1 : 0);
        PlayerPrefs.Save();

        AudioListener.volume = IsSoundMuted ? 0f : 1f;
        
        OnBoostersChanged?.Invoke();
        OnCoinsChanged?.Invoke(Coins);
        OnWisdomChanged?.Invoke(Wisdom);
        OnCurrentLevelChanged?.Invoke(CurrentLevelNumber);
        OnSoundToggled?.Invoke(IsSoundMuted);
    }
}