// Think Fuel app shell: starts automatically with any scene, builds the header, content area,
// banner ad slot and bottom navigation, and switches between screens.
using System;
using System.Collections.Generic;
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
            Theme.Load();
            WordData.Load(n => { var t = Resources.Load<TextAsset>("Words/" + n); return t != null ? t.text : null; });
            P = LoadProgress();
            P.RollDay(DateTime.Today);
            EnsureEventSystem();
            var cam = Camera.main;
            if (cam != null) { cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = OrbitNorth.Studio.OrbitNorthIntro.Navy; }
            // The OrbitNorth studio intro plays first (shared files from C:\Server\studio\intro, never edited here).
            StartCoroutine(OrbitNorth.Studio.OrbitNorthIntro.Play(played =>
            {
                BuildShell();
                ConnectServer();
                if (P.HeroChosen) Show(Home, "home"); else Show(HeroPicker, "");
                if (played) StartCoroutine(FadeFromWhite());
            }));
        }

        /// <summary>A full intro ends on white: fade the first screen in from white.</summary>
        System.Collections.IEnumerator FadeFromWhite()
        {
            var go = new GameObject("FadeFromWhite", typeof(Canvas), typeof(CanvasGroup));
            go.transform.SetParent(transform, false);
            var c = go.GetComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = 31000;
            var group = go.GetComponent<CanvasGroup>(); group.blocksRaycasts = false; group.interactable = false;
            var img = new GameObject("White", typeof(RectTransform), typeof(Image));
            img.transform.SetParent(go.transform, false);
            var r = (RectTransform)img.transform; r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero;
            var im = img.GetComponent<Image>(); im.color = Color.white; im.raycastTarget = false;
            float d = OrbitNorth.Studio.OrbitNorthIntro.WhiteFadeSeconds, t = 0f;
            while (t < d) { t += Time.unscaledDeltaTime; group.alpha = 1f - Mathf.Clamp01(t / d); yield return null; }
            Destroy(go);
        }

        // ---------- persistence ----------
        PlayerProgress LoadProgress()
        {
            var json = PlayerPrefs.GetString(SaveKey, "");
            if (string.IsNullOrEmpty(json)) return new PlayerProgress();
            try { return JsonUtility.FromJson<PlayerProgress>(json) ?? new PlayerProgress(); }
            catch (Exception) { return new PlayerProgress(); }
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
            BuildBanner(K.Strip(K.Rect(safe, "Banner"), false, BannerH, NavH));
            nav = K.Strip(K.Rect(safe, "Nav"), false, NavH);
            overlay = K.Rect(canvasGo.transform, "Overlay");
            BuildHeader();
        }

        void EnsureEventSystem()
        {
            if (FindAnyEventSystem() == null)
            {
                var es = new GameObject("EventSystem", typeof(EventSystem));
                DontDestroyOnLoad(es);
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

            avatarSlot = K.Rect(header, "Avatar");
            avatarSlot.anchorMin = avatarSlot.anchorMax = new Vector2(1, .5f); avatarSlot.pivot = new Vector2(1, .5f);
            avatarSlot.sizeDelta = new Vector2(46, 46); avatarSlot.anchoredPosition = new Vector2(-12, 0);
            K.Button(avatarSlot, ToggleMenu);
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

        void BuildBanner(RectTransform rt)
        {
            var b = K.Img(rt, "Ad", Theme.Hex("17171a")); b.raycastTarget = false;
            K.Raw(b.transform, "Grunge", Theme.Grunge, new Color(1, 1, 1, .5f));
            K.Strip(K.Img(b.transform, "TopRule", Color.black).rectTransform, true, 2);
            K.Strip(K.Img(b.transform, "BottomRule", Color.black).rectTransform, false, 2);
            var t = K.Label(b.transform, "BANNER AD SLOT · PLACEHOLDER", Theme.Display, 15, Theme.Hex("cdbf9c"), TextAnchor.MiddleCenter);
        }

        void BuildNav()
        {
            K.Clear(nav);
            var bg = K.Img(nav, "Bar", Theme.Hex("0d0d0f")); bg.raycastTarget = false;
            K.Raw(bg.transform, "Grunge", Theme.Grunge, new Color(1, 1, 1, .35f));
            var tabs = new[] { "home", "daily", "cards", "puzzles", "friends" };
            var names = new[] { "HOME", "DAILY", "CARDS", "PUZZLES", "FRIENDS" };
            var colors = new[] { Theme.Pow, Theme.Daily, Theme.Cards, Theme.Puzzles, Theme.Friends };
            for (int k = 0; k < 5; k++)
            {
                int kk = k; var cell = K.Rect(nav, names[k]);
                K.Place(cell, k / 5f, 0, (k + 1) / 5f, 1, 5);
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
                case "friends": Show(FriendsList, tab); break;
                case "words": Show(WordsList, tab); break;
                default: Show(Home, "home"); break;
            }
            if (tab == "friends" || tab == "home" || tab == "daily") { var _ = RefreshOnline(); }
        }

        /// <summary>Clears the content area and builds a screen. tab = which nav button is lit.</summary>
        void Show(Action build, string tab)
        {
            CloseMenu(); playing = null; golf = null; four = null; onlineGame = null; timerRunning = false;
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

            var cap = K.Rect(heroRow, "Mission"); K.Place(cap, .47f, .2f, .975f, .9f);
            cap.localEulerAngles = new Vector3(0, 0, 1.5f);
            var capIn = K.Panel(cap, Theme.Mustard, 6, 3, .85f);
            var title = K.Label(capIn, done == 5 ? "TANK FULL." : "TODAY'S MISSION", Theme.Display, 26, Theme.Hex("141414"), TextAnchor.UpperLeft, true);
            K.Place(title.rectTransform, 0, .62f, 1, 1); title.rectTransform.offsetMin = new Vector2(10, 0); title.rectTransform.offsetMax = new Vector2(-8, -8);
            string body = done == 5 ? "All 5 daily puzzles cleared. Time to take down a friend."
                : (5 - done) + " puzzles stand between you and a full tank. " + RivalLine();
            var bodyT = K.Label(capIn, body, Theme.Body, 19, Theme.Hex("141414"), TextAnchor.UpperLeft, true);
            K.Place(bodyT.rectTransform, 0, 0, 1, .64f); bodyT.rectTransform.offsetMin = new Vector2(10, 8); bodyT.rectTransform.offsetMax = new Vector2(-8, 0);

            // The five section tiles: two rows of two, then Challenge a Friend across the bottom.
            var tiles = K.Rect(area, "Tiles"); K.Place(tiles, 0, .14f, 1, .585f);
            Tile(tiles, 0, 2 / 3f, .5f, 1, "DAILY CHALLENGES", done + "/5 DONE TODAY", Theme.Daily, () => Show(DailyList, "daily"));
            Tile(tiles, .5f, 2 / 3f, 1, 1, "CARD GAMES", "GOLF SOLITAIRE, DAILY DEAL", Theme.Cards, () => Show(CardsList, "cards"));
            Tile(tiles, 0, 1 / 3f, .5f, 2 / 3f, "PUZZLE GAMES", "8 PUZZLES · PACKS · LEADERBOARD", Theme.Puzzles, () => Show(PuzzleList, "puzzles"));
            Tile(tiles, .5f, 1 / 3f, 1, 2 / 3f, "WORD GAMES", "SEARCH, FIVE LETTERS, HIVE", Theme.Words, () => Show(WordsList, "words"));
            int waiting = OnlineYourTurnCount();
            Tile(tiles, 0, 0, 1, 1 / 3f, "CHALLENGE A FRIEND", ServerLink.Online ? waiting + " GAME" + (waiting == 1 ? "" : "S") + " WAITING ON YOU" : "FOUR DOWN, PRACTICE", Theme.Friends, () => Show(FriendsList, "friends"));

            var row = K.Rect(area, "YourTurn"); K.Place(row, 0, 0, 1, .12f);
            var next = FirstYourTurn();
            if (next != null)
            {
                string nm = string.IsNullOrEmpty(next.opponent_name) ? "Friend" : next.opponent_name;
                ListRow(row, nm.Substring(0, 1).ToUpperInvariant(), ("YOUR TURN VS. " + nm).ToUpperInvariant(), "Four Down \u00b7 " + Ago(next.updated), "PLAY", Theme.Friends, () => OpenOnlineFour(next));
            }
            else if (ServerLink.Online)
                ListRow(row, "+", "INVITE A FRIEND", "Send a code and play Four Down", "GO", Theme.Friends, () => Show(FriendsList, "friends"));
            else
                ListRow(row, "C", "PRACTICE VS. COMPUTER", "Four Down \u00b7 record " + P.SarahWins + "\u2013" + P.SarahLosses, "PLAY", Theme.Friends, StartFourDown);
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
            var shield = K.Rect(overlay, "MenuShield"); menu = shield.gameObject;
            var tapOut = shield.gameObject.AddComponent<Image>(); tapOut.color = new Color(0, 0, 0, .35f);
            K.Button(shield, CloseMenu);
            var box = K.Rect(shield, "Menu");
            box.anchorMin = box.anchorMax = new Vector2(1, 1); box.pivot = new Vector2(1, 1);
            const float menuH = 382, headPx = 72;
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
            var items = new[] { "CHANGE HERO", ServerLink.AppleLinked ? "ACCOUNT \u00b7 SAVED TO CLOUD" : "SIGN IN TO SAVE PROGRESS", "FRIENDS AND RECORDS", "REMOVE ADS", "SETTINGS", "HELP AND BUG REPORTS" };
            Action[] acts = {
                () => Show(HeroPicker, ""),
                OpenAccountDialog,
                () => Show(FriendsList, "friends"),
                () => { CloseMenu(); Toast("Remove ads: in-app purchase goes here"); },
                () => { CloseMenu(); Toast("Settings: sound, notifications, privacy"); },
                OpenHelp
            };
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
        bool AddFuel(int amount) { bool up = P.AddFuel(amount); Save(); UpdateHud(); return up; }
        int DailyDoneCount() { int n = 0; foreach (var d in P.DailyDone) if (d) n++; return n; }
    }
}
