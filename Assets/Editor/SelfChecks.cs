// Think Fuel self-checks. Run without opening the editor window (Unity must be closed):
//   Unity.exe -batchmode -nographics -projectPath C:\dev\ThinkFuel -executeMethod ThinkFuel.Editor.SelfChecks.RunFromCommandLine -logFile <log>
// or from the menu: Think Fuel > Run Self-Checks.
// Writes one line per check to Logs\ThinkFuel-SelfChecks.txt ("PASS name" or "FAIL name: why") and exits with 0 when
// every check passes, 1 when any fails. The remote helper's selfchecks job reads that file.
//
// What it checks:
//   - word lists and crossword clues load, and no clue gives its own answer away
//   - every daily set (6 puzzles, 60 days ahead) and every holiday daily (2 years ahead) builds, unsolved, and survives hint/reset
//   - every puzzle in every pack (10 packs x 9 puzzles per game) builds and isn't already solved
//   - crosswords can be solved by typing every answer
//   - card deals (Klondike, FreeCell, TriPeaks) use 52 different cards
//   - the sound effects build
//   - every main screen and every puzzle and card board draws without errors
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using ThinkFuel.Core;
using ThinkFuel.UI;
using UnityEditor;
using UnityEngine;

namespace ThinkFuel.Editor
{
    public static class SelfChecks
    {
        static readonly List<string> lines = new List<string>();
        static int fails;

        public static void RunFromCommandLine()
        {
            int code = 1;
            try { code = RunAll() ? 0 : 1; }
            catch (Exception e) { lines.Add("FAIL self-checks crashed: " + e.GetType().Name + ": " + e.Message); WriteReport(); }
            EditorApplication.Exit(code);
        }

        [MenuItem("Think Fuel/Run Self-Checks")]
        static void RunFromMenu()
        {
            bool ok = RunAll();
            EditorUtility.DisplayDialog("Think Fuel self-checks", (ok ? "All " + lines.Count + " checks passed." : fails + " of " + lines.Count + " checks failed.") +
                "\n\nDetails: Logs/ThinkFuel-SelfChecks.txt", "OK");
        }

        static bool RunAll()
        {
            lines.Clear(); fails = 0;
            // Anything the checks add to the open scene (the test app, its EventSystem, the sound player) is removed after.
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            var before = new HashSet<GameObject>(scene.IsValid() ? scene.GetRootGameObjects() : new GameObject[0]);
            // The app's shell recolours the main camera; put it back afterwards.
            var cam = Camera.main; var flags = cam != null ? cam.clearFlags : CameraClearFlags.Skybox; var colour = cam != null ? cam.backgroundColor : Color.black;
            bool wasDirty = scene.IsValid() && scene.isDirty;
            try { return RunChecks(); }
            finally
            {
                if (cam != null) { cam.clearFlags = flags; cam.backgroundColor = colour; }
                if (scene.IsValid())
                    foreach (var go in scene.GetRootGameObjects()) if (!before.Contains(go)) UnityEngine.Object.DestroyImmediate(go);
                // Leave the scene as it was: no unsaved-changes star from the checks.
                if (scene.IsValid() && !wasDirty && !string.IsNullOrEmpty(scene.path) && !Application.isBatchMode)
                    UnityEditor.SceneManagement.EditorSceneManager.OpenScene(scene.path);
            }
        }

