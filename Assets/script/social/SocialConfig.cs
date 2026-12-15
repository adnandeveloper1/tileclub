using UnityEngine;

/// <summary>
/// Profile / Leaderboard ki pictures. File: Assets/Resources/SocialConfig.asset
/// Inspector mein sprites badal sakte ho. "Avatar Sprites" khali ho to tile icons avatar bante hain.
/// </summary>
[CreateAssetMenu(fileName = "SocialConfig", menuName = "TileClub/Social Config")]
public class SocialConfig : ScriptableObject
{
    [Tooltip("Apni avatar pictures (square, beech mein picture). Khali chhoro to Tile Icons use honge.")]
    public Sprite[] avatarSprites;

    [Tooltip("Avatar pictures khali hon to in tile icons se avatars bante hain.")]
    public TileIconDatabase tileIcons;

    [Tooltip("Wisdom ka sun icon.")]
    public Sprite wisdomIcon;

    [Tooltip("Coin icon (profile stats mein).")]
    public Sprite coinIcon;

    [Tooltip("Back button picture.")]
    public Sprite backButton;

    [Tooltip("Home par avatar aur leaderboard buttons ki jagah (1080x1920 design mein, center se).")]
    public Vector2 homeProfileButtonPos = new Vector2(-400f, -820f);
    public Vector2 homeLeaderboardButtonPos = new Vector2(400f, -820f);
    public float homeButtonSize = 170f;

    [Tooltip("Home scene ka naam (buttons sirf isi scene par aate hain).")]
    public string homeSceneName = "Home";

    private static SocialConfig cached;

    public static SocialConfig Load()
    {
        if (cached == null) cached = Resources.Load<SocialConfig>("SocialConfig");
        if (cached == null) cached = CreateInstance<SocialConfig>();
        return cached;
    }
}
