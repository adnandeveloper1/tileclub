using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Core.Environments;
using Unity.Services.Leaderboards;
using UnityEngine;
using UnityEngine.SceneManagement;
using UgsEntry = Unity.Services.Leaderboards.Models.LeaderboardEntry;

/// <summary>
/// Online leaderboard (Unity Gaming Services). Dashboard par 2 boards bane hain:
///   wisdom_alltime  = total wisdom (kabhi reset nahi)
///   wisdom_monthly  = is mahine ki wisdom (har mahine 1 tareekh ko reset)
/// Player chupke se "anonymous" login hota hai (koi form nahi). Naam, avatar aur country score ke
/// saath "metadata" mein jaate hain. Region tab = World list mein se apni country wale players.
/// Internet na ho ya login fail ho to purana offline (bots wala) leaderboard dikhata hai.
/// </summary>
public class UgsLeaderboardProvider : ILeaderboardProvider
{
    public const string AllTimeId = "wisdom_alltime";
    public const string MonthlyId = "wisdom_monthly";
    private const string EnvironmentName = "production";
    private const int FetchLimit = 200; // Region filter ke liye World ke top 200 lete hain

    // Dummy players: kitne, aur kab tak. Asli players itne ho jayen to dummy band.
    private const int RealPlayersEnough = 50;
    private const int WorldBots = 15, RegionBots = 8;
    private const int WorldAllTimeTop = 420, RegionAllTimeTop = 300, WorldMonthTop = 120, RegionMonthTop = 80;

    private static UgsLeaderboardProvider instance;
    private static Task<bool> initTask;
    private readonly LocalLeaderboardProvider offline = new LocalLeaderboardProvider();

    [Serializable]
    private class Meta { public string n; public int a; public string c; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Install()
    {
        if (instance != null) return;
        instance = new UgsLeaderboardProvider();
        LeaderboardService.Provider = instance;
        SceneManager.sceneLoaded += (scene, mode) =>
        {
            if (scene.name == "Home") _ = instance.SubmitAsync();
        };
        _ = instance.SubmitAsync();
    }

    private static Task<bool> EnsureSignedIn()
    {
        if (initTask == null || (initTask.IsCompleted && !initTask.Result))
            initTask = InitAsync();
        return initTask;
    }

    private static async Task<bool> InitAsync()
    {
        if (!PlayerProfileData.IsOnline) return false;
        try
        {
            if (UnityServices.State == ServicesInitializationState.Uninitialized)
            {
                var options = new InitializationOptions().SetEnvironmentName(EnvironmentName);
                await UnityServices.InitializeAsync(options);
            }
            else
            {
                while (UnityServices.State == ServicesInitializationState.Initializing)
                    await Task.Yield();
            }

            if (!AuthenticationService.Instance.IsSignedIn)
                await AuthenticationService.Instance.SignInAnonymouslyAsync();
            return AuthenticationService.Instance.IsSignedIn;
        }
        catch (Exception e)
        {
            Debug.LogWarning("[Leaderboard] Online login nahi hua, offline chalega: " + e.Message);
            return false;
        }
    }

    private static Dictionary<string, object> MyMeta()
    {
        return new Dictionary<string, object>
        {
            { "n", PlayerProfileData.Nickname },
            { "a", PlayerProfileData.AvatarIndex },
            { "c", PlayerProfileData.CountryCode }
        };
    }

    /// <summary>Dono boards par apna score bhejo (sirf jab kuch badla ho).</summary>
    public async Task SubmitAsync()
    {
        if (!await EnsureSignedIn()) return;
        try
        {
            long total = PlayerProfileData.Wisdom;
            long month = PlayerProfileData.WisdomThisMonth;
            string stamp = total + "|" + month + "|" + PlayerProfileData.Nickname + "|" +
                           PlayerProfileData.AvatarIndex + "|" + PlayerProfileData.CountryCode + "|" + DateTime.UtcNow.ToString("yyyyMM");
            if (PlayerPrefs.GetString("Lb_LastSubmit", "") == stamp) return;

            var opts = new AddPlayerScoreOptions { Metadata = MyMeta() };
            await LeaderboardsService.Instance.AddPlayerScoreAsync(AllTimeId, total, opts);
            await LeaderboardsService.Instance.AddPlayerScoreAsync(MonthlyId, month, opts);
            PlayerPrefs.SetString("Lb_LastSubmit", stamp);
        }
        catch (Exception e)
        {
            Debug.LogWarning("[Leaderboard] Score nahi gaya: " + e.Message);
        }
    }

    public void GetScores(LeaderboardPeriod period, LeaderboardScope scope, int maxRows,
                          Action<List<LeaderboardEntry>, LeaderboardEntry> done)
    {
        _ = GetScoresAsync(period, scope, maxRows, done);
    }