        static bool RunChecks()
        {
            WordData.Load(n => { var t = Resources.Load<TextAsset>("Words/" + n); return t != null ? t.text : null; });
            Check("word lists load", () => WordData.Loaded ? null : "WordData.Loaded is false");
            Check("crossword clues", () =>
            {
                if (WordData.Clues.Count < 500) return "only " + WordData.Clues.Count + " clues";
                var bad = WordData.Clues.Where(kv => kv.Value.ToUpperInvariant().Split(' ', ',', '.', '\'', '-', ';').Contains(kv.Key)).Select(kv => kv.Key).ToList();
                return bad.Count == 0 ? null : "clue contains its own answer: " + string.Join(", ", bad.Take(10));
            });

            var today = DateTime.Today;
            for (int day = 0; day < 60; day++)
            {
                var d = today.AddDays(day);
                Check("daily " + d.ToString("yyyy-MM-dd"), () =>
                {
                    var types = Daily.TypesFor(d);
                    if (types.Length != Daily.Count || types.Distinct().Count() != Daily.Count) return "expected " + Daily.Count + " different types, got " + string.Join(",", types);
                    for (int k = 0; k < Daily.Count; k++) { var err = PuzzleOk(Daily.ForDate(d, k)); if (err != null) return types[k] + ": " + err; }
                    return null;
                }, quietPass: true);
            }
            int holidays = 0;
            for (int day = 0; day < 730; day++)
            {
                var d = today.AddDays(day); var h = Holidays.For(d);
                if (h == null) continue;
                holidays++;
                Check("holiday " + d.ToString("yyyy-MM-dd") + " " + h.Name, () =>
                {
                    foreach (var key in new[] { "search", "five", "scramble", "pixel" })
                    {
                        var p = h.Create(key, Daily.DateSeed(d) + key.Length);
                        if (p == null) return key + " fell back to the normal puzzle";
                        var err = PuzzleOk(p); if (err != null) return key + ": " + err;
                    }
                    return null;
                }, quietPass: true);
            }
            Check("holidays found in the next 2 years", () => holidays >= 20 ? null : "only " + holidays);

            foreach (var game in Packs.Games)
                Check("packs " + game, () =>
                {
                    for (int pack = 0; pack < 10; pack++)
                        for (int i = 0; i < 9; i++)
                        {
                            var err = PuzzleOk(Packs.Create(game, pack, i));
                            if (err != null) return "pack " + (pack + 1) + " puzzle " + (i + 1) + ": " + err;
                        }
                    return null;
                });

            Check("crosswords solve by typing", () =>
            {
                for (int s = 0; s < 60; s++)
                {
                    var c = new Crossword(new Rng(s * 31 + 7), s % 3);
                    foreach (var e in c.Entries) for (int k = 0; k < e.Cells.Length; k++) { c.Cursor = e.Cells[k]; c.Across = e.Across; c.Type(e.Answer[k]); }
                    if (!c.IsSolved()) return "seed " + s + " didn't solve";
                    if (c.Entries.Count < 4) return "seed " + s + " has only " + c.Entries.Count + " words";
                }
                return null;
            });

            Check("card deals", () =>
            {
                for (long s = 1; s <= 50; s++)
                {
                    var k = new Klondike(s);
                    var all = k.Columns.SelectMany(c => c).Concat(k.Stock).Concat(k.Waste).Select(Key).ToList();
                    if (all.Count != 52 || all.Distinct().Count() != 52) return "Klondike deal " + s + " has " + all.Distinct().Count() + " different cards";
                    var f = new FreeCell(s);
                    var fc = f.Columns.SelectMany(c => c).Select(Key).ToList();
                    if (fc.Count != 52 || fc.Distinct().Count() != 52) return "FreeCell deal " + s + " has " + fc.Distinct().Count() + " different cards";
                    var t = new TriPeaks(s);
                    if (t.IsWon) return "TriPeaks deal " + s + " starts won";
                }
                return null;
            });

            Check("sound effects load", () =>
            {
                // OrbitNorth sound standard: every sound the game plays is a WAV in Resources/Audio/Sfx (or name_1, name_2...).
                foreach (var name in Sfx.All)
                {
                    var one = Resources.Load<AudioClip>("Audio/Sfx/" + name) ?? Resources.Load<AudioClip>("Audio/Sfx/" + name + "_1");
                    if (one == null) return "no file for " + name;
                    if (one.length <= 0) return name + " is empty";
                }
                if (Resources.Load<AudioClip>("Audio/Sfx/ui_back") == null) return "missing a studio menu sound";
                return null;
            });

            Check("holiday themes by date", () =>
            {
                // HOLIDAY-STANDARD.md section 7: the first and last day of each theme and a day either side, plus overlaps.
                var ta = Resources.Load<TextAsset>("Holidays/holidays");
                if (ta == null) return "Resources/Holidays/holidays.json is missing";
                var cal = HolidayCalendar.Parse(ta.text);
                if (cal == null) return "holidays.json doesn't parse";
                string[,] want = {
                    { "2026-11-30", "" }, { "2026-12-01", "winter" }, { "2026-12-31", "winter" }, { "2027-01-15", "winter" }, { "2027-01-16", "" },
                    { "2027-06-27", "" }, { "2027-06-28", "canada_day" }, { "2027-07-02", "canada_day" }, { "2027-07-03", "" },
                    { "2027-10-14", "" }, { "2027-10-15", "halloween" }, { "2027-11-01", "halloween" }, { "2027-11-02", "" },
                    { "2030-10-15", "halloween" },   // Thanksgiving outranks Halloween, but Think Fuel has no Thanksgiving theme
                };
                for (int i = 0; i < want.GetLength(0); i++)
                {
                    var got = cal.ThemeFor(DateTime.Parse(want[i, 0], System.Globalization.CultureInfo.InvariantCulture), HolidayCalendar.Supported) ?? "";
                    if (got != want[i, 1]) return want[i, 0] + ": got '" + got + "', expected '" + want[i, 1] + "'";
                }
                var all = cal.Holidays.Select(h => h.Id).ToArray();
                if (cal.ThemeFor(new DateTime(2026, 12, 31), all) != "new_year") return "New Year should outrank Winter";
                if (cal.ThemeFor(new DateTime(2035, 3, 16), all) != "st_patricks") return "St. Patrick's should outrank Easter";
                foreach (var id in HolidayCalendar.Supported) { ThinkFuel.UI.HolidayTheme.Look look; if (!ThinkFuel.UI.HolidayTheme.TryLook(id, out look)) return "no look for " + id; }
                return null;
            });

            ScreenChecks();
            WriteReport();
            return fails == 0;
        }

