// Think Fuel app shell: starts automatically with any scene, builds the header, content area,
// banner ad slot and bottom navigation, and switches between screens.
using System;
using System.Collections.Generic;
using System.Linq;
using ThinkFuel.Core;
using ThinkFuel.Online;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ThinkFuel.UI
{
    public partial class App : MonoBehaviour
    {
        static App instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (instance != null) return;
            var go = new GameObject("Think Fuel");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<App>();
        }

        const string SaveKey = "thinkfuel.progress";
        const float HeaderH = 62, BannerH = 50, NavH = 74;

        PlayerProgress P;
        readonly System.Random rand = new System.Random();
        RectTransform safe, header, content, nav, overlay;
        Text levelText; RectTransform fuelFill; RectTransform avatarSlot;
        GameObject menu;
        string currentTab = "home";
        Action currentScreen;

        void Start()
        {
            Application.targetFrameRate = 60;
            Screen.orientation = ScreenOrientation.Portrait;   // portrait only (also set in the build settings)
            Theme.Load();
            WordData.Load(n => { var t = Resources.Load<TextAsset>("Words/" + n); return t != null ? t.text : null; });
            P = LoadProgress();
            P.RollDay(DateTime.Today);
            EnsureEventSystem();
            var cam = Camera.main;
            if (cam != null) { cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = OrbitNorth.Studio.OrbitNorthIntro.Navy; }
            // The OrbitNorth studio intro plays first (shared files from C:\Server\studio\intro, never edited here).
            // Then, at first launch, Apple's tracking question (Online/Tracking.cs; Mike, Dec 15 2026), before the menu
            // and before ads start. The intro's white (or navy) holds behind the prompt until the player answers.
            StartCoroutine(OrbitNorth.Studio.OrbitNorthIntro.Play(played =>
            {
                bool answered = false;
                if (played) StartCoroutine(FadeFromWhite(() => answered));
                StartCoroutine(ThinkFuel.Online.Tracking.Ask(() =>
                {
                    answered = true;
                    BuildShell();
                    ConnectServer();
                    if (P.HeroChosen) Show(Home, "home"); else Show(HeroPicker, "");
                }));
            }));
        }

        /// <summary>A full intro ends on white: fade the first screen in from white (once ready says it's built).</summary>
        System.Collections.IEnumerator FadeFromWhite(Func<bool> ready = null)
        {
            var go = new GameObject("FadeFromWhite", typeof(Canvas), typeof(CanvasGroup));
            go.transform.SetParent(transform, false);
            var c = go.GetComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = 31000;
            var group = go.GetComponent<CanvasGroup>(); group.blocksRaycasts = false; group.interactable = false;
            var img = new GameObject("White", typeof(RectTransform), typeof(Image));
            img.transform.SetParent(go.transform, false);
            var r = (RectTransform)img.transform; r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero;
            var im = img.GetComponent<Image>(); im.color = Color.white; im.raycastTarget = false;
            while (ready != null && !ready()) yield return null;
            float d = OrbitNorth.Studio.OrbitNorthIntro.WhiteFadeSeconds, t = 0f;
            while (t < d) { t += Time.unscaledDeltaTime; group.alpha = 1f - Mathf.Clamp01(t / d); yield return null; }
            Destroy(go);
        }

        // ---------- persistence ----------
        PlayerProgress LoadProgress()
        {
            var json = PlayerPrefs.GetString(SaveKey, "");
            PlayerProgress p = null;
            if (!string.IsNullOrEmpty(json)) { try { p = JsonUtility.FromJson<PlayerProgress>(json); } catch (Exception) { p = null; } }
            p = p ?? new PlayerProgress();
            p.RollDay(DateTime.Today);   // also grows saves from the 5-daily days to the current count
            return p;
        }
        void Save() { PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(P)); PlayerPrefs.Save(); MarkCloudDirty(); }

        // ---------- shell ----------
        void BuildShell()
        {
            var cam = Camera.main;
            if (cam != null) { cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Theme.Paper; }

            EnsureEventSystem();

            var canvasGo = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(390, 844); scaler.matchWidthOrHeight = 0;

            var bg = K.Img(canvasGo.transform, "Background", Theme.Paper); bg.raycastTarget = false;
            K.Raw(bg.transform, "Texture", Theme.Grunge, new Color(1, 1, 1, .12f)).uvRect = new UnityEngine.Rect(0, 0, 2, 4);

            safe = K.Rect(canvasGo.transform, "SafeArea");
            var sa = Screen.safeArea;
            K.Place(safe, sa.xMin / Screen.width, sa.yMin / Screen.height, sa.xMax / Screen.width, sa.yMax / Screen.height);

            header = K.Strip(K.Rect(safe, "Header"), true, HeaderH);
            content = K.Rect(safe, "Content");
            content.offsetMin = new Vector2(0, BannerH + NavH); content.offsetMax = new Vector2(0, -HeaderH);
            // The ad banner sits at the very bottom (where LevelPlay puts it), the tab bar just above.
            BuildBanner(K.Strip(K.Rect(safe, "Banner"), false, BannerH));
            nav = K.Strip(K.Rect(safe, "Nav"), false, NavH, BannerH);
            overlay = K.Rect(canvasGo.transform, "Overlay");
            BuildHeader();
        }

        void EnsureEventSystem()
        {
            if (FindAnyEventSystem() == null)
            {
                var es = new GameObject("EventSystem", typeof(EventSystem));
                if (Application.isPlaying) DontDestroyOnLoad(es);   // the self-checks draw screens in edit mode
                // Use the new Input System's UI module if the project uses it, otherwise the classic one.
                var inputSystemModule = Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");
                if (inputSystemModule != null) es.AddComponent(inputSystemModule); else es.AddComponent<StandaloneInputModule>();
            }
        }

        static EventSystem FindAnyEventSystem() { return EventSystem.current != null ? EventSystem.current : FindAnyObjectByType<EventSystem>(); }

        void BuildHeader()
        {
            K.Clear(header);
            var bar = K.Img(header, "Bar", Theme.Hex("0e0d0c")); bar.raycastTarget = false;
            var tex = K.Raw(bar.transform, "Grunge", Theme.Grunge, new Color(1, 1, 1, .5f));
            var slash = K.Img(bar.transform, "Slash", Theme.Hex("8e1a1a"));
            slash.rectTransform.anchorMin = slash.rectTransform.anchorMax = new Vector2(.6f, .5f);
            slash.rectTransform.sizeDelta = new Vector2(10, HeaderH * 1.4f); slash.rectTransform.localEulerAngles = new Vector3(0, 0, -14);
            K.Strip(K.Img(bar.transform, "Underline", Theme.Hex("8e1a1a")).rectTransform, false, 3);

            var logo = K.Inked(K.Label(header, "THINK FUEL", Theme.Display, 34, Theme.Gold, TextAnchor.MiddleLeft, true), 3, Theme.Pow);
            K.Place(logo.rectTransform, 0, 0, .56f, 1); logo.rectTransform.offsetMin = new Vector2(14, 6); logo.rectTransform.offsetMax = new Vector2(0, -4);

            levelText = K.Label(header, "", Theme.Display, 16, Theme.Ink, TextAnchor.MiddleRight);
            K.Place(levelText.rectTransform, .58f, 0, .67f, 1);
            var tank = K.Rect(header, "Tank"); K.Place(tank, .685f, .38f, .84f, .62f);
            K.Img(tank, "Edge", Theme.Ink); var hole = K.Img(tank, "Hole", Color.black); K.Place(hole.rectTransform, 0, 0, 1, 1, 2);
            var fill = K.Img(hole.transform, "Fill", Theme.Yellow); fuelFill = fill.rectTransform;
            // Tap the level and tank to see what they mean and how far through the puzzles you are.
            var levelTap = K.Rect(header, "LevelTap"); K.Place(levelTap, .57f, 0, .86f, 1);
            K.Button(levelTap, () => { CloseMenu(); Show(ProgressScreen, currentTab); });

            avatarSlot = K.Rect(header, "Avatar");
            avatarSlot.anchorMin = avatarSlot.anchorMax = new Vector2(1, .5f); avatarSlot.pivot = new Vector2(1, .5f);
            avatarSlot.sizeDelta = new Vector2(46, 46); avatarSlot.anchoredPosition = new Vector2(-12, 0);
            K.Button(avatarSlot, ToggleMenu);
            HolidayHeader(bar);   // holiday colours and snow or leaves (HolidayLook.cs)
            UpdateHud();
        }

        void UpdateHud()
        {
            if (levelText == null) return;
            levelText.text = "LV " + P.Level;
            fuelFill.anchorMax = new Vector2(Mathf.Clamp01(P.Fuel / 100f), 1);
            for (int i = avatarSlot.childCount - 1; i >= 0; i--) Destroy(avatarSlot.GetChild(i).gameObject);
            Avatar(avatarSlot, P.HeroGender, Theme.Yellow);
        }

        /// <summary>Round picture of the player (their own photo if they chose one, else the hero's face) with a coloured ring.</summary>
        void Avatar(RectTransform slot, string gender, Color ring)
        {
            var ringImg = K.Raw(slot, "Ring", Theme.Circle, ring);
            var maskRt = K.Rect(slot, "Mask"); K.Place(maskRt, .09f, .09f, .91f, .91f);
            var maskImg = maskRt.gameObject.AddComponent<Image>();
            maskImg.sprite = Sprite.Create(Theme.Circle, new UnityEngine.Rect(0, 0, Theme.Circle.width, Theme.Circle.height), new Vector2(.5f, .5f));
            maskImg.raycastTarget = false;
            maskRt.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            var own = Photo();
            if (own != null) K.Raw(maskRt, "Face", own); // the player's own picture (ProfilePhoto.cs)
            else { var face = K.Raw(maskRt, "Face", Theme.Hero(gender)); face.uvRect = Theme.Face(gender); }
        }

        /// <summary>Beta builds (TestFlight): a BETA banner instead of the ad slot, ad screens marked as previews, the ad
        /// test suite in Settings. A release build (scripting define THINKFUEL_RELEASE, set in the cloud build target or by
        /// its THINKFUEL_RELEASE=1 variable: see CloudBuild.cs) turns all of that off and shows real ads.</summary>
