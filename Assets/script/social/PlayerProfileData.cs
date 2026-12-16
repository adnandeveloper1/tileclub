using System;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Player ki profile ka data (naam, avatar, country, stats). Sab PlayerPrefs mein save hota hai.
/// Wisdom / coins / levels GameManager se aate hain, yahan sirf profile wali cheezein hain.
///
/// "Games played" khud count hota hai: jab bhi koi level scene (lvl1, lvl2 ...) load ho, +1.
/// Kisi scene mein kuch lagane ki zaroorat nahi.
/// </summary>
public static class PlayerProfileData
{
    private const string NicknameKey = "Profile_Nickname";
    private const string AvatarKey = "Profile_Avatar";
    private const string FirstPlayKey = "Profile_FirstPlayUtc";
    private const string GamesPlayedKey = "Profile_GamesPlayed";
    private const string MonthKey = "Profile_MonthKey";
    private const string MonthBaseWisdomKey = "Profile_MonthBaseWisdom";

    public const int MaxNicknameLength = 14;

    /// <summary>Naam, avatar ya stats badlen to ye event chalta hai (Home ka avatar button refresh hota hai).</summary>
    public static event Action OnProfileChanged;

    private static readonly Regex LevelSceneRegex = new Regex(@"^lvl\d+$", RegexOptions.IgnoreCase);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap()
    {
        // Pehli baar game khuli: "Playing since" ki date save karo
        if (!PlayerPrefs.HasKey(FirstPlayKey))
        {
            PlayerPrefs.SetString(FirstPlayKey, DateTime.UtcNow.Ticks.ToString());
            PlayerPrefs.Save();
        }

        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (LevelSceneRegex.IsMatch(scene.name))
        {
            PlayerPrefs.SetInt(GamesPlayedKey, GamesPlayed + 1);
            PlayerPrefs.Save();
        }
    }

    // ---------------- Naam ----------------

    public static string Nickname
    {
        get
        {
            string n = PlayerPrefs.GetString(NicknameKey, "");
            if (string.IsNullOrWhiteSpace(n))
            {
                // Pehli baar: "Player1234" jaisa random naam
                n = "Player" + UnityEngine.Random.Range(1000, 9999);
                PlayerPrefs.SetString(NicknameKey, n);
                PlayerPrefs.Save();
            }
            return n;
        }
    }

    public static string CleanNickname(string raw)
    {
        if (raw == null) return "";
        string n = raw.Replace("\n", " ").Replace("\r", " ").Trim();
        if (n.Length > MaxNicknameLength) n = n.Substring(0, MaxNicknameLength).Trim();
        return n;
    }

    // ---------------- Avatar ----------------

    /// <summary>Avatar list mein kaunsa number chuna hai.</summary>
    public static int AvatarIndex => Mathf.Max(0, PlayerPrefs.GetInt(AvatarKey, 0));

    /// <summary>EDIT popup ka CONFIRM: naam aur avatar dono save.</summary>
    public static void Save(string nickname, int avatarIndex)
    {
        string clean = CleanNickname(nickname);
        if (!string.IsNullOrEmpty(clean))
            PlayerPrefs.SetString(NicknameKey, clean);
        PlayerPrefs.SetInt(AvatarKey, Mathf.Max(0, avatarIndex));
        PlayerPrefs.Save();
        OnProfileChanged?.Invoke();
    }

    // ---------------- Stats ----------------

    public static int GamesPlayed => PlayerPrefs.GetInt(GamesPlayedKey, 0);

    public static DateTime FirstPlayUtc
    {
        get
        {
            string s = PlayerPrefs.GetString(FirstPlayKey, "");
            if (long.TryParse(s, out long ticks) && ticks > 0 && ticks < DateTime.MaxValue.Ticks)
                return new DateTime(ticks, DateTimeKind.Utc);
            return DateTime.UtcNow;
        }
    }

    public static int DaysPlaying => Mathf.Max(0, (int)(DateTime.UtcNow - FirstPlayUtc).TotalDays);

    public static int Wisdom => GameManager.Instance != null ? GameManager.Instance.Wisdom : PlayerPrefs.GetInt("PlayerWisdom", 83);
    public static int Coins => GameManager.Instance != null ? GameManager.Instance.Coins : PlayerPrefs.GetInt("PlayerCoins", 0);