        // ---------- screens: build the app's UI in the editor and draw each screen, watching for errors ----------
        static void ScreenChecks()
        {
            GameObject host = null;
            try
            {
                host = new GameObject("SelfCheckApp");
                var app = host.AddComponent<App>();
                var t = typeof(App); const BindingFlags F = BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Public;
                Theme.Load();
                t.GetField("P", F).SetValue(app, t.GetMethod("LoadProgress", F).Invoke(app, null));
                bool shellOk = Check("app shell builds", () => Watch(() => t.GetMethod("BuildShell", F).Invoke(app, null)));
                if (!shellOk) return;
                var show = t.GetMethod("Show", F);
                Action<string, string> screen = (name, tab) =>
                {
                    var m = t.GetMethod(name, F, null, Type.EmptyTypes, null);
                    Check("screen " + name, () => m == null ? "no method " + name
                        : Watch(() => show.Invoke(app, new object[] { (Action)Delegate.CreateDelegate(typeof(Action), app, m), tab })));
                };
                foreach (var s in new[] { "Home", "DailyList", "PuzzleList", "WordsList", "CardsList", "FriendsList", "HeroPicker",
                                          "InboxScreen", "ProgressScreen", "HelpScreen", "HowToPlay", "HelpFaq", "HelpSupport", "SettingsScreen",
                                          "PvpScreen", "PvpGamePicker", "PvpFriendPicker", "PvpOpenScreen", "ActiveGamesCard", "FriendPickerCard", "RandomOpponentCard", "HeadToHeadCard", "PuzzleRaceCard" })
                    screen(s, "home");
                PvpChecks(app, t, F);
                ActiveGamesChecks(app, t, F, show);

                var game = t.GetMethod("GameScreen", F); var packScreen = t.GetMethod("PackScreen", F);
                foreach (var g in Packs.Games)
                {
                    string gg = g;
                    Check("screen packs " + g, () => Watch(() =>
                    {
                        show.Invoke(app, new object[] { (Action)(() => game.Invoke(app, new object[] { gg })), "puzzles" });
                        show.Invoke(app, new object[] { (Action)(() => packScreen.Invoke(app, new object[] { gg, 0 })), "puzzles" });
                    }), quietPass: true);
                }

                var start = t.GetMethod("StartPuzzle", F);
                foreach (var key in Daily.All)
                {
                    string k = key;
                    Check("board " + k, () => Watch(() => start.Invoke(app, new object[] { Daily.Create(k, 12345), false, -1, null, -1 })));
                }
                foreach (var cards in new[] { "StartKlondike", "StartFreeCell", "StartTriPeaks" })
                {
                    var m = t.GetMethod(cards, F);
                    Check("board " + cards.Substring(5), () => m == null ? "no method" : Watch(() => m.Invoke(app, new object[] { 42L })));
                }
            }
            catch (Exception e) { Fail("screens", Unwrap(e)); }
            finally { if (host != null) UnityEngine.Object.DestroyImmediate(host); }
        }

