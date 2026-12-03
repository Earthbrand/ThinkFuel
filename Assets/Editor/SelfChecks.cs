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
                    foreach (var key in new[] { "search", "five", "hive", "pixel" })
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

            Check("sound effects build", () =>
            {
                // Build the sounds directly: Play does nothing when sound is switched off in Settings.
                typeof(Sfx).GetMethod("Ensure", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, null);
                var f = typeof(Sfx).GetField("clips", BindingFlags.NonPublic | BindingFlags.Static);
                var clips = f != null ? f.GetValue(null) as System.Collections.IDictionary : null;
                if (clips == null || clips.Count < 10) return "expected 10 sounds, got " + (clips == null ? 0 : clips.Count);
                foreach (System.Collections.DictionaryEntry kv in clips)
                    if (kv.Value == null || ((AudioClip)kv.Value).length <= 0) return kv.Key + " is empty";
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
                                          "InboxScreen", "ProgressScreen", "HelpScreen", "HowToPlay", "HelpFaq", "HelpSupport", "SettingsScreen" })
                    screen(s, "home");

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