    /// <summary>Kitne levels pehli baar poore kiye (GameManager ka last rewarded level).</summary>
    public static int LevelsCompleted => GameManager.Instance != null
        ? GameManager.Instance.LastRewardedLevel
        : PlayerPrefs.GetInt("LastRewardedWisdomLevel", 0);

    /// <summary>
    /// Is mahine kitni wisdom kamayi ("This month" leaderboard ke liye).
    /// Har naye mahine ke pehle din wisdom ka "start" note hota hai, phir farq ginte hain.
    /// </summary>
    public static int WisdomThisMonth
    {
        get
        {
            string month = DateTime.UtcNow.ToString("yyyyMM");
            int wisdom = Wisdom;
            if (PlayerPrefs.GetString(MonthKey, "") != month)
            {
                PlayerPrefs.SetString(MonthKey, month);
                PlayerPrefs.SetInt(MonthBaseWisdomKey, wisdom);
                PlayerPrefs.Save();
            }
            int baseWisdom = PlayerPrefs.GetInt(MonthBaseWisdomKey, wisdom);
            if (baseWisdom > wisdom)
            {
                // Progress reset ho gaya: start dobara set karo
                PlayerPrefs.SetInt(MonthBaseWisdomKey, wisdom);
                baseWisdom = wisdom;
            }
            return wisdom - baseWisdom;
        }
    }

    // ---------------- Country ----------------

    private static string cachedCountryCode;

    /// <summary>
    /// Player ki asli country (PK, IN, US ...). Pehle SIM / mobile network ki country dekhte hain
    /// (ye wahi hai jahan player waqai hai), phir phone ki language wali country (jo aksar
    /// "English (United Kingdom)" jaisi hoti hai, is liye usay aakhir mein rakha).
    /// </summary>
    public static string CountryCode
    {
        get
        {
            if (!string.IsNullOrEmpty(cachedCountryCode)) return cachedCountryCode;
            string code = "";
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var tm = activity.Call<AndroidJavaObject>("getSystemService", "phone"))
                {
                    if (tm != null)
                    {
                        code = tm.Call<string>("getNetworkCountryIso");          // mobile network (asli jagah)
                        if (string.IsNullOrEmpty(code)) code = tm.Call<string>("getSimCountryIso"); // SIM card
                    }
                }
            }
            catch (Exception) { code = ""; }

            if (string.IsNullOrEmpty(code))
            {
                try
                {
                    using (var locale = new AndroidJavaClass("java.util.Locale"))
                    using (var def = locale.CallStatic<AndroidJavaObject>("getDefault"))
                        code = def.Call<string>("getCountry");
                }
                catch (Exception) { code = ""; }
            }
#endif
            if (string.IsNullOrEmpty(code))
            {
                try { code = System.Globalization.RegionInfo.CurrentRegion.TwoLetterISORegionName; }
                catch (Exception) { code = ""; }
            }
            if (string.IsNullOrEmpty(code) || code.Length != 2) code = "PK";
            cachedCountryCode = code.ToUpperInvariant();
            return cachedCountryCode;
        }
    }

    public static string CountryName
    {
        get
        {
            switch (CountryCode)
            {
                case "PK": return "Pakistan";
                case "IN": return "India";
                case "BD": return "Bangladesh";
                case "AE": return "UAE";
                case "SA": return "Saudi Arabia";
                case "TR": return "Turkey";
                case "MY": return "Malaysia";
                case "ID": return "Indonesia";
                case "US": return "United States";
                case "GB": return "United Kingdom";
                case "CA": return "Canada";
                case "AU": return "Australia";
                case "DE": return "Germany";
                case "FR": return "France";
                case "ES": return "Spain";
                case "BR": return "Brazil";
                case "RU": return "Russia";
                case "JP": return "Japan";
                case "CN": return "China";
                case "EG": return "Egypt";
                case "QA": return "Qatar";
                case "KW": return "Kuwait";
                case "OM": return "Oman";
            }
            try { return new System.Globalization.RegionInfo(CountryCode).EnglishName; }
            catch (Exception) { return CountryCode; }
        }
    }

    public static bool IsOnline => Application.internetReachability != NetworkReachability.NotReachable;
}
