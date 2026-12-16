using System;
using System.Collections.Generic;
using UnityEngine;

public enum LeaderboardPeriod { ThisMonth, AllTime }
public enum LeaderboardScope { World, Region }

public class LeaderboardEntry
{
    public int rank;
    public string name;
    public int avatarIndex;
    public long score;
    public bool isPlayer;
    public bool isBot; // dummy player (online list ko bharne ke liye)
}

/// <summary>
/// Leaderboard data kahan se aata hai. Abhi "LocalLeaderboardProvider" (offline, bot players).
/// Baad mein online karna ho (Unity Gaming Services Leaderboards), to isi interface ki ek nayi class
/// bana kar LeaderboardService.Provider mein set kar do. UI ko kuch badalna nahi padega.
/// </summary>
public interface ILeaderboardProvider
{
    /// <param name="maxRows">Upar ke kitne rows chahiye.</param>
    /// <param name="done">(top rows, player ki apni row). Online provider baad mein callback karega.</param>
    void GetScores(LeaderboardPeriod period, LeaderboardScope scope, int maxRows,
                   Action<List<LeaderboardEntry>, LeaderboardEntry> done);
}

public static class LeaderboardService
{
    private static ILeaderboardProvider provider;

    public static ILeaderboardProvider Provider
    {
        get { return provider ?? (provider = new LocalLeaderboardProvider()); }
        set { provider = value; }
    }
}

/// <summary>
/// Offline leaderboard: 100 bot players har board par. Unke naam/scores har phone par same rehte hain
/// (fixed seed), aur waqt ke saath thora thora barhte hain taake list zinda lage.
/// Player ka apna score asli hai (Wisdom).
/// </summary>
public class LocalLeaderboardProvider : ILeaderboardProvider
{
    private const int BotCount = 100;

    // Bots ke top scores (asaani se badal sakte ho). Player 60 levels ke baad ~450 wisdom tak jata hai.
    // Naya player (83) World mein ~63 rank par, 60 levels (~450) ke baad ~top 18.
    private const int WorldAllTimeTop = 700;
    private const int RegionAllTimeTop = 450;
    private const int WorldMonthTop = 180;
    private const int RegionMonthTop = 110;

    internal static readonly string[] WorldNames =
    {
        "Luna", "Max", "Sofia", "Leo", "Mia", "Noah", "Emma", "Liam", "Olivia", "Lucas", "Aria", "Ethan",
        "Zara", "Hugo", "Nina", "Omar", "Yuki", "Chen", "Ana", "Mateo", "Elif", "Ivan", "Sara", "Ali",
        "TileMaster", "PuzzleKing", "Sunny", "Mango", "Kiwi", "StarGirl", "Rocket", "Pixel", "Tiger",
        "Ghost", "Coco", "Blaze", "Daisy", "Ninja", "Maple", "Orbit"
    };

    internal static readonly string[] RegionNames =
    {
        "Ayesha", "Ahmed", "Fatima", "Hamza", "Zainab", "Bilal", "Hira", "Usman", "Maryam", "Hassan",
        "Sana", "Imran", "Iqra", "Faisal", "Noor", "Saad", "Mahnoor", "Danish", "Areeba", "Waqas",
        "Rabia", "Zeeshan", "Kiran", "Adeel", "Mehwish", "Talha", "Anum", "Shahid", "Laiba", "Junaid",
        "Raja Ali", "Malik", "Sheikh Sb", "Chaudhry", "Butt Sahab", "Khan Jee", "Sonu", "Pinky", "Babar", "Asad"
    };

    public void GetScores(LeaderboardPeriod period, LeaderboardScope scope, int maxRows,
                          Action<List<LeaderboardEntry>, LeaderboardEntry> done)
    {
        DateTime now = DateTime.UtcNow;
        bool month = period == LeaderboardPeriod.ThisMonth;
        bool region = scope == LeaderboardScope.Region;

        int top = month ? (region ? RegionMonthTop : WorldMonthTop) : (region ? RegionAllTimeTop : WorldAllTimeTop);

        // Seed: board + (mahina, agar monthly ho) => har mahine nayi monthly list
        int seed = (region ? 7919 : 104729) + (month ? now.Year * 100 + now.Month : 1);
        if (region)
        {
            string cc = PlayerProfileData.CountryCode;
            seed += cc[0] * 131 + cc[1]; // har country ki apni fixed list
        }
        var rng = new System.Random(seed);

        // Waqt ke saath bots barhte hain
        float growth;
        if (month)
        {
            int days = DateTime.DaysInMonth(now.Year, now.Month);
            growth = Mathf.Clamp01((now.Day - 1 + (float)now.TimeOfDay.TotalHours / 24f) / days);
            growth = 0.08f + 0.92f * growth;
        }
        else
        {
            float daysSinceStart = (float)(now - new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalDays;
            growth = 1f + Mathf.Clamp(daysSinceStart, 0f, 600f) * 0.0005f; // max +30%
        }

        string[] names = region ? RegionNames : WorldNames;
        var all = new List<LeaderboardEntry>(BotCount + 1);
        for (int i = 0; i < BotCount; i++)
        {
            float t = 1f - i / (BotCount * 1.1f);
            float baseScore = top * Mathf.Pow(t, 2.5f);
            float jitter = 0.9f + (float)rng.NextDouble() * 0.2f;
            long score = (long)Mathf.Max(month ? 0f : 20f, baseScore * jitter * growth);

            string name = rng.NextDouble() < 0.22
                ? "User" + rng.Next(100000, 999999)
                : names[rng.Next(names.Length)] + (rng.NextDouble() < 0.3 ? rng.Next(1, 99).ToString() : "");

            all.Add(new LeaderboardEntry { name = name, avatarIndex = rng.Next(0, 1000), score = score });
        }

        var player = new LeaderboardEntry
        {
            name = PlayerProfileData.Nickname,
            avatarIndex = PlayerProfileData.AvatarIndex,
            score = month ? PlayerProfileData.WisdomThisMonth : PlayerProfileData.Wisdom,
            isPlayer = true
        };
        all.Add(player);

        // Barabar score par player ko upar rakho
        all.Sort((a, b) =>
        {
            int c = b.score.CompareTo(a.score);
            if (c != 0) return c;
            return b.isPlayer.CompareTo(a.isPlayer);
        });

        for (int i = 0; i < all.Count; i++) all[i].rank = i + 1;

        var rows = all.GetRange(0, Mathf.Min(maxRows, all.Count));
        done?.Invoke(rows, player);
    }
}