#if THINKFUEL_RELEASE
        public const bool Beta = false;
#else
        public const bool Beta = true;
#endif

        /// <summary>True once in-app purchases exist (none yet: game.json in_app_purchases is empty). Until then
        /// REMOVE ADS stays out of the menu, in beta and release alike.</summary>
        public const bool StoreReady = false;

        void BuildBanner(RectTransform rt)
        {
            var b = K.Img(rt, "Ad", Theme.Hex("17171a")); b.raycastTarget = false;
            K.Raw(b.transform, "Grunge", Theme.Grunge, new Color(1, 1, 1, .5f));
            K.Strip(K.Img(b.transform, "TopRule", Color.black).rectTransform, true, 2);
            K.Strip(K.Img(b.transform, "BottomRule", Color.black).rectTransform, false, 2);
            if (Beta)
            {
                // Tap to report a bug or suggest something.
                var bt = K.Label(b.transform, "BETA · THANKS FOR TESTING · TAP TO SEND FEEDBACK", Theme.Display, 15, Theme.Yellow, TextAnchor.MiddleCenter, true);
                bt.rectTransform.offsetMin = new Vector2(8, 0); bt.rectTransform.offsetMax = new Vector2(-8, 0);
                b.raycastTarget = true; K.Button((RectTransform)b.transform, () => { helpFrom = currentTab; Show(HelpSupport, null); });
                return;
            }
            var t = K.Label(b.transform, P.IsVip ? "VIP · NO ADS" : "THINK FUEL", Theme.Display, 15, P.IsVip ? Theme.Gold : Theme.Hex("cdbf9c"), TextAnchor.MiddleCenter);
        }

        void BuildNav()
        {
            K.Clear(nav);
            var bg = K.Img(nav, "Bar", Theme.Hex("0d0d0f")); bg.raycastTarget = false;
            K.Raw(bg.transform, "Grunge", Theme.Grunge, new Color(1, 1, 1, .35f));
            // Same order as the home tiles.
            var tabs = new[] { "home", "daily", "cards", "puzzles", "words", "friends" };
            var names = new[] { "HOME", "DAILY", "CARDS", "PUZZLES", "WORDS", "PVP" };
            var colors = new[] { Theme.Pow, Theme.Daily, Theme.Cards, Theme.Puzzles, Theme.Words, Theme.Friends };
            int n = tabs.Length;
            for (int k = 0; k < n; k++)
            {
                int kk = k; var cell = K.Rect(nav, names[k]);
                K.Place(cell, k / (float)n, 0, (k + 1) / (float)n, 1, 3);
                RectTransform face = cell;
                if (tabs[k] == currentTab) face = K.Panel(cell, Color.Lerp(colors[k], Color.black, .3f), 3, 2, .8f);
                var t = K.Inked(K.Label(face, names[k], Theme.Display, 19, tabs[k] == currentTab ? Theme.Ink : Theme.Hex("cdbf9c"), TextAnchor.MiddleCenter, true), 2, null, false);
                K.Place(t.rectTransform, 0, 0, 1, 1, 3);
                K.Button(cell, () => GoTab(tabs[kk]));
            }
        }

        void GoTab(string tab)
        {
            switch (tab)
            {
                case "daily": Show(DailyList, tab); break;
                case "cards": Show(CardsList, tab); break;
                case "puzzles": Show(PuzzleList, tab); break;
                case "friends": Show(PvpScreen, tab); break;
                case "words": Show(WordsList, tab); break;
                default: Show(Home, "home"); break;
            }
            if (tab == "friends" || tab == "home" || tab == "daily") { var _ = RefreshOnline(); }
        }

        /// <summary>Clears the content area and builds a screen. tab = which nav button is lit.</summary>
        void Show(Action build, string tab)
        {
            CloseMenu(); playing = null; golf = null; four = null; onlineGame = null; timerRunning = false; racing = null;
            if (tab != null) currentTab = tab;
            currentScreen = build;
            K.Clear(content);
            BuildNav();
            build();
        }

        // ---------- home ----------
        void Home()
        {
            int done = 0; foreach (var d in P.DailyDone) if (d) done++;
            var area = K.Rect(content, "Home"); K.Place(area, 0, 0, 1, 1, 10);

            // Hero art blended into the page, with the mission caption overlapping on the right.
            var heroRow = K.Rect(area, "HeroRow"); K.Place(heroRow, 0, .6f, 1, 1);
            var glow = K.Raw(heroRow, "Glow", Theme.Circle, new Color(.35f, .65f, 1f, .16f)); K.Place(glow.rectTransform, -.15f, -.1f, .75f, 1.1f);
            var art = K.Rect(heroRow, "Art");
            art.anchorMin = new Vector2(0, -.02f); art.anchorMax = new Vector2(0, 1.02f); art.pivot = new Vector2(0, .5f);
            art.offsetMin = art.offsetMax = Vector2.zero; art.anchoredPosition = new Vector2(-8, 0);
            K.Raw(art, "Hero", Theme.Hero(P.HeroGender));
            var fit = art.gameObject.AddComponent<AspectRatioFitter>(); fit.aspectMode = AspectRatioFitter.AspectMode.HeightControlsWidth; fit.aspectRatio = 505f / 556f;
            var fadeR = K.Raw(art, "FadeRight", Theme.FadeRight); K.Place(fadeR.rectTransform, .62f, 0, 1.01f, 1);
            var fadeD = K.Raw(art, "FadeDown", Theme.FadeDown); K.Place(fadeD.rectTransform, 0, -.01f, 1, .22f);
            heroRow.gameObject.AddComponent<RectMask2D>();

            var cap = K.Rect(heroRow, "Mission"); K.Place(cap, .47f, .5f, .975f, .98f);
            cap.localEulerAngles = new Vector3(0, 0, 1.5f);
            var capIn = K.Panel(cap, Theme.Mustard, 6, 3, .85f);
            var holidayToday = Holidays.For(DateTime.Today);
            var title = K.Label(capIn, done >= Daily.Count ? "CLEAN SWEEP." : holidayToday != null ? holidayToday.Name : "TODAY'S MISSION", Theme.Display, 26, Theme.Hex("141414"), TextAnchor.UpperLeft, true);
            K.Place(title.rectTransform, 0, .62f, 1, 1); title.rectTransform.offsetMin = new Vector2(10, 0); title.rectTransform.offsetMax = new Vector2(-8, -8);
            int left = Daily.Count - done;
            string body = left <= 0 ? "All " + Daily.Count + " daily puzzles cleared. Time to take down a friend."
                : (left == 1 ? "1 puzzle stands" : left + " puzzles stand") + " between you and a clean sweep. " + RivalLine();
            var bodyT = K.Label(capIn, body, Theme.Body, 19, Theme.Hex("141414"), TextAnchor.UpperLeft, true);
            K.Place(bodyT.rectTransform, 0, 0, 1, .64f); bodyT.rectTransform.offsetMin = new Vector2(10, 8); bodyT.rectTransform.offsetMax = new Vector2(-8, 0);

            HomeBoard(heroRow);

            // Section tiles (Mike, Dec 5 2026): two rows of two, RANDOM GAME across, then PVP and ACTIVE GAMES side by side.
            var tiles = K.Rect(area, "Tiles"); K.Place(tiles, 0, .15f, 1, .585f);
            Tile(tiles, 0, 2 / 3f, .5f, 1, "DAILY CHALLENGES", (holidayToday != null ? holidayToday.SearchTheme + " PUZZLES \u00b7 " : "") + done + "/" + Daily.Count + " DONE TODAY", Theme.Daily, () => Show(DailyList, "daily"));
            Tile(tiles, .5f, 2 / 3f, 1, 1, "CARD GAMES", "GOLF, KLONDIKE, FREECELL", Theme.Cards, () => Show(CardsList, "cards"));
            Tile(tiles, 0, 1 / 3f, .5f, 2 / 3f, "PUZZLE GAMES", "8 PUZZLES · PACKS · LEADERBOARD", Theme.Puzzles, () => Show(PuzzleList, "puzzles"));
            Tile(tiles, .5f, 1 / 3f, 1, 2 / 3f, "WORD GAMES", "SEARCH, CROSSWORD, SCRAMBLE", Theme.Words, () => Show(WordsList, "words"));
            Tile(tiles, 0, 0, 1, 1 / 3f, "RANDOM GAME", "A PUZZLE, WORD OR CARD GAME PICKED FOR YOU", Theme.Daily, RandomGame);

            // Mike, Dec 14 2026: ADD FRIENDS (the old invite row) is gone from home; inviting lives on the Friends page.
            // ACTIVE GAMES takes its place and flashes while games wait on the player (ActiveGames.cs).
            string psub = !ServerLink.Online ? "PRACTICE VS. COMPUTER" : "NEW GAME · FRIENDS OR RANDOM";
            var bottom = K.Rect(area, "Social"); K.Place(bottom, 0, 0, 1, .135f);
            Tile(bottom, 0, 0, .5f, 1, "PVP", psub, Theme.Friends, () => { if (ServerLink.Online) GoTab("friends"); else StartFourDown(); });
            ActiveGamesTile(bottom, .5f, 0, 1, 1);
            HolidayHome(area);
        }

        /// <summary>RANDOM GAME on home: a random deal of a card game, or a quick play of a puzzle or word game
        /// (those use a free quick play, or a video for 3 more, like QUICK PLAY on a game's page).</summary>
        void RandomGame()
        {
            var pool = new List<string>();
            foreach (var g in CardGames) pool.Add("card:" + g);
            foreach (var g in Daily.Logic) pool.Add(g);
            if (WordData.Loaded) foreach (var g in Daily.WordGames) pool.Add(g);
            string pick = pool[UnityEngine.Random.Range(0, pool.Count)];
            if (pick.StartsWith("card:")) { string cg = pick.Substring(5); Toast(CardNames[Array.IndexOf(CardGames, cg)]); StartCard(cg, false); return; }
            string game = pick;
            Action go = () => { P.FreePuzzlesLeft--; Save(); Toast(TypeNames[game]); StartPuzzle(Packs.Create(game, 1000 + (int)(DateTime.Now.Ticks % 100000), 4), false, 4); };
            if (P.FreePuzzlesLeft > 0) go(); else Rewarded("3 more puzzles", () => { P.FreePuzzlesLeft += 3; Save(); go(); });
        }

        // ---------- home leaderboard ----------
        // A small "this week" board under the mission card: the top 3 and your own rank. Tap for the full board.
        static PackBoard homeBoard; static float homeBoardAt = -999;

        void HomeBoard(RectTransform heroRow)
        {
            var lb = K.Rect(heroRow, "Board"); K.Place(lb, .47f, .02f, .975f, .46f);
            lb.localEulerAngles = new Vector3(0, 0, -1f);
            var inner = K.Panel(lb, Theme.Panel, 6, 3, .85f);
            var head = K.Inked(K.Label(inner, "LEADERBOARD · THIS WEEK", Theme.Display, 18, Theme.Gold, TextAnchor.MiddleLeft, true), 1.5f, null, false);
            K.Place(head.rectTransform, 0, .76f, 1, 1); head.rectTransform.offsetMin = new Vector2(8, 0); head.rectTransform.offsetMax = new Vector2(-6, -2);
            var rows = K.Rect(inner, "Rows"); K.Place(rows, 0, 0, 1, .76f); rows.offsetMin = new Vector2(8, 3); rows.offsetMax = new Vector2(-6, 0);
            K.Button(lb, () => Show(() => LeaderboardScreen("week"), "puzzles"));

            if (!ServerLink.Online) { BoardLine(rows, .5f, 1, "You're offline", Theme.Soft, false); BoardLine(rows, 0, .5f, "Connect to see who's on top", Theme.Soft, false); return; }
            if (homeBoard != null) FillHomeBoard(rows, homeBoard);
            else BoardLine(rows, .5f, 1, "Loading...", Theme.Soft, false);
            if (homeBoard == null || Time.realtimeSinceStartup - homeBoardAt > 120) FetchHomeBoard(rows);
        }

        async void FetchHomeBoard(RectTransform rows)
        {
            homeBoardAt = Time.realtimeSinceStartup;
            var b = await ServerLink.PackLeaderboard("week");
            if (b != null) homeBoard = b;
            if (rows == null) return;   // the player left the home screen
            if (homeBoard != null) FillHomeBoard(rows, homeBoard);
            else { homeBoardAt = -999; K.Clear(rows); BoardLine(rows, .5f, 1, "Couldn't load the board", Theme.Soft, false); BoardLine(rows, 0, .5f, "Tap for the full board", Theme.Soft, false); }
        }

        void FillHomeBoard(RectTransform rows, PackBoard b)
        {
            K.Clear(rows);
            if (b.rows == null || b.rows.Length == 0) { BoardLine(rows, .5f, 1, "No points yet this week", Theme.Soft, false); BoardLine(rows, 0, .5f, "Solve a pack puzzle to lead!", Theme.Yellow, false); return; }
            int n = Mathf.Min(3, b.rows.Length);
            for (int i = 0; i < n; i++)
            {
                var r = b.rows[i];
                string nm = (r.name ?? "Player").ToUpperInvariant(); if (nm.Length > 12) nm = nm.Substring(0, 12);
                BoardLine(rows, 1 - (i + 1) / 4f, 1 - i / 4f, "#" + r.rank + "  " + nm + (r.you ? " (YOU)" : ""), r.you ? Theme.Gold : Theme.Ink, true, r.score + "");
            }
            string you = b.you != null && b.you.rank > 0 ? "YOU: #" + b.you.rank + " · " + b.you.score + " PTS" : "YOU: NOT RANKED YET";
            BoardLine(rows, 0, .25f, you, Theme.Yellow, true);
        }

        void BoardLine(RectTransform parent, float y0, float y1, string text, Color color, bool display, string right = null)
        {
            var t = K.Label(parent, text, display ? Theme.Display : Theme.Body, display ? 17 : 16, color, TextAnchor.MiddleLeft, true);
            K.Place(t.rectTransform, 0, y0, right != null ? .78f : 1, y1);
            if (right != null)
            {
                var s = K.Label(parent, right, Theme.Display, 17, Theme.Yellow, TextAnchor.MiddleRight, true);
                K.Place(s.rectTransform, .78f, y0, 1, y1);
            }
        }

        string RivalLine()
        {
            int n = OnlineYourTurnCount();
            if (n == 0) return "";
            return n == 1 ? "1 rival is waiting on your move." : n + " rivals are waiting on your move.";
        }

        /// <summary>A section tile filling [x0,x1] x [y0,y1] of its parent (fractions, y up).</summary>
        void Tile(RectTransform parent, float x0, float y0, float x1, float y1, string title, string sub, Color color, Action onTap)
        {
            var rt = K.Rect(parent, title);
            K.Place(rt, x0, y0, x1, y1);
            rt.offsetMin = new Vector2(x0 <= 0 ? 0 : 7, y0 <= 0 ? 0 : 7); rt.offsetMax = new Vector2(x1 >= 1 ? -4 : -7, y1 >= 1 ? -4 : -7);
            var inner = K.Panel(rt, Color.Lerp(color, Color.black, .15f), 5, 3, .9f);
            var t = K.Inked(K.Label(inner, title, Theme.Display, 30, Theme.Ink, TextAnchor.UpperLeft, true), 3);
            K.Place(t.rectTransform, 0, .42f, 1, 1); t.rectTransform.offsetMin = new Vector2(10, 0); t.rectTransform.offsetMax = new Vector2(-8, -8);
            var s = K.Inked(K.Label(inner, sub, Theme.Display, 15, Theme.Ink, TextAnchor.LowerLeft, true), 2, null, false);
            K.Place(s.rectTransform, 0, 0, 1, .4f); s.rectTransform.offsetMin = new Vector2(10, 8); s.rectTransform.offsetMax = new Vector2(-8, 0);
            K.Button(rt, onTap);
        }

        /// <summary>A list row: badge, title and subtitle, and a tag on the right.</summary>
        void ListRow(RectTransform rt, string badge, string title, string sub, string tag, Color color, Action onTap)
        {
            var inner = K.Panel(rt, Theme.Panel, 4, 3, .8f);
            var badgeRt = K.Rect(inner, "Badge"); K.Place(badgeRt, 0, .15f, 0, .85f);
            badgeRt.offsetMin = new Vector2(10, 0); badgeRt.offsetMax = new Vector2(52, 0);
            var b = K.Panel(badgeRt, color, 2, 2, .6f);
            K.Inked(K.Label(b, badge, Theme.Display, 22, Theme.Ink, TextAnchor.MiddleCenter, true), 2, null, false);
            var t = K.Label(inner, title, Theme.Display, 20, Theme.Ink, TextAnchor.LowerLeft, true);
            K.Place(t.rectTransform, 0, .48f, .72f, 1); t.rectTransform.offsetMin = new Vector2(64, 0); t.rectTransform.offsetMax = new Vector2(0, -4);
            var s = K.Label(inner, sub, Theme.Body, 16, Theme.Soft, TextAnchor.UpperLeft, true);
            K.Place(s.rectTransform, 0, 0, .72f, .48f); s.rectTransform.offsetMin = new Vector2(64, 4);
            if (!string.IsNullOrEmpty(tag))
            {
                var tagRt = K.Rect(inner, "Tag"); K.Place(tagRt, .74f, .2f, 1, .8f); tagRt.offsetMax = new Vector2(-10, 0);
                var tg = K.Panel(tagRt, tag == "DONE" || tag == "WAIT" ? Color.black : color, 2, 2, .6f);
                K.Inked(K.Label(tg, tag, Theme.Display, 20, Theme.Ink, TextAnchor.MiddleCenter, true), 2, null, false);
            }
            if (onTap != null) K.Button(rt, onTap);
        }

        // ---------- account menu ----------
        void ToggleMenu() { if (menu != null) CloseMenu(); else OpenMenu(); }
        void CloseMenu() { if (menu != null) Destroy(menu); menu = null; }
        void OpenMenu()
        {
            Sfx.Open();
            var shield = K.Rect(overlay, "MenuShield"); menu = shield.gameObject;
            var tapOut = shield.gameObject.AddComponent<Image>(); tapOut.color = new Color(0, 0, 0, .35f);
            K.Button(shield, CloseMenu);
            var box = K.Rect(shield, "Menu");
            box.anchorMin = box.anchorMax = new Vector2(1, 1); box.pivot = new Vector2(1, 1);
            const float menuH = 434, headPx = 72;
            box.sizeDelta = new Vector2(250, menuH);
            var sa = Screen.safeArea; float topInset = (Screen.height - sa.yMax) / Screen.height * 844f;
            box.anchoredPosition = new Vector2(-10, -(HeaderH + 6 + topInset));
            box.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0);
            K.Button(box, () => { }); // taps inside the menu don't close it
            var inner = K.Panel(box, Theme.Panel, 6, 3, .7f);
            box.Find("Shadow").GetComponent<Image>().color = Theme.Pow;
            float headTop = 1 - headPx / menuH;
            var head = K.Rect(inner, "Head"); K.Place(head, 0, headTop, 1, 1, 8);
            var av = K.Rect(head, "Avatar"); av.anchorMin = new Vector2(0, .5f); av.anchorMax = new Vector2(0, .5f); av.pivot = new Vector2(0, .5f); av.sizeDelta = new Vector2(56, 56);
            Avatar(av, P.HeroGender, Theme.Yellow);
            K.Button(av, OpenPictureDialog); // tap the picture to change it
            var name = K.Label(head, (string.IsNullOrEmpty(P.PlayerName) ? "YOUR ACCOUNT" : P.PlayerName.ToUpperInvariant()) + "\nLevel " + P.Level, Theme.Display, 20, Theme.Ink, TextAnchor.MiddleLeft, true);
            name.rectTransform.offsetMin = new Vector2(66, 0);
            int asks = IncomingCount(), unreadMsgs = UnreadTotal();
            string friendsItem = "FRIENDS" + (asks > 0 ? " (" + asks + " NEW)" : unreadMsgs > 0 ? " (" + unreadMsgs + " MSG)" : "");
            var items = new[] { "CHANGE HERO", friendsItem, ServerLink.AppleLinked ? "ACCOUNT \u00b7 SAVED TO CLOUD" : "SIGN IN TO SAVE PROGRESS", InboxUnread() > 0 ? "MESSAGES (" + InboxUnread() + " NEW)" : "MESSAGES", "REMOVE ADS", "SETTINGS", "HELP" };
            Action[] acts = {
                () => Show(HeroPicker, ""),
                () => { CloseMenu(); friendsTab = "friends"; Show(FriendsList, ""); },
                OpenAccountDialog,
                () => { CloseMenu(); Show(InboxScreen, ""); },
                () => { CloseMenu(); Toast("Remove ads: in-app purchase goes here"); },
                OpenSettings,
                OpenHelp
            };
            if (!StoreReady)
            {
                // No store yet: leave Remove Ads out of the menu.
                items = items.Where(x => x != "REMOVE ADS").ToArray();
                acts = new[] { acts[0], acts[1], acts[2], acts[3], acts[5], acts[6] };
            }
            for (int k = 0; k < items.Length; k++)
            {
                int kk = k; var it = K.Rect(inner, items[k]);
                float step = headTop / items.Length;
                K.Place(it, 0, headTop - (k + 1) * step, 1, headTop - k * step); it.offsetMin = new Vector2(8, 3); it.offsetMax = new Vector2(-8, -3);
                var edge = K.Img(it, "Edge", new Color(1, 1, 1, .16f)); var fill = K.Img(it, "Fill", Theme.Panel); K.Place(fill.rectTransform, 0, 0, 1, 1, 2);
                var t = K.Label(fill.transform, items[k], Theme.Display, 17, Theme.Ink, TextAnchor.MiddleLeft, true); t.rectTransform.offsetMin = new Vector2(10, 0);
                K.Button(it, () => acts[kk]());
            }
        }

        // ---------- shared ----------
        bool AddFuel(int amount)
        {
            int before = P.Level;
            bool up = P.AddFuel(amount);
            if (up) for (int lv = before + 1; lv <= P.Level; lv++) LevelReward(lv);
            Save(); UpdateHud();
            if (up && ServerLink.Online) { var _ = ServerLink.SetLevel(P.Level); }
            return up;
        }
        int DailyDoneCount() { P.MatchDailyTypes(Daily.TypesFor(DateTime.Today)); int n = 0; foreach (var d in P.DailyDone) if (d) n++; return n; }
    }
}