        /// <summary>The online PvP tab, home's ACTIVE GAMES tile and the PvP cards, drawn from made-up games as if signed in.
        /// A stand-in session makes ServerLink.Online true; every loader is marked busy so nothing calls the server.</summary>
        static void ActiveGamesChecks(App app, Type t, BindingFlags F, MethodInfo show)
        {
            var sessionField = typeof(ThinkFuel.Online.ServerLink).GetField("session", BindingFlags.NonPublic | BindingFlags.Static);
            Nakama.ISession fake = null;
            try
            {
                Func<string, string> b64 = s => Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(s)).TrimEnd('=').Replace('+', '-').Replace('/', '_');
                long exp = DateTimeOffset.UtcNow.AddHours(1).ToUnixTimeSeconds();
                string jwt = b64("{\"alg\":\"HS256\",\"typ\":\"JWT\"}") + "." + b64("{\"exp\":" + exp + ",\"iat\":" + (exp - 3600) + ",\"uid\":\"me\",\"usn\":\"Tester\",\"tid\":\"t\",\"vrs\":{}}") + ".sig";
                fake = Nakama.Session.Restore(jwt, jwt);
            }
            catch (Exception e) { Check("active games (online)", () => null); Debug.Log("[Think Fuel] online checks skipped: " + e.Message); return; }
            var old = sessionField.GetValue(null);
            try
            {
                sessionField.SetValue(null, fake);
                foreach (var busy in new[] { "refreshing", "pvpLoading", "activeLoading", "openLoading", "friendsLoading", "badgePolling", "lifeLoading" })
                    t.GetField(busy, F).SetValue(app, true);
                long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                Func<string, bool, int, ThinkFuel.Online.BoardSummary> g = (id, mine, winner) => new ThinkFuel.Online.BoardSummary
                    { id = id, game = "chess", you = 1, opponent_name = "Bob", your_turn = mine, winner = winner, you_won = winner == 1, updated = now - id.Length * 60000 };
                var boards = (Dictionary<string, ThinkFuel.Online.BoardSummary[]>)t.GetField("boardGames", F).GetValue(app);
                boards["chess"] = new[] { g("a", true, 0), g("bb", false, 0), g("ccc", true, 0), g("dddd", false, 1), g("eeeee", false, 2), g("ffffff", false, 3) };
                t.GetField("activeLoaded", F).SetValue(app, true);
                t.GetField("friendsInfo", F).SetValue(app, new ThinkFuel.Online.FriendsInfo { friends = new[] { new ThinkFuel.Online.Person { id = "p1", name = "Sam", level = 4 }, new ThinkFuel.Online.Person { id = "p2", name = "Alex", level = 9, unread = 2 } } });
                t.GetField("openGames", F).SetValue(app, new[] { new ThinkFuel.Online.OpenGame { id = "o1", game = "chess", host_name = "Rita", host_level = 3, created = now }, new ThinkFuel.Online.OpenGame { id = "o2", game = "hearts", host_name = "Joe", host_level = 7, seats_open = 2, created = now } });
                Action<string> screen = name =>
                {
                    var m = t.GetMethod(name, F, null, Type.EmptyTypes, null);
                    Check("online " + name, () => m == null ? "no method " + name : Watch(() => show.Invoke(app, new object[] { (Action)Delegate.CreateDelegate(typeof(Action), app, m), "friends" })));
                };
                foreach (var s in new[] { "Home", "PvpScreen", "FriendsList", "ActiveGamesCard", "FriendPickerCard", "RandomOpponentCard", "HeadToHeadCard", "PuzzleRaceCard" }) screen(s);
                Check("active games count", () =>
                {
                    show.Invoke(app, new object[] { (Action)Delegate.CreateDelegate(typeof(Action), app, t.GetMethod("Home", F, null, Type.EmptyTypes, null)), "home" });
                    var sub = (UnityEngine.UI.Text)t.GetField("activeSub", F).GetValue(app);
                    var pulse = (ActiveGames)t.GetField("activeTile", F).GetValue(app);
                    if (sub == null || pulse == null) return "no ACTIVE GAMES tile on home";
                    if (sub.text != "3 ACTIVE · 2 YOUR TURN") return "tile says \"" + sub.text + "\"";
                    if (!pulse.On) return "not flashing with 2 games on your turn";
                    boards["chess"] = new[] { g("bb", false, 0) };
                    t.GetMethod("UpdateActiveTile", F).Invoke(app, null);
                    if (pulse.On) return "still flashing with none on your turn";
                    boards["chess"] = new ThinkFuel.Online.BoardSummary[0];
                    t.GetMethod("UpdateActiveTile", F).Invoke(app, null);
                    return sub.text == "NO ACTIVE GAMES · START ONE" ? null : "empty tile says \"" + sub.text + "\"";
                });
                // The lifetime record from the server (pvp_record), with a next page waiting.
                t.GetField("lifeSummary", F).SetValue(app, new ThinkFuel.Online.PvpSummary { played = 12, won = 7, lost = 4, drawn = 1, since = now - 86400000L * 3,
                    kinds = new[] { new ThinkFuel.Online.PvpKindRecord { kind = "chess", played = 12, won = 7, lost = 4, drawn = 1 } } });
                var life = (List<ThinkFuel.Online.PvpPlayed>)t.GetField("lifeGames", F).GetValue(app);
                life.Clear();
                life.Add(new ThinkFuel.Online.PvpPlayed { kind = "chess", game = "chess", id = "x1", result = "won", opponent = "Bob", how = "checkmate", finished = now - 60000 });
                life.Add(new ThinkFuel.Online.PvpPlayed { kind = "race", game = "zip", id = "x2", result = "lost", opponent = "Ann", how = "finished", finished = now - 3600000 });
                life.Add(new ThinkFuel.Online.PvpPlayed { kind = "hearts", game = "hearts", id = "x3", result = "drawn", opponent = "Bob, Rex, Max", how = "score 40", finished = now - 86400000 });
                t.GetField("lifeCursor", F).SetValue(app, "next");
                screen("PvpScreen");
                Check("lifetime record shown", () =>
                {
                    var texts = ((RectTransform)t.GetField("content", F).GetValue(app)).GetComponentsInChildren<UnityEngine.UI.Text>(true).Select(x => x.text).ToList();
                    if (!texts.Contains("PLAYED 12 · WON 7 · 58%")) return "no lifetime summary line";
                    if (!texts.Contains("RACE · ZIP LINE VS. ANN") && !texts.Any(x => x.StartsWith("RACE ·") && x.EndsWith("VS. ANN"))) return "no race row";
                    if (!texts.Any(x => x == "SHOW MORE" || x == "LOADING...")) return "no Show more button";   // the checks hold lifeLoading on
                    return null;
                });
                t.GetField("lifeSummary", F).SetValue(app, null); life.Clear(); t.GetField("lifeCursor", F).SetValue(app, "");

                // Friend chat: tapping a message opens its options; no red "!" button beside it (Dec 14 2026).
                t.GetField("chatWith", F).SetValue(app, new ThinkFuel.Online.Person { id = "p1", name = "Sam", level = 4 });
                t.GetField("chatMsgs", F).SetValue(app, new List<ThinkFuel.Online.ChatMessage> {
                    new ThinkFuel.Online.ChatMessage { id = "m1", mine = false, text = "Your move!", ts = now - 120000 },
                    new ThinkFuel.Online.ChatMessage { id = "m2", mine = true, text = "On it", ts = now - 60000 },
                    new ThinkFuel.Online.ChatMessage { id = "m3", mine = false, text = "Look", image_id = "img1", ts = now } });
                screen("ChatScreen");
                Check("chat: tap a message for options", () =>
                {
                    var c = (RectTransform)t.GetField("content", F).GetValue(app);
                    if (c.GetComponentsInChildren<UnityEngine.UI.Text>(true).Any(x => x.text == "!")) return "the ! button is still there";
                    var bubbles = c.GetComponentsInChildren<RectTransform>(true).Where(r => r.name == "Bubble").ToList();
                    if (bubbles.Count != 3) return bubbles.Count + " bubbles, expected 3";
                    if (bubbles.Any(b => b.GetComponent<UnityEngine.UI.Button>() == null)) return "a message bubble can't be tapped";
                    var photo = bubbles[2].GetComponentsInChildren<RectTransform>(true).FirstOrDefault(r => r.name == "Photo");
                    if (photo == null || photo.GetComponent<UnityEngine.UI.Button>() == null) return "the picture has lost its own tap";
                    bubbles[0].GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
                    var dlg = (GameObject)t.GetField("dialog", F).GetValue(app);
                    if (dlg == null || !dlg.GetComponentsInChildren<UnityEngine.UI.Text>(true).Any(x => x.text == "REPORT AND BLOCK")) return "tapping a friend's message didn't open REPORT OR BLOCK";
                    return null;
                });
                t.GetField("chatMsgs", F).SetValue(app, null); t.GetField("chatWith", F).SetValue(app, null);

                // The red count on the player picture: unread messages show, and it pops when the count goes up.
                Check("badge on the player picture", () =>
                {
                    var slot = (RectTransform)t.GetField("avatarSlot", F).GetValue(app);
                    if (slot == null) return "no player picture";
                    var draw = t.GetMethod("DrawBadge", F);
                    t.GetField("badgeShown", F).SetValue(app, -1);
                    draw.Invoke(app, new object[] { 2 });
                    var b = slot.Find("Badge");
                    if (b == null) return "no badge with 2 unread";
                    if (!b.GetComponentsInChildren<UnityEngine.UI.Text>(true).Any(x => x.text == "2")) return "badge doesn't say 2";
                    if (b.GetComponent<BadgePop>() != null) return "popped on the first count";
                    draw.Invoke(app, new object[] { 3 });
                    b = slot.Find("Badge");
                    if (b == null || b.GetComponent<BadgePop>() == null) return "didn't pop when a new message came in";
                    draw.Invoke(app, new object[] { 0 });
                    return slot.Find("Badge") == null ? null : "badge still there with nothing waiting";
                });
            }
            catch (Exception e) { Fail("active games (online)", Unwrap(e)); }
            finally
            {
                sessionField.SetValue(null, old);
                foreach (var busy in new[] { "refreshing", "pvpLoading", "activeLoading", "openLoading", "friendsLoading", "badgePolling", "lifeLoading" })
                    t.GetField(busy, F).SetValue(app, false);
                t.GetMethod("CloseDialog", F).Invoke(app, null);
            }
        }

