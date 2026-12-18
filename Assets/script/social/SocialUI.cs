using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Player Profile + Leaderboard screens.
///
/// Kuch bhi scene mein lagane ki zaroorat nahi: Home scene load hote hi ye script khud
/// neeche left par AVATAR button (profile) aur neeche right par LEADERBOARD button bana deti hai.
/// Saari screens code se banti hain, TileClub ke apne icons (tiles, sun, back button) ke saath.
///
/// Pictures badalni hon: Assets/Resources/SocialConfig.asset (Inspector).
/// Colors badalne hon: neeche "Theme" section.
/// Leaderboard online karna ho: LeaderboardService.Provider (LeaderboardService.cs dekho).
/// </summary>
public class SocialUI : MonoBehaviour
{
    // ---------------- Theme (colors) ----------------
    private static readonly Color BgTop = Hex("#3F8CF2");
    private static readonly Color BgBottom = Hex("#7A4FE3");
    private static readonly Color Navy = Hex("#0D2A66");
    private static readonly Color NavyDark = Hex("#0A1F4D");
    private static readonly Color Pink = Hex("#F0559A");
    private static readonly Color PinkSoft = Hex("#F58BC0");
    private static readonly Color Purple = Hex("#6A3FD6");
    private static readonly Color PurpleDark = Hex("#5531B8");
    private static readonly Color RowA = new Color(1f, 1f, 1f, 0.16f);
    private static readonly Color RowB = new Color(1f, 1f, 1f, 0.08f);
    private static readonly Color PlayerTeal = Hex("#1FC8B5");
    private static readonly Color Gold = Hex("#FFC52E");
    private static readonly Color Silver = Hex("#C9D3DE");
    private static readonly Color Bronze = Hex("#E08A4A");
    private static readonly Color PopupBlue = Hex("#2BB6F2");
    private static readonly Color PopupField = Hex("#1A86D6");
    private static readonly Color Green = Hex("#3DDC5A");

    private static readonly Color[] AvatarBgColors =
    {
        Hex("#FFD84D"), Hex("#7FDBFF"), Hex("#FF9AC1"), Hex("#9BE15D"),
        Hex("#FFB067"), Hex("#B79CFF"), Hex("#6FE3C8"), Hex("#FF7B7B")
    };

    private const int LeaderboardRows = 50;

    // ---------------- Auto start (Home scene) ----------------

    private static SocialUI instance;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (instance != null) return;
        if (scene.name != SocialConfig.Load().homeSceneName) return;