    private async Task GetScoresAsync(LeaderboardPeriod period, LeaderboardScope scope, int maxRows,
                                      Action<List<LeaderboardEntry>, LeaderboardEntry> done)
    {
        bool month = period == LeaderboardPeriod.ThisMonth;
        bool region = scope == LeaderboardScope.Region;
        var player = new LeaderboardEntry
        {
            name = PlayerProfileData.Nickname,
            avatarIndex = PlayerProfileData.AvatarIndex,
            score = month ? PlayerProfileData.WisdomThisMonth : PlayerProfileData.Wisdom,
            isPlayer = true
        };

        if (!await EnsureSignedIn())
        {
            offline.GetScores(period, scope, maxRows, done);
            return;
        }

        try
        {
            await SubmitAsync();
            string id = month ? MonthlyId : AllTimeId;
            string myId = AuthenticationService.Instance.PlayerId;
            string myCountry = PlayerProfileData.CountryCode;

            var page = await LeaderboardsService.Instance.GetScoresAsync(id,
                new GetScoresOptions { Limit = region ? FetchLimit : maxRows, IncludeMetadata = true });

            // 1) Asli players
            var all = new List<LeaderboardEntry>();
            bool playerInReal = false;
            foreach (UgsEntry e in page.Results)
            {
                Meta m = ParseMeta(e.Metadata);
                if (region && (m == null || m.c != myCountry)) continue;

                bool me = e.PlayerId == myId;
                var row = me ? player : new LeaderboardEntry();
                if (!me)
                {
                    row.name = m != null && !string.IsNullOrEmpty(m.n) ? m.n : "Player";
                    row.avatarIndex = m != null ? m.a : 0;
                    row.score = (long)e.Score;
                }
                all.Add(row);
                if (me) playerInReal = true;
            }
            if (!playerInReal) all.Add(player);

            // 2) Shuru mein list khali na lage: thore dummy players. Jab asli players kaafi ho jayen
            //    (RealPlayersEnough), dummy khud hat jate hain.
            int bots = 0;
            if (page.Total < RealPlayersEnough)
            {
                var dummy = DummyPlayers(month, region, myCountry);
                bots = dummy.Count;
                all.AddRange(dummy);
            }

            all.Sort((a, b) =>
            {
                int c = b.score.CompareTo(a.score);
                return c != 0 ? c : b.isPlayer.CompareTo(a.isPlayer);
            });
            for (int i = 0; i < all.Count; i++) all[i].rank = i + 1;

            var rows = all.GetRange(0, Mathf.Min(maxRows, all.Count));
            if (!rows.Contains(player))
            {
                // Player top list se bahar: asli rank + upar wale dummy
                try
                {
                    UgsEntry mine = await LeaderboardsService.Instance.GetPlayerScoreAsync(id);
                    int botsAbove = 0;
                    foreach (var r in all) if (r.isBot && r.score > player.score) botsAbove++;
                    player.rank = region ? 0 : mine.Rank + 1 + botsAbove;
                }
                catch (Exception) { player.rank = 0; }
            }

            Debug.Log("[Leaderboard] Online " + id + (region ? " (" + myCountry + ")" : "") + ": " + rows.Count + " rows (" + bots + " dummy, real total " + page.Total + "), my rank " + player.rank);
            done?.Invoke(rows, player);
        }
        catch (Exception e)
        {
            Debug.LogWarning("[Leaderboard] List nahi aayi, offline dikha rahe hain: " + e.Message);
            offline.GetScores(period, scope, maxRows, done);
        }
    }

    /// <summary>Har phone par same dummy list (fixed seed). Monthly wale mahine ke saath barhte hain.</summary>
    private static List<LeaderboardEntry> DummyPlayers(bool month, bool region, string country)
    {
        DateTime now = DateTime.UtcNow;
        int seed = (region ? 31 : 17) + (month ? now.Year * 100 + now.Month : 7);
        if (region && country.Length >= 2) seed += country[0] * 131 + country[1];
        var rng = new System.Random(seed);

        int count = region ? RegionBots : WorldBots;
        float top = month ? (region ? RegionMonthTop : WorldMonthTop) : (region ? RegionAllTimeTop : WorldAllTimeTop);
        if (month)
        {
            float f = (now.Day - 1 + (float)now.TimeOfDay.TotalHours / 24f) / DateTime.DaysInMonth(now.Year, now.Month);
            top *= 0.1f + 0.9f * Mathf.Clamp01(f);
        }
        // Pakistani naam sirf Pakistan ke Region tab mein, baqi jagah international naam
        string[] names = region && country == "PK" ? LocalLeaderboardProvider.RegionNames : LocalLeaderboardProvider.WorldNames;

        var list = new List<LeaderboardEntry>(count);
        for (int i = 0; i < count; i++)
        {
            float t = 1f - i / (count * 1.15f);
            long score = (long)Mathf.Max(month ? 1f : 15f, top * Mathf.Pow(t, 2.2f) * (0.9f + (float)rng.NextDouble() * 0.2f));
            string name = names[rng.Next(names.Length)] + (rng.NextDouble() < 0.35 ? rng.Next(1, 99).ToString() : "");
            list.Add(new LeaderboardEntry { name = name, avatarIndex = rng.Next(0, 1000), score = score, isBot = true });
        }
        return list;
    }

    private static Meta ParseMeta(string json)
    {
        if (string.IsNullOrEmpty(json)) return null;
        try { return JsonUtility.FromJson<Meta>(json); }
        catch (Exception) { return null; }
    }
}