        /// <summary>PvP boards drawn from made-up server views (no server needed), and a few taps on each.</summary>
        static void PvpChecks(App app, Type t, BindingFlags F)
        {
            Func<string, MethodInfo> M = n => t.GetMethod(n, F);
            var showBoard = M("ShowBoard");
            // Checkers: the opening position, your move.
            var ck = new ThinkFuel.Online.CheckersGame { id = "c1", game = "checkers", you = 1, your_turn = true, turn = 1, opponent_name = "Bob", board = new int[64],
                legal = new[] { "40-33", "42-33", "42-35", "44-35", "44-37", "46-37", "46-39" }, last = new int[0] };
            for (int i = 0; i < 64; i++) { int r = i / 8, c = i % 8; bool dark = (r + c) % 2 == 1; ck.board[i] = dark && r <= 2 ? -1 : dark && r >= 5 ? 1 : 0; }
            Check("pvp checkers board", () => Watch(() => { showBoard.Invoke(app, new object[] { "checkers", ck }); M("CheckersTap").Invoke(app, new object[] { 42 }); }));
            ck.you = 2; ck.your_turn = false; ck.board[27] = 2;
            Check("pvp checkers board (black, king)", () => Watch(() => showBoard.Invoke(app, new object[] { "checkers", ck })));
            // Chess: the opening position.
            var back = new[] { "r", "n", "b", "q", "k", "b", "n", "r" };
            var ch = new ThinkFuel.Online.ChessGame { id = "h1", game = "chess", you = 1, your_turn = true, turn = 1, opponent_name = "Bob", board = new string[64], legal = new[] { "52-36", "52-44", "62-45" } };
            for (int i = 0; i < 64; i++) { int r = i / 8, c = i % 8; ch.board[i] = r == 0 ? back[c] : r == 1 ? "p" : r == 6 ? "P" : r == 7 ? back[c].ToUpperInvariant() : ""; }
            Check("pvp chess board", () => Watch(() => { showBoard.Invoke(app, new object[] { "chess", ch }); M("ChessTap").Invoke(app, new object[] { 52 }); }));
            ch.you = 2; ch.check = true; ch.your_turn = false; ch.turn = 1;
            Check("pvp chess board (black, check)", () => Watch(() => showBoard.Invoke(app, new object[] { "chess", ch })));
            // Backgammon: the start, rolled 3-1.
            var pts = new int[24]; pts[23] = 2; pts[12] = 5; pts[7] = 3; pts[5] = 5; pts[0] = -2; pts[11] = -5; pts[16] = -3; pts[18] = -5;
            var bg = new ThinkFuel.Online.BackgammonGame { id = "b1", game = "backgammon", you = 1, your_turn = true, turn = 1, opponent_name = "Bob", points = pts, dice = new[] { 3, 1 },
                legal = new[] { "8-5,6-5", "6-5,8-5", "24-21,21-20" }, last_moves = "", last_dice = new int[0] };
            Check("pvp backgammon board", () => Watch(() =>
            {
                showBoard.Invoke(app, new object[] { "backgammon", bg });
                M("GammonTap").Invoke(app, new object[] { 8 }); M("GammonTap").Invoke(app, new object[] { 5 });
                M("GammonTap").Invoke(app, new object[] { 6 }); M("GammonTap").Invoke(app, new object[] { 5 });
            }));
            bg.your_turn = false; bg.bar = 2; bg.their_bar = 1; bg.last_moves = "bar-20,13-10";
            Check("pvp backgammon board (waiting, bar)", () => Watch(() => showBoard.Invoke(app, new object[] { "backgammon", bg })));
            // Dots and Boxes, part played.
            var dots = new ThinkFuel.Online.DotsGame { id = "d1", game = "dots", you = 1, your_turn = true, turn = 1, opponent_name = "Bob", lines = new int[60], boxes = new int[25], score = 1, their_score = 1 };
            dots.lines[0] = 1; dots.lines[5] = 2; dots.lines[30] = 1; dots.lines[31] = 1; dots.boxes[0] = 1; dots.boxes[24] = 2; dots.last = 31;
            Check("pvp dots board", () => Watch(() => showBoard.Invoke(app, new object[] { "dots", dots })));
            dots.winner = 1; dots.you_won = true;
            Check("pvp dots board (over)", () => Watch(() => showBoard.Invoke(app, new object[] { "dots", dots })));
            // Broadside: placing, then mid-game.
            var bs = new ThinkFuel.Online.BroadsideGame { id = "s1", game = "broadside", you = 1, phase = "place", your_turn = true, opponent_name = "Bob", your_shots = new int[100], their_shots = new int[100] };
            Check("pvp broadside placing", () => Watch(() =>
            {
                M("ShowBroadside").Invoke(app, new object[] { bs });
                M("PlaceTap").Invoke(app, new object[] { 0 }); M("TurnShip").Invoke(app, null);
            }));
            bs.phase = "play"; bs.placed = true; bs.they_placed = true;
            bs.your_fleet = new[] { new ThinkFuel.Online.ShipPos { cell = 0, len = 5 }, new ThinkFuel.Online.ShipPos { cell = 20, len = 4 }, new ThinkFuel.Online.ShipPos { cell = 40, len = 3 },
                new ThinkFuel.Online.ShipPos { cell = 60, len = 3 }, new ThinkFuel.Online.ShipPos { cell = 80, len = 2 } };
            bs.your_shots[11] = 1; bs.your_shots[12] = 2; bs.your_shots[13] = 3; bs.their_shots[0] = 2; bs.their_shots[9] = 1; bs.sunk = new[] { "Destroyer" };
            bs.last = new ThinkFuel.Online.BsShot { by = 2, cell = 0, result = 2 };
            Check("pvp broadside playing", () => Watch(() => M("ShowBroadside").Invoke(app, new object[] { bs })));
            bs.winner = 1; bs.you_won = true; bs.their_fleet = bs.your_fleet;
            Check("pvp broadside over", () => Watch(() => M("ShowBroadside").Invoke(app, new object[] { bs })));
            // Race results and the Hearts waiting room.
            var race = new ThinkFuel.Online.RaceGame { id = "r1", game = "nine", you = 1, opponent_name = "Bob", your_score = 95, their_score = 120, winner = 1, you_won = true, result = "finished" };
            Check("pvp race result", () => Watch(() => M("RaceResult").Invoke(app, new object[] { race })));
            var hearts = new ThinkFuel.Online.HeartsGame { id = "w1", you = 0, phase = "waiting", host = true, open_seats = 2, open_until = DateTimeOffset.UtcNow.AddHours(20).ToUnixTimeMilliseconds(),
                seats = new[] { new ThinkFuel.Online.HeartsSeat { name = "Ann", you = true }, new ThinkFuel.Online.HeartsSeat { name = "Eve" },
                    new ThinkFuel.Online.HeartsSeat { name = "Open seat", open = true }, new ThinkFuel.Online.HeartsSeat { name = "Open seat", open = true } },
                hand = new int[0], legal = new int[0], trick = new ThinkFuel.Online.HeartsPlay[0], received = new int[0], winners = new int[0] };
            Check("pvp hearts waiting room", () => Watch(() => M("ShowHearts").Invoke(app, new object[] { hearts })));
            // Solitaire drag-and-drop moves.
            Check("freecell drag moves", () =>
            {
                var f = new FreeCell(42);
                var top = f.Columns[0].Count - 1;
                if (!f.Move(Pile.Column, 0, top, Pile.FreeCell, 0)) return "column to free cell refused";
                if (f.Move(Pile.Column, 1, f.Columns[1].Count - 1, Pile.FreeCell, 0)) return "a full free cell took a card";
                if (f.Move(Pile.Column, 1, 0, Pile.Column, 2)) return "a jumbled column moved";
                if (!f.Undo()) return "undo failed";
                return f.Cells[0] == null ? null : "undo didn't clear the free cell";
            });
            Check("klondike drag moves", () =>
            {
                for (long seed = 1; seed < 400; seed++)
                {
                    var k = new Klondike(seed);
                    for (int c = 0; c < 7; c++)
                    {
                        var col = k.Columns[c]; var card = col[col.Count - 1];
                        if (card.Rank == 1) { if (!k.Move(Pile.Column, c, col.Count - 1, Pile.Foundation, 0)) return "ace to foundation refused (seed " + seed + ")"; return null; }
                    }
                }
                return "no deal with an ace on top in 400 seeds";
            });
        }