        var go = new GameObject("SocialUI");
        SceneManager.MoveGameObjectToScene(go, scene);
        instance = go.AddComponent<SocialUI>();
    }

    // ---------------- State ----------------

    private SocialConfig config;
    private Canvas homeCanvas, screenCanvas;
    private RectTransform screensRoot;

    private AvatarView homeAvatar;

    private GameObject profileScreen, leaderboardScreen, editPopup;
    private AvatarView profileTopAvatar;
    private TMP_Text profileName, onlineText, countryText;
    private Image onlineDot;
    private TMP_Text statWisdom, statLevels, statGames, statCoins, statSince;

    private TMP_InputField nameInput;
    private int editAvatarIndex;
    private readonly List<AvatarView> editGrid = new List<AvatarView>();

    private LeaderboardPeriod period = LeaderboardPeriod.AllTime;
    private LeaderboardScope scope = LeaderboardScope.World;
    private Image tabMonth, tabAll, scopeWorld, scopeRegion;
    private Image scopeWorldRing, scopeRegionRing;
    private TMP_Text bannerLabel, bannerScore;
    private RectTransform listContent;
    private ScrollRect listScroll;
    private RectTransform stickyRow;

    private static Sprite roundSprite, circleSprite, gradientSprite;

    // ---------------- Unity ----------------

    private void Awake()
    {
        config = SocialConfig.Load();
        MakeSprites();

        homeCanvas = MakeCanvas("SocialHomeCanvas", 20);
        screenCanvas = MakeCanvas("SocialScreensCanvas", 200);

        screensRoot = NewRect("Screens", screenCanvas.transform);
        Stretch(screensRoot);

        BuildHomeButtons();
        PlayerProfileData.OnProfileChanged += OnProfileChanged;
    }

    private void OnDestroy()
    {
        PlayerProfileData.OnProfileChanged -= OnProfileChanged;
        if (instance == this) instance = null;
        if (homeCanvas != null) Destroy(homeCanvas.gameObject);
        if (screenCanvas != null) Destroy(screenCanvas.gameObject);
    }

    private void Update()
    {
        // Android ka back button
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (editPopup != null && editPopup.activeSelf) CloseEdit();
            else if (profileScreen != null && profileScreen.activeSelf) profileScreen.SetActive(false);
            else if (leaderboardScreen != null && leaderboardScreen.activeSelf) leaderboardScreen.SetActive(false);
        }
    }

    private void OnProfileChanged()
    {
        if (homeAvatar != null) homeAvatar.Set(PlayerProfileData.AvatarIndex);
        if (profileScreen != null && profileScreen.activeSelf) RefreshProfile();
        if (leaderboardScreen != null && leaderboardScreen.activeSelf) RefreshLeaderboard();
    }

    // ---------------- Testing (Editor menu: Tools > TileClub Social Test) ----------------

    public static void DebugAction(string what)
    {
        if (instance == null) { Debug.LogWarning("SocialUI: Home scene Play mode mein nahi hai."); return; }
        var ui = instance;
        switch (what)
        {
            case "profile": ui.ShowProfile(); break;
            case "edit": ui.ShowProfile(); ui.OpenEdit(); break;
            case "editPick3": if (ui.editPopup != null && ui.editPopup.activeSelf) { ui.editAvatarIndex = 3; ui.RefreshEditGrid(); } break;
            case "editConfirm": if (ui.editPopup != null && ui.editPopup.activeSelf) { ui.nameInput.text = "Waris"; ui.ConfirmEdit(); } break;
            case "leaderboard": ui.ShowLeaderboard(); break;
            case "month": ui.period = LeaderboardPeriod.ThisMonth; ui.ShowLeaderboard(); break;
            case "alltime": ui.period = LeaderboardPeriod.AllTime; ui.ShowLeaderboard(); break;
            case "region": ui.scope = LeaderboardScope.Region; ui.ShowLeaderboard(); break;
            case "world": ui.scope = LeaderboardScope.World; ui.ShowLeaderboard(); break;
            case "close":
                if (ui.editPopup != null) ui.editPopup.SetActive(false);
                if (ui.profileScreen != null) ui.profileScreen.SetActive(false);
                if (ui.leaderboardScreen != null) ui.leaderboardScreen.SetActive(false);
                break;
        }
    }

    // =====================================================================
    // HOME BUTTONS
    // =====================================================================

    // Naya Home look (gold frame + ribbon). Tasveerein: Assets/Resources/HomeButtons/
    private const string HomeArt = "HomeButtons/";
    private const float FancyScale = 1.3f; // naye frame wale buttons thore bare
    private static readonly Vector2 FancyLift = new Vector2(0f, 50f); // ribbon ke liye thora upar

    private void BuildHomeButtons()
    {
        Sprite frame = Resources.Load<Sprite>(HomeArt + "home button frame");
        if (frame != null) { BuildFancyHomeButtons(frame); return; }
        BuildPlainHomeButtons();
    }

    /// <summary>Reference jaisa: gol gold frame, andar avatar / purple rankings icon, neeche gold ribbon par naam.</summary>
    private void BuildFancyHomeButtons(Sprite frame)
    {
        float size = config.homeButtonSize * FancyScale;
        float inset = size * 0.07f;

        // ---- Profile ----
        var profileBtn = NewRect("ProfileButton", homeCanvas.transform);
        Center(profileBtn, config.homeProfileButtonPos + FancyLift, new Vector2(size, size));
        var holder = NewRect("Avatar", profileBtn);
        Stretch(holder, inset);
        homeAvatar = new AvatarView(this, holder, size - 2 * inset, true);
        homeAvatar.Set(PlayerProfileData.AvatarIndex);
        AddFrameAndRibbon(profileBtn, frame, "ribbon profile", size);
        AddButton(profileBtn.gameObject, homeAvatar.ring, ShowProfile);

        // ---- Rankings (leaderboard) ----
        var lbBtn = NewRect("LeaderboardButton", homeCanvas.transform);
        Center(lbBtn, config.homeLeaderboardButtonPos + FancyLift, new Vector2(size, size));
        var iconRt = NewRect("Icon", lbBtn);
        Stretch(iconRt, inset);
        var icon = AddImage(iconRt.gameObject, Resources.Load<Sprite>(HomeArt + "rankings icon"), Color.white);
        icon.preserveAspect = true;
        AddFrameAndRibbon(lbBtn, frame, "ribbon rankings", size);
        AddButton(lbBtn.gameObject, icon, ShowLeaderboard);
    }

    private void AddFrameAndRibbon(RectTransform btn, Sprite frame, string ribbonName, float size)
    {
        var f = NewRect("Frame", btn);
        Stretch(f);
        var fi = AddImage(f.gameObject, frame, Color.white);
        fi.preserveAspect = true;
        fi.raycastTarget = false;

        Sprite rib = Resources.Load<Sprite>(HomeArt + ribbonName);
        if (rib == null) return;
        var r = NewRect("Ribbon", btn);
        float w = size * 1.3f;
        Center(r, new Vector2(0, -size * 0.40f), new Vector2(w, w * rib.rect.height / rib.rect.width));
        var ri = AddImage(r.gameObject, rib, Color.white);
        ri.preserveAspect = true; // ribbon par click bhi button dabata hai
    }

    private void BuildPlainHomeButtons()
    {
        float size = config.homeButtonSize;

        // Avatar (profile) button
        var profileBtn = NewRect("ProfileButton", homeCanvas.transform);
        Center(profileBtn, config.homeProfileButtonPos, new Vector2(size, size));
        homeAvatar = new AvatarView(this, profileBtn, size, true);
        homeAvatar.Set(PlayerProfileData.AvatarIndex);
        AddButton(profileBtn.gameObject, homeAvatar.ring, ShowProfile);

        // Leaderboard button: navy circle with a small podium
        var lbBtn = NewRect("LeaderboardButton", homeCanvas.transform);
        Center(lbBtn, config.homeLeaderboardButtonPos, new Vector2(size, size));
        var ring = AddImage(lbBtn.gameObject, circleSprite, Color.white);
        var inner = NewRect("Inner", lbBtn);
        Stretch(inner, size * 0.06f);
        AddImage(inner.gameObject, circleSprite, Navy).raycastTarget = false;

        float u = size / 170f;
        MakePodiumBar(inner, new Vector2(-38 * u, -50 * u), new Vector2(32 * u, 50 * u), "2", u);
        MakePodiumBar(inner, new Vector2(0, -50 * u), new Vector2(32 * u, 72 * u), "1", u);
        MakePodiumBar(inner, new Vector2(38 * u, -50 * u), new Vector2(32 * u, 36 * u), "3", u);
        if (config.wisdomIcon != null)
        {
            var sun = NewRect("Sun", inner);
            sun.anchoredPosition = new Vector2(0, 42 * u);
            sun.sizeDelta = new Vector2(46 * u, 46 * u);
            var si = AddImage(sun.gameObject, config.wisdomIcon, Color.white);
            si.preserveAspect = true; si.raycastTarget = false;
        }
        AddButton(lbBtn.gameObject, ring, ShowLeaderboard);
    }

    private void MakePodiumBar(RectTransform parent, Vector2 bottomCenter, Vector2 size, string label, float u)
    {
        var bar = NewRect("Bar" + label, parent);
        bar.pivot = new Vector2(0.5f, 0f);
        bar.anchoredPosition = bottomCenter;
        bar.sizeDelta = size;
        var img = AddImage(bar.gameObject, roundSprite, Hex("#7FC8FF"));
        SetCorner(img, 8 * u);
        img.raycastTarget = false;
        var t = Label(bar, label, 24 * u, NavyDark, TextAlignmentOptions.Center, true);
        Stretch(t.rectTransform);
    }

    // =====================================================================
    // PROFILE SCREEN
    // =====================================================================

    private void ShowProfile()
    {
        if (profileScreen == null) BuildProfile();
        RefreshProfile();
        Open(profileScreen);
    }

    private void BuildProfile()
    {
        var root = MakeScreenRoot("ProfileScreen");
        profileScreen = root.parent.gameObject;
        RectTransform safe = root;

        // ---- Top bar ----
        MakeBackButton(safe, () => profileScreen.SetActive(false));

        var av = NewRect("Avatar", safe);
        TopLeft(av, new Vector2(200, -30), new Vector2(130, 130));
        profileTopAvatar = new AvatarView(this, av, 130, true);

        profileName = Label(safe, "", 60, Color.white, TextAlignmentOptions.MidlineLeft, true);
        TopStretch(profileName.rectTransform, 360, 40, -30, 130);

        // ---- Country + online ----
        var countryBadge = NewRect("CountryBadge", safe);
        TopLeft(countryBadge, new Vector2(200, -230), new Vector2(76, 76));
        AddImage(countryBadge.gameObject, circleSprite, Color.white).raycastTarget = false;
        var cc = Label(countryBadge, PlayerProfileData.CountryCode, 30, Navy, TextAlignmentOptions.Center, true);
        Stretch(cc.rectTransform);
        countryText = Label(safe, "", 44, Color.white, TextAlignmentOptions.MidlineLeft, false);
        TopStretch(countryText.rectTransform, 300, 40, -230, 76);

        var dot = NewRect("OnlineDot", safe);
        TopLeft(dot, new Vector2(213, -335), new Vector2(50, 50));
        onlineDot = AddImage(dot.gameObject, circleSprite, Green);
        onlineDot.raycastTarget = false;
        onlineText = Label(safe, "", 44, Color.white, TextAlignmentOptions.MidlineLeft, false);
        TopStretch(onlineText.rectTransform, 300, 40, -322, 76);

        // ---- Stats tab ----
        var tab = NewRect("StatsTab", safe);
        TopLeft(tab, new Vector2(40, -460), new Vector2(300, 100));
        var tabImg = AddImage(tab.gameObject, roundSprite, PinkSoft);
        SetCorner(tabImg, 24);
        var tabT = Label(tab, "STATS", 44, Color.white, TextAlignmentOptions.Center, true);
        Stretch(tabT.rectTransform);

        var panel = NewRect("StatsPanel", safe);
        panel.anchorMin = new Vector2(0, 1); panel.anchorMax = new Vector2(1, 1);
        panel.pivot = new Vector2(0.5f, 1);
        panel.offsetMin = new Vector2(0, -560 - 5 * 120);
        panel.offsetMax = new Vector2(0, -545);
        AddImage(panel.gameObject, null, new Color(PurpleDark.r, PurpleDark.g, PurpleDark.b, 0.55f)).raycastTarget = false;

        statWisdom = StatRow(panel, 0, "Wisdom", config.wisdomIcon);
        statLevels = StatRow(panel, 1, "Levels completed", null);
        statGames = StatRow(panel, 2, "Games played", null);
        statCoins = StatRow(panel, 3, "Coins", config.coinIcon);
        statSince = StatRow(panel, 4, "Playing since", null);

        // ---- EDIT button ----
        var edit = MakePillButton(safe, "EDIT", Navy, OpenEdit);
        edit.anchorMin = edit.anchorMax = new Vector2(0.5f, 0);
        edit.pivot = new Vector2(0.5f, 0);
        edit.anchoredPosition = new Vector2(0, 70);
        edit.sizeDelta = new Vector2(560, 140);
    }

    private TMP_Text StatRow(RectTransform panel, int index, string title, Sprite icon)
    {
        var row = NewRect("Row_" + title, panel);
        row.anchorMin = new Vector2(0, 1); row.anchorMax = new Vector2(1, 1);
        row.pivot = new Vector2(0.5f, 1);
        row.offsetMin = new Vector2(0, -(index + 1) * 120 - 7);
        row.offsetMax = new Vector2(0, -index * 120 - 7);
        AddImage(row.gameObject, null, index % 2 == 0 ? RowA : RowB).raycastTarget = false;

        var t = Label(row, title + ":", 42, Color.white, TextAlignmentOptions.MidlineLeft, false);
        Stretch(t.rectTransform);
        t.rectTransform.offsetMin = new Vector2(40, 0);
        t.rectTransform.offsetMax = new Vector2(-400, 0);

        float right = 40;
        if (icon != null)
        {
            var ic = NewRect("Icon", row);
            ic.anchorMin = ic.anchorMax = new Vector2(1, 0.5f);
            ic.pivot = new Vector2(1, 0.5f);
            ic.anchoredPosition = new Vector2(-30, 0);
            ic.sizeDelta = new Vector2(90, 90);
            var ii = AddImage(ic.gameObject, icon, Color.white);
            ii.preserveAspect = true; ii.raycastTarget = false;
            right = 135;
        }

        var v = Label(row, "0", 44, Color.white, TextAlignmentOptions.MidlineRight, true);
        Stretch(v.rectTransform);
        v.rectTransform.offsetMin = new Vector2(400, 0);
        v.rectTransform.offsetMax = new Vector2(-right, 0);
        return v;
    }

    private void RefreshProfile()
    {
        profileTopAvatar.Set(PlayerProfileData.AvatarIndex);
        profileName.text = PlayerProfileData.Nickname;
        countryText.text = PlayerProfileData.CountryName;
        bool online = PlayerProfileData.IsOnline;
        onlineDot.color = online ? Green : new Color(0.7f, 0.7f, 0.75f);
        onlineText.text = online ? "Online" : "Offline";

        statWisdom.text = PlayerProfileData.Wisdom.ToString("N0");
        statLevels.text = PlayerProfileData.LevelsCompleted.ToString();
        statGames.text = PlayerProfileData.GamesPlayed.ToString();
        statCoins.text = PlayerProfileData.Coins.ToString("N0");
        int days = PlayerProfileData.DaysPlaying;
        statSince.text = days == 1 ? "1 day" : days + " days";
    }

    // =====================================================================
    // EDIT PROFILE POPUP
    // =====================================================================

    private void OpenEdit()
    {
        if (editPopup == null) BuildEdit();
        nameInput.text = PlayerProfileData.Nickname;
        editAvatarIndex = PlayerProfileData.AvatarIndex % AvatarCount;
        RefreshEditGrid();
        Open(editPopup);
    }

    private void CloseEdit() => editPopup.SetActive(false);

    private void BuildEdit()
    {
        var dim = NewRect("EditPopup", screensRoot);
        Stretch(dim);
        editPopup = dim.gameObject;
        AddImage(editPopup, null, new Color(0, 0, 0, 0.6f)); // peeche ke buttons click na hon

        var box = NewRect("Box", dim);
        Center(box, new Vector2(0, 40), new Vector2(940, 1340));
        // White border + blue body
        var border = AddImage(box.gameObject, roundSprite, Color.white);
        SetCorner(border, 44);
        var body = NewRect("Body", box);
        Stretch(body, 8);
        SetCorner(AddImage(body.gameObject, roundSprite, PopupBlue), 38);

        var title = Label(body, "EDIT PROFILE", 64, Color.white, TextAlignmentOptions.Center, true);
        TopStretch(title.rectTransform, 100, 100, -30, 90);

        // Close (X)
        var close = NewRect("Close", body);
        close.anchorMin = close.anchorMax = new Vector2(1, 1);
        close.pivot = new Vector2(1, 1);
        close.anchoredPosition = new Vector2(-20, -20);
        close.sizeDelta = new Vector2(100, 100);
        var closeImg = AddImage(close.gameObject, circleSprite, Pink);
        var x = Label(close, "X", 54, Color.white, TextAlignmentOptions.Center, true);
        Stretch(x.rectTransform);
        AddButton(close.gameObject, closeImg, CloseEdit);

        var l1 = Label(body, "Enter a nickname:", 38, Color.white, TextAlignmentOptions.MidlineLeft, false);
        TopStretch(l1.rectTransform, 50, 50, -150, 60);

        nameInput = MakeInput(body);
        TopStretch((RectTransform)nameInput.transform, 40, 40, -215, 110);

        var l2 = Label(body, "Select a portrait:", 38, Color.white, TextAlignmentOptions.MidlineLeft, false);
        TopStretch(l2.rectTransform, 50, 50, -350, 60);

        // Avatar grid (scroll)
        var gridBg = NewRect("GridArea", body);
        gridBg.anchorMin = new Vector2(0, 0); gridBg.anchorMax = new Vector2(1, 1);
        gridBg.offsetMin = new Vector2(40, 200);
        gridBg.offsetMax = new Vector2(-40, -420);
        SetCorner(AddImage(gridBg.gameObject, roundSprite, PopupField), 24);

        var content = MakeScroll(gridBg, 16, out _);
        var grid = content.gameObject.AddComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(170, 170);
        grid.spacing = new Vector2(narrowSpacing, 26);
        grid.padding = new RectOffset(26, 26, 20, 20);
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 4;
        grid.childAlignment = TextAnchor.UpperCenter;

        editGrid.Clear();
        for (int i = 0; i < AvatarCount; i++)
        {
            int idx = i;
            var cell = NewRect("Avatar" + i, content);
            var view = new AvatarView(this, cell, 170, false);
            view.Set(i);
            AddButton(cell.gameObject, view.ring, () => { editAvatarIndex = idx; RefreshEditGrid(); });
            editGrid.Add(view);
        }

        var confirm = MakePillButton(body, "CONFIRM", Navy, ConfirmEdit);
        confirm.anchorMin = confirm.anchorMax = new Vector2(0.5f, 0);
        confirm.pivot = new Vector2(0.5f, 0);
        confirm.anchoredPosition = new Vector2(0, 50);
        confirm.sizeDelta = new Vector2(480, 120);

        editPopup.SetActive(false);
    }

    private const float narrowSpacing = 22f;

    private void RefreshEditGrid()
    {
        for (int i = 0; i < editGrid.Count; i++)
        {
            bool sel = i == editAvatarIndex;
            editGrid[i].ring.color = sel ? Gold : Color.white;
            editGrid[i].root.localScale = sel ? Vector3.one * 1.08f : Vector3.one;
        }
    }

    private void ConfirmEdit()
    {
        string clean = PlayerProfileData.CleanNickname(nameInput.text);
        if (string.IsNullOrEmpty(clean))
        {
            // Khali naam nahi chalega
            nameInput.text = PlayerProfileData.Nickname;
            return;
        }
        PlayerProfileData.Save(clean, editAvatarIndex);
        CloseEdit();
    }

    // =====================================================================
    // LEADERBOARD SCREEN
    // =====================================================================

    private void ShowLeaderboard()
    {
        if (leaderboardScreen == null) BuildLeaderboard();
        RefreshLeaderboard();
        Open(leaderboardScreen);
    }

    private void BuildLeaderboard()
    {
        var safe = MakeScreenRoot("LeaderboardScreen");
        leaderboardScreen = safe.parent.gameObject;

        MakeBackButton(safe, () => leaderboardScreen.SetActive(false));
        var title = Label(safe, "LEADERBOARD", 62, Color.white, TextAlignmentOptions.Center, true);
        TopStretch(title.rectTransform, 180, 180, -30, 130);

        // ---- Banner ----
        var banner = NewRect("Banner", safe);
        banner.anchorMin = new Vector2(0, 1); banner.anchorMax = new Vector2(1, 1);
        banner.pivot = new Vector2(0.5f, 1);
        banner.offsetMin = new Vector2(30, -480);
        banner.offsetMax = new Vector2(-30, -180);
        var bb = AddImage(banner.gameObject, roundSprite, Color.white);
        SetCorner(bb, 36);
        var bannerIn = NewRect("In", banner);
        Stretch(bannerIn, 6);
        SetCorner(AddImage(bannerIn.gameObject, roundSprite, Hex("#8FD3FF")), 32);
        bannerIn.gameObject.AddComponent<Mask>().showMaskGraphic = true;

        // Two decorative tiles (TileClub's own tile icons)
        MakeDecorTile(bannerIn, new Vector2(150, -10), -14f, 0);
        MakeDecorTile(bannerIn, new Vector2(330, -30), 10f, 2);

        if (config.wisdomIcon != null)
        {
            var sun = NewRect("Sun", bannerIn);
            sun.anchorMin = sun.anchorMax = new Vector2(1, 0.5f);
            sun.anchoredPosition = new Vector2(-190, 0);
            sun.sizeDelta = new Vector2(260, 260);
            var si = AddImage(sun.gameObject, config.wisdomIcon, Color.white);
            si.preserveAspect = true; si.raycastTarget = false;
        }
        bannerLabel = Label(bannerIn, "TOTAL", 40, Hex("#E0451B"), TextAlignmentOptions.Center, true);
        Anchor(bannerLabel.rectTransform, new Vector2(1, 0.5f), new Vector2(-190, 32), new Vector2(260, 50));
        bannerScore = Label(bannerIn, "0", 60, Hex("#E0451B"), TextAlignmentOptions.Center, true);
        bannerScore.enableAutoSizing = true; bannerScore.fontSizeMin = 30; bannerScore.fontSizeMax = 60;
        Anchor(bannerScore.rectTransform, new Vector2(1, 0.5f), new Vector2(-190, -22), new Vector2(220, 70));

        // ---- Period tabs ----
        var tabs = NewRect("PeriodTabs", safe);
        TopStretch(tabs, 30, 30, -505, 105);
        tabMonth = MakeTab(tabs, "THIS MONTH", 0f, 0.5f, () => { period = LeaderboardPeriod.ThisMonth; RefreshLeaderboard(); });
        tabAll = MakeTab(tabs, "ALL TIME", 0.5f, 1f, () => { period = LeaderboardPeriod.AllTime; RefreshLeaderboard(); });

        // ---- Scope (World / Region) ----
        var band = NewRect("ScopeBand", safe);
        band.anchorMin = new Vector2(0, 1); band.anchorMax = new Vector2(1, 1);
        band.pivot = new Vector2(0.5f, 1);
        band.offsetMin = new Vector2(-2000, -735);  // band full screen width tak
        band.offsetMax = new Vector2(2000, -610);
        AddImage(band.gameObject, null, Purple).raycastTarget = false;
        var scopes = NewRect("Scopes", safe);
        TopStretch(scopes, 40, 40, -622, 100);
        scopeWorld = MakeScopeButton(scopes, "WORLD", 0f, 0.5f, out scopeWorldRing,
            () => { scope = LeaderboardScope.World; RefreshLeaderboard(); });
        scopeRegion = MakeScopeButton(scopes, PlayerProfileData.CountryName.ToUpperInvariant(), 0.5f, 1f, out scopeRegionRing,
            () => { scope = LeaderboardScope.Region; RefreshLeaderboard(); });

        // ---- List ----
        var listArea = NewRect("List", safe);
        listArea.anchorMin = Vector2.zero; listArea.anchorMax = Vector2.one;
        listArea.offsetMin = new Vector2(20, 150);
        listArea.offsetMax = new Vector2(-20, -750);
        listContent = MakeScroll(listArea, 0, out listScroll);
        var vlg = listContent.gameObject.AddComponent<VerticalLayoutGroup>();
        vlg.spacing = 12;
        vlg.padding = new RectOffset(10, 10, 8, 20);
        vlg.childControlHeight = true; vlg.childControlWidth = true;
        vlg.childForceExpandHeight = false; vlg.childForceExpandWidth = true;

        // ---- Sticky player row ----
        var stickyBg = NewRect("PlayerBar", leaderboardScreen.transform);
        stickyBg.anchorMin = new Vector2(0, 0); stickyBg.anchorMax = new Vector2(1, 0);
        stickyBg.pivot = new Vector2(0.5f, 0);
        stickyBg.offsetMin = new Vector2(0, 0);
        stickyBg.offsetMax = new Vector2(0, 0);
        stickyBg.sizeDelta = new Vector2(0, 150 + SafeBottomInset());
        AddImage(stickyBg.gameObject, null, PlayerTeal);
        stickyBg.SetSiblingIndex(0); // Safe content (player row) iske upar dikhe
        stickyRow = NewRect("PlayerRow", safe);
        stickyRow.anchorMin = new Vector2(0, 0); stickyRow.anchorMax = new Vector2(1, 0);
        stickyRow.pivot = new Vector2(0.5f, 0);
        stickyRow.offsetMin = new Vector2(30, 15);
        stickyRow.offsetMax = new Vector2(-30, 135);
    }

    private float SafeBottomInset()
    {
        // Canvas units mein notch/gesture bar ki jagah (sticky bar uske neeche tak rang de)
        float s = screenCanvas.scaleFactor <= 0 ? 1 : screenCanvas.scaleFactor;
        return Screen.safeArea.yMin / s;
    }

    private void MakeDecorTile(RectTransform parent, Vector2 pos, float angle, int iconIndex)
    {
        var tile = NewRect("Tile", parent);
        tile.anchorMin = tile.anchorMax = new Vector2(0, 0.5f);
        tile.anchoredPosition = pos;
        tile.sizeDelta = new Vector2(190, 210);
        tile.localRotation = Quaternion.Euler(0, 0, angle);
        var shadow = NewRect("Shadow", tile);
        Stretch(shadow); shadow.anchoredPosition = new Vector2(0, -12);
        SetCorner(AddImage(shadow.gameObject, roundSprite, Hex("#B9C7E8")), 34).raycastTarget = false;
        var face = NewRect("Face", tile);
        Stretch(face);
        SetCorner(AddImage(face.gameObject, roundSprite, Color.white), 34).raycastTarget = false;
        Sprite s = TileIcon(iconIndex);
        if (s != null)
        {
            var ic = NewRect("Icon", face);
            Stretch(ic, 26);
            var img = AddImage(ic.gameObject, s, Color.white);
            img.preserveAspect = true; img.raycastTarget = false;
        }
    }

    private Image MakeTab(RectTransform parent, string text, float x0, float x1, UnityAction onClick)
    {
        var t = NewRect(text, parent);
        t.anchorMin = new Vector2(x0, 0); t.anchorMax = new Vector2(x1, 1);
        t.offsetMin = new Vector2(6, 0); t.offsetMax = new Vector2(-6, 0);
        var img = AddImage(t.gameObject, roundSprite, Purple);
        SetCorner(img, 22);
        var l = Label(t, text, 42, Color.white, TextAlignmentOptions.Center, true);
        Stretch(l.rectTransform);
        AddButton(t.gameObject, img, onClick);
        return img;
    }

    private Image MakeScopeButton(RectTransform parent, string text, float x0, float x1, out Image ringImg, UnityAction onClick)
    {
        var t = NewRect(text, parent);
        t.anchorMin = new Vector2(x0, 0); t.anchorMax = new Vector2(x1, 1);
        t.offsetMin = new Vector2(10, 0); t.offsetMax = new Vector2(-10, 0);
        ringImg = AddImage(t.gameObject, roundSprite, Color.white);
        SetCorner(ringImg, 50);
        var inner = NewRect("In", t);
        Stretch(inner, 6);
        var img = AddImage(inner.gameObject, roundSprite, Navy);
        SetCorner(img, 46);
        img.raycastTarget = false;
        var l = Label(inner, text, 36, Color.white, TextAlignmentOptions.Center, true);
        l.enableAutoSizing = true; l.fontSizeMin = 22; l.fontSizeMax = 36;
        Stretch(l.rectTransform, 12);
        AddButton(t.gameObject, ringImg, onClick);
        return img;
    }

    private void RefreshLeaderboard()
    {
        bool month = period == LeaderboardPeriod.ThisMonth;
        tabMonth.color = month ? PinkSoft : Purple;
        tabAll.color = month ? Purple : PinkSoft;

        bool world = scope == LeaderboardScope.World;
        scopeWorld.color = world ? Navy : NavyDark;
        scopeRegion.color = world ? NavyDark : Navy;
        scopeWorldRing.color = world ? Gold : new Color(1, 1, 1, 0.35f);
        scopeRegionRing.color = world ? new Color(1, 1, 1, 0.35f) : Gold;

        // Online list der se aati hai: sirf aakhri request ka jawab dikhao (tab jaldi badlne par purana na aaye)
        int request = ++leaderboardRequest;
        LeaderboardService.Provider.GetScores(period, scope, LeaderboardRows, (rows, player) =>
        {
            if (request == leaderboardRequest) ShowRows(rows, player);
        });
    }

    private int leaderboardRequest;

    private void ShowRows(List<LeaderboardEntry> rows, LeaderboardEntry player)
    {
        if (listContent == null) return;

        bannerLabel.text = period == LeaderboardPeriod.ThisMonth ? "MONTH" : "TOTAL";
        bannerScore.text = player.score.ToString("N0");

        ClearChildren(listContent);

        foreach (var e in rows)
        {
            var row = NewRect("Row" + e.rank, listContent);
            var le = row.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = 118; le.minHeight = 118;
            BuildRow(row, e, e.isPlayer ? PlayerTeal : new Color(1, 1, 1, 0.18f));
        }

        ClearChildren(stickyRow);
        BuildRow(stickyRow, player, Color.clear);

        Canvas.ForceUpdateCanvases();
        listScroll.verticalNormalizedPosition = 1f;
    }

    private static void ClearChildren(RectTransform parent)
    {
        for (int i = parent.childCount - 1; i >= 0; i--)
        {
            Transform c = parent.GetChild(i);
            c.SetParent(null, false); // foran layout se bahar
            Destroy(c.gameObject);
        }
    }

    private void BuildRow(RectTransform row, LeaderboardEntry e, Color bg)
    {
        if (bg.a > 0)
            SetCorner(AddImage(row.gameObject, roundSprite, bg), 30).raycastTarget = false;

        // Rank: 1-3 medals, baqi number
        var rank = NewRect("Rank", row);
        rank.anchorMin = rank.anchorMax = new Vector2(0, 0.5f);
        rank.anchoredPosition = new Vector2(65, 0);
        rank.sizeDelta = new Vector2(84, 84);
        if (e.rank >= 1 && e.rank <= 3)
        {
            Color medal = e.rank == 1 ? Gold : e.rank == 2 ? Silver : Bronze;
            AddImage(rank.gameObject, circleSprite, Color.white).raycastTarget = false;
            var m = NewRect("Medal", rank);
            Stretch(m, 6);
            AddImage(m.gameObject, circleSprite, medal).raycastTarget = false;
        }
        string rankText = e.rank > 0 ? e.rank.ToString() : "...";
        var rt = Label(rank, rankText, e.rank >= 100 ? 34 : 44, Color.white, TextAlignmentOptions.Center, true);
        rt.enableAutoSizing = true; rt.fontSizeMin = 20; rt.fontSizeMax = 44;
        Stretch(rt.rectTransform);
        rt.rectTransform.offsetMin = new Vector2(-14, 0); rt.rectTransform.offsetMax = new Vector2(14, 0);

        // Avatar
        var av = NewRect("Avatar", row);
        av.anchorMin = av.anchorMax = new Vector2(0, 0.5f);
        av.anchoredPosition = new Vector2(175, 0);
        av.sizeDelta = new Vector2(96, 96);
        new AvatarView(this, av, 96, false).Set(e.avatarIndex);

        // Name
        var n = Label(row, e.name, 42, Color.white, TextAlignmentOptions.MidlineLeft, false);
        n.enableAutoSizing = true; n.fontSizeMin = 26; n.fontSizeMax = 42;
        n.overflowMode = TextOverflowModes.Ellipsis;
        Stretch(n.rectTransform);
        n.rectTransform.offsetMin = new Vector2(245, 0);
        n.rectTransform.offsetMax = new Vector2(-330, 0);

        // Score pill + sun
        var pill = NewRect("Score", row);
        pill.anchorMin = pill.anchorMax = new Vector2(1, 0.5f);
        pill.pivot = new Vector2(1, 0.5f);
        pill.anchoredPosition = new Vector2(-55, 0);
        pill.sizeDelta = new Vector2(270, 72);
        SetCorner(AddImage(pill.gameObject, roundSprite, NavyDark), 36).raycastTarget = false;
        var s = Label(pill, e.score.ToString("N0"), 40, Color.white, TextAlignmentOptions.MidlineRight, true);
        s.enableAutoSizing = true; s.fontSizeMin = 24; s.fontSizeMax = 40;
        Stretch(s.rectTransform);
        s.rectTransform.offsetMin = new Vector2(20, 0); s.rectTransform.offsetMax = new Vector2(-50, 0);
        if (config.wisdomIcon != null)
        {
            var sun = NewRect("Sun", row);
            sun.anchorMin = sun.anchorMax = new Vector2(1, 0.5f);
            sun.anchoredPosition = new Vector2(-50, 0);
            sun.sizeDelta = new Vector2(90, 90);
            var si = AddImage(sun.gameObject, config.wisdomIcon, Color.white);
            si.preserveAspect = true; si.raycastTarget = false;
        }
    }

    // =====================================================================
    // AVATARS
    // =====================================================================

    private int AvatarCount
    {
        get
        {
            if (config.avatarSprites != null && config.avatarSprites.Length > 0) return config.avatarSprites.Length;
            int n = TileIconCount();
            return n > 0 ? n : 1;
        }
    }

    private bool UsingCustomAvatars => config.avatarSprites != null && config.avatarSprites.Length > 0;

    private int TileIconCount()
    {
        if (config.tileIcons == null || config.tileIcons.entries == null) return 0;
        int n = 0;
        foreach (var e in config.tileIcons.entries) if (e.sprite != null) n++;
        return n;
    }

    private Sprite TileIcon(int index)
    {
        if (config.tileIcons == null || config.tileIcons.entries == null) return null;
        var list = new List<Sprite>();
        foreach (var e in config.tileIcons.entries) if (e.sprite != null) list.Add(e.sprite);
        if (list.Count == 0) return null;
        return list[((index % list.Count) + list.Count) % list.Count];
    }

    private Sprite AvatarSprite(int index)
    {
        int count = AvatarCount;
        int i = ((index % count) + count) % count;
        if (UsingCustomAvatars) return config.avatarSprites[i];
        return TileIcon(i);
    }

    private Color AvatarColor(int index)
    {
        int i = ((index % AvatarCount) + AvatarCount) % AvatarCount;
        return AvatarBgColors[i % AvatarBgColors.Length];
    }

    /// <summary>Gol avatar: safed ring, rangeen background, beech mein icon.</summary>
    private class AvatarView
    {
        public readonly RectTransform root;
        public readonly Image ring;
        private readonly Image bg;
        private readonly Image icon;
        private readonly SocialUI ui;

        public AvatarView(SocialUI ui, RectTransform root, float size, bool thickRing)
        {
            this.ui = ui;
            this.root = root;
            ring = AddImage(root.gameObject, circleSprite, Color.white);
            var b = NewRect("Bg", root);
            Stretch(b, size * (thickRing ? 0.06f : 0.045f));
            bg = AddImage(b.gameObject, circleSprite, Color.white);
            bg.raycastTarget = false;
            if (ui.UsingCustomAvatars) b.gameObject.AddComponent<Mask>().showMaskGraphic = true;

            var ic = NewRect("Icon", b);
            Stretch(ic, ui.UsingCustomAvatars ? 0 : size * 0.16f);
            icon = AddImage(ic.gameObject, null, Color.white);
            icon.preserveAspect = true;
            icon.raycastTarget = false;
        }

        public void Set(int index)
        {
            icon.sprite = ui.AvatarSprite(index);
            icon.enabled = icon.sprite != null;
            bg.color = ui.UsingCustomAvatars ? Color.white : ui.AvatarColor(index);
        }
    }

    // =====================================================================
    // SHARED UI HELPERS
    // =====================================================================

    /// <summary>Full screen gradient + safe area ke andar content. Content RectTransform return karta hai.</summary>
    private RectTransform MakeScreenRoot(string name)
    {
        var screen = NewRect(name, screensRoot);
        Stretch(screen);
        var bg = AddImage(screen.gameObject, gradientSprite, Color.white);
        bg.raycastTarget = true; // neeche Home ke buttons click na hon
        screen.gameObject.AddComponent<CanvasGroup>();

        var safe = NewRect("Safe", screen);
        Stretch(safe);
        safe.gameObject.AddComponent<SafeAreaFitter>();
        screen.gameObject.SetActive(false);
        return safe;
    }

    private void MakeBackButton(RectTransform parent, UnityAction onClick)
    {
        var b = NewRect("Back", parent);
        TopLeft(b, new Vector2(40, -30), new Vector2(130, 130));
        Image img;
        if (config.backButton != null)
        {
            img = AddImage(b.gameObject, config.backButton, Color.white);
            img.preserveAspect = true;
        }
        else
        {
            img = AddImage(b.gameObject, circleSprite, Pink);
            var t = Label(b, "<", 70, Color.white, TextAlignmentOptions.Center, true);
            Stretch(t.rectTransform);
        }
        AddButton(b.gameObject, img, onClick);
    }

    private RectTransform MakePillButton(RectTransform parent, string text, Color fill, UnityAction onClick)
    {
        var b = NewRect(text + "Button", parent);
        var ring = AddImage(b.gameObject, roundSprite, Color.white);
        SetCorner(ring, 70);
        var inner = NewRect("In", b);
        Stretch(inner, 7);
        var img = AddImage(inner.gameObject, roundSprite, fill);
        SetCorner(img, 64);
        img.raycastTarget = false;
        var l = Label(inner, text, 52, Color.white, TextAlignmentOptions.Center, true);
        Stretch(l.rectTransform);
        AddButton(b.gameObject, ring, onClick);
        return b;
    }

    private RectTransform MakeScroll(RectTransform area, float inset, out ScrollRect scroll)
    {
        var viewport = NewRect("Viewport", area);
        Stretch(viewport, inset);
        AddImage(viewport.gameObject, null, Color.clear); // drag pakarne ke liye
        viewport.gameObject.AddComponent<RectMask2D>();

        var content = NewRect("Content", viewport);
        content.anchorMin = new Vector2(0, 1); content.anchorMax = new Vector2(1, 1);
        content.pivot = new Vector2(0.5f, 1);
        content.offsetMin = Vector2.zero; content.offsetMax = Vector2.zero;
        var fitter = content.gameObject.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        scroll = area.gameObject.AddComponent<ScrollRect>();
        scroll.viewport = viewport;
        scroll.content = content;
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Elastic;
        scroll.scrollSensitivity = 30;
        return content;
    }

    private TMP_InputField MakeInput(RectTransform parent)
    {
        var rt = NewRect("NameInput", parent);
        rt.gameObject.SetActive(false);
        var bg = AddImage(rt.gameObject, roundSprite, PopupField);
        SetCorner(bg, 24);

        var area = NewRect("TextArea", rt);
        Stretch(area);
        area.offsetMin = new Vector2(34, 8); area.offsetMax = new Vector2(-34, -8);
        area.gameObject.AddComponent<RectMask2D>();

        var ph = Label(area, "Your name", 44, new Color(1, 1, 1, 0.5f), TextAlignmentOptions.MidlineLeft, false);
        ph.fontStyle = FontStyles.Italic;
        Stretch(ph.rectTransform);
        var txt = Label(area, "", 46, Color.white, TextAlignmentOptions.MidlineLeft, true);
        Stretch(txt.rectTransform);

        var input = rt.gameObject.AddComponent<TMP_InputField>();
        input.textViewport = area;
        input.textComponent = txt;
        input.placeholder = ph;
        input.targetGraphic = bg;
        input.characterLimit = PlayerProfileData.MaxNicknameLength;
        input.lineType = TMP_InputField.LineType.SingleLine;
        input.contentType = TMP_InputField.ContentType.Standard;
        input.caretColor = Color.white;
        input.customCaretColor = true;
        input.caretWidth = 4;
        rt.gameObject.SetActive(true);
        return input;
    }

    private void Open(GameObject screen)
    {
        Localization.ApplyTo(screen); // zaban ke mutabiq text
        screen.SetActive(true);
        screen.transform.SetAsLastSibling();
        if (editPopup != null && screen != editPopup && editPopup.activeSelf) editPopup.transform.SetAsLastSibling();
        StartCoroutine(FadeIn(screen));
    }

    private IEnumerator FadeIn(GameObject screen)
    {
        var cg = screen.GetComponent<CanvasGroup>();
        if (cg == null) cg = screen.AddComponent<CanvasGroup>();
        Transform box = screen.transform.childCount > 0 ? screen.transform.GetChild(0) : null;
        bool popup = screen == editPopup;
        float t = 0;
        while (t < 0.18f)
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(t / 0.18f);
            cg.alpha = k;
            if (popup && box != null) box.localScale = Vector3.one * Mathf.Lerp(0.85f, 1f, 1f - (1f - k) * (1f - k));
            yield return null;
        }
        cg.alpha = 1;
        if (popup && box != null) box.localScale = Vector3.one;
    }

    private static Canvas MakeCanvas(string name, int order)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = order;
        var scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080, 1920);
        scaler.matchWidthOrHeight = 0.5f;
        go.AddComponent<GraphicRaycaster>();
        go.AddComponent<ResponsiveCanvas>(); // har phone par sahi size
        return canvas;
    }

    private static RectTransform NewRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = 5; // UI
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        return rt;
    }

    private static void Stretch(RectTransform rt, float inset = 0)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = new Vector2(inset, inset);
        rt.offsetMax = new Vector2(-inset, -inset);
    }

    private static void Center(RectTransform rt, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
    }

    private static void Anchor(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
    }

    /// <summary>Top-left corner se (x, y) par, pivot top-left.</summary>
    private static void TopLeft(RectTransform rt, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
        rt.pivot = new Vector2(0, 1);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
    }

    /// <summary>Poori width (left/right margin ke saath), top se y par, given height.</summary>
    private static void TopStretch(RectTransform rt, float left, float right, float y, float height)
    {
        rt.anchorMin = new Vector2(0, 1); rt.anchorMax = new Vector2(1, 1);
        rt.pivot = new Vector2(0.5f, 1);
        rt.offsetMin = new Vector2(left, y - height);
        rt.offsetMax = new Vector2(-right, y);
    }

    private static Image AddImage(GameObject go, Sprite sprite, Color color)
    {
        var img = go.AddComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        if (sprite != null && sprite.border != Vector4.zero) img.type = Image.Type.Sliced;
        return img;
    }

    /// <summary>Rounded sprite ke kono ki golai (canvas units mein).</summary>
    private static Image SetCorner(Image img, float radius)
    {
        if (img.sprite != null && img.sprite.border.x > 0)
        {
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = img.sprite.border.x / Mathf.Max(1f, radius);
        }
        return img;
    }

    private static TMP_Text Label(Transform parent, string text, float size, Color color, TextAlignmentOptions align, bool bold)
    {
        var rt = NewRect("Text", parent);
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        t.text = text;
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
        t.enableWordWrapping = false;
        t.raycastTarget = false;
        return t;
    }

    private static Button AddButton(GameObject go, Graphic target, UnityAction onClick)
    {
        var b = go.AddComponent<Button>();
        b.targetGraphic = target;
        var colors = b.colors;
        colors.pressedColor = new Color(0.82f, 0.82f, 0.82f, 1f);
        b.colors = colors;
        if (onClick != null) b.onClick.AddListener(onClick);
        go.AddComponent<SocialPressScale>();
        return b;
    }

    // ---------------- Generated sprites ----------------

    private static void MakeSprites()
    {
        if (roundSprite == null) roundSprite = MakeRounded(96, 46);
        if (circleSprite == null) circleSprite = MakeCircle(256);
        if (gradientSprite == null) gradientSprite = MakeGradient(BgTop, BgBottom);
    }

    private static Sprite MakeRounded(int size, int radius)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        var px = new Color32[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float cx = Mathf.Clamp(x + 0.5f, radius, size - radius);
                float cy = Mathf.Clamp(y + 0.5f, radius, size - radius);
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                byte a = (byte)(Mathf.Clamp01(radius - d + 0.5f) * 255);
                px[y * size + x] = new Color32(255, 255, 255, a);
            }
        tex.SetPixels32(px);
        tex.Apply();
        float b = radius + 1;
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100, 0,
            SpriteMeshType.FullRect, new Vector4(b, b, b, b));
    }

    private static Sprite MakeCircle(int size)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        var px = new Color32[size * size];
        float r = size * 0.5f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r));
                byte a = (byte)(Mathf.Clamp01(r - d) * 255);
                px[y * size + x] = new Color32(255, 255, 255, a);
            }
        tex.SetPixels32(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100);
    }

    private static Sprite MakeGradient(Color top, Color bottom)
    {
        const int h = 64;
        var tex = new Texture2D(1, h, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        for (int y = 0; y < h; y++) tex.SetPixel(0, y, Color.Lerp(bottom, top, y / (h - 1f)));
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, 1, h), new Vector2(0.5f, 0.5f), 100);
    }

    private static Color Hex(string hex)
    {
        ColorUtility.TryParseHtmlString(hex, out Color c);
        return c;
    }
}