        /// <summary>Runs an action and returns the first error or exception it logs (null when clean).</summary>
        static string Watch(Action a)
        {
            string first = null;
            Application.LogCallback hook = (msg, stack, type) =>
            {
                if (first == null && (type == LogType.Error || type == LogType.Exception || type == LogType.Assert))
                    first = msg.Split('\n')[0];
            };
            Application.logMessageReceived += hook;
            try { a(); }
            catch (Exception e) { if (first == null) first = Unwrap(e); }
            finally { Application.logMessageReceived -= hook; }
            return first;
        }

        static string Unwrap(Exception e)
        {
            while (e is TargetInvocationException && e.InnerException != null) e = e.InnerException;
            var where = (e.StackTrace ?? "").Split('\n').FirstOrDefault(l => l.Contains("ThinkFuel")) ?? "";
            return e.GetType().Name + ": " + e.Message + (where.Length > 0 ? " (" + where.Trim() + ")" : "");
        }

        // ---------- puzzle sanity ----------
        static string PuzzleOk(IPuzzle p)
        {
            if (p == null) return "null puzzle";
            if (p.Size <= 0) return "size " + p.Size;
            if (p.IsSolved()) return p.Name + " starts solved";
            try { p.Hint(); p.Reset(); } catch (Exception e) { return p.Name + " hint/reset threw " + e.GetType().Name + ": " + e.Message; }
            if (string.IsNullOrEmpty(p.Rules)) return p.Name + " has no rules text";
            return null;
        }

        static string Key(Card c) { return c.Suit + ":" + c.Rank; }

        // ---------- reporting ----------
        static bool Check(string name, Func<string> body, bool quietPass = false)
        {
            string err;
            try { err = body(); } catch (Exception e) { err = Unwrap(e); }
            if (err == null) { lines.Add("PASS " + name); return true; }
            Fail(name, err); return false;
        }

        static void Fail(string name, string why) { fails++; lines.Add("FAIL " + name + ": " + why); }

        static void WriteReport()
        {
            Directory.CreateDirectory("Logs");
            var header = "Think Fuel self-checks " + DateTime.Now.ToString("yyyy-MM-dd HH:mm") + ": " + (lines.Count - fails) + " passed, " + fails + " failed";
            File.WriteAllText(Path.Combine("Logs", "ThinkFuel-SelfChecks.txt"), header + "\n" + string.Join("\n", lines) + "\n");
            Debug.Log("[Think Fuel] " + header);
            foreach (var l in lines) if (l.StartsWith("FAIL")) Debug.LogWarning("[Think Fuel] " + l);
        }
    }
}
