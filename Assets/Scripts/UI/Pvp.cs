// Think Fuel: the PvP tab (Mike, Dec 2 2026). Replaces the old Friends tab; Friends now live in the account menu.
//   1 · OPPONENT  FRIEND (pick from your friends) or RANDOM (join a game someone else opened, or open a new one)
//   2 · GAME      take-turns games (Four Down, Hearts, Broadside, Checkers, Chess, Backgammon, Dots and Boxes) or a
//                 puzzle race (same puzzle for both; fastest time wins)
//   PLAY          starts the game and opens it for the first move. A random game goes on the open list for others.
// Below that: every game you have going, then recent results and practice against the computer.
using System;
using System.Collections.Generic;
using System.Linq;
using ThinkFuel.Core;
using ThinkFuel.Online;
using UnityEngine;
using UnityEngine.UI;

namespace ThinkFuel.UI
{
    public partial class App
    {
        static readonly string[] TurnGames = { "fourdown", "hearts", "broadside", "checkers", "chess", "backgammon", "dots" };
        static readonly string[] BoardKinds = { "checkers", "chess", "backgammon", "dots" };
        static readonly Dictionary<string, string> PvpNames = new Dictionary<string, string> {
            { "fourdown", "Four Down" }, { "hearts", "Hearts" }, { "broadside", "Broadside" }, { "checkers", "Checkers" },
            { "chess", "Chess" }, { "backgammon", "Backgammon" }, { "dots", "Dots and Boxes" } };
        static readonly Dictionary<string, string> PvpBlurbs = new Dictionary<string, string> {
            { "fourdown", "Drop discs; four in a row wins." }, { "hearts", "Four seats; dodge hearts and the queen of spades." },
            { "broadside", "Hide your fleet, then hunt theirs." }, { "checkers", "Jump and crown; take them all." },
            { "chess", "The classic. Checkmate wins." }, { "backgammon", "Race your 15 checkers home with the dice." },
            { "dots", "Close a box, keep your turn." } };

        string pvpMode = "friend";          // "friend" | "random"
        Person pvpFriend;                   // the friend you'll play
        string pvpGame;                     // a TurnGames key or "race:<puzzle>"
        OpenGame[] openGames; bool openLoading;
        RaceGame[] raceGames;
        BroadsideGame[] broadsideGames;
        readonly Dictionary<string, BoardSummary[]> boardGames = new Dictionary<string, BoardSummary[]>();
        bool pvpLoading; string pvpSig = "";

        static bool IsRace(string key) { return key != null && key.StartsWith("race:"); }
        static string RaceKey(string key) { return key.Substring(5); }
        static string PvpName(string key)
        {
            if (key == null) return "";
            if (IsRace(key)) { string g = RaceKey(key); return "Race · " + (TypeNames.ContainsKey(g) ? TypeNames[g] : g); }
            return PvpNames.ContainsKey(key) ? PvpNames[key] : key;
        }

        // ---------- loading ----------
        async System.Threading.Tasks.Task LoadPvpGames()
        {
            if (!ServerLink.Online || pvpLoading) return;
            pvpLoading = true;
            try
            {
                var tasks = new List<System.Threading.Tasks.Task>();
                var rt = ServerLink.Races(); var bt = ServerLink.BroadsideGames();
                var bts = BoardKinds.ToDictionary(k => k, k => ServerLink.BoardGames(k));
                tasks.Add(rt); tasks.Add(bt); tasks.AddRange(bts.Values.Cast<System.Threading.Tasks.Task>());
                tasks.Add(LoadHeartsGames());
                await System.Threading.Tasks.Task.WhenAll(tasks);
                if (rt.Result != null) raceGames = rt.Result.races ?? new RaceGame[0];
                if (bt.Result != null) broadsideGames = bt.Result.games ?? new BroadsideGame[0];
                foreach (var kv in bts) if (kv.Value.Result != null) boardGames[kv.Key] = kv.Value.Result.games ?? new BoardSummary[0];
            }
            finally { pvpLoading = false; }
        }

        async void RefreshPvp()
        {
            await RefreshOnline();
            await LoadPvpGames();
            string sig = PvpSignature();
            if (sig != pvpSig) { pvpSig = sig; if (currentScreen == (Action)PvpScreen && dialog == null) Show(PvpScreen, "friends"); }
        }

        string PvpSignature()
        {
            var parts = PvpEntries().Select(e => e.Key + e.Sub + e.Tag);
            return string.Join("|", parts);
        }

        /// <summary>Games where it's your move, across every PvP game (for the home screen and badges).</summary>
        int PvpYourTurns() { return PvpEntries().Count(e => e.YourTurn && !e.Over); }

        class PvpEntry { public string Key, Badge, Title, Sub, Tag; public bool YourTurn, Over; public long Updated; public Action Open; }

        List<PvpEntry> PvpEntries()
        {
            var all = new List<PvpEntry>();
            foreach (var g in onlineGames)
            {
                var game = g; string name = g.open ? "ANYONE" : string.IsNullOrEmpty(g.opponent_name) ? "Friend" : g.opponent_name;
                string sub = g.Over ? (g.Draw ? "Draw" : g.you_won ? "You won" : "You lost") : g.open ? "Waiting for someone to join" : g.your_turn ? "Your turn" : "Waiting on " + name;
                all.Add(new PvpEntry { Key = "f" + g.id, Badge = "4", Title = ("FOUR DOWN VS. " + name).ToUpperInvariant(), Sub = sub + " · " + Ago(g.updated),
                    Tag = g.Over ? (g.Draw ? "DRAW" : g.you_won ? "WON" : "LOST") : g.your_turn ? "PLAY" : "WAIT", YourTurn = g.your_turn, Over = g.Over, Updated = g.updated, Open = () => OpenOnlineFour(game) });
            }
            if (heartsGames != null)
                foreach (var h in heartsGames)
                {
                    var id = h.id;
                    string with = string.Join(", ", (h.others ?? new string[0]).Select(n => n.Replace(" (computer)", "*")));
                    string sub = h.over ? (h.won ? "You won" : "Game over") : h.phase == "waiting" ? "Waiting for players to join" : (h.your_turn ? "Your turn" : "Waiting") + " · hand " + (h.hand_no + 1);
                    all.Add(new PvpEntry { Key = "h" + h.id, Badge = "♥", Title = "HEARTS WITH " + with.ToUpperInvariant(), Sub = sub + " · " + Ago(h.updated),
                        Tag = h.over ? (h.won ? "WON" : "DONE") : h.your_turn ? "PLAY" : "LOOK", YourTurn = h.your_turn, Over = h.over, Updated = h.updated, Open = () => OpenHearts(id) });
                }
            if (raceGames != null)
                foreach (var r in raceGames)
                {
                    var race = r; string name = r.open ? "ANYONE" : r.opponent_name;
                    string sub = r.Over ? (r.Draw ? "Tie" : r.you_won ? "You won" : "You lost") + (r.your_score >= 0 ? " · you " + Clock(r.your_score) : "") + (r.their_score >= 0 ? " · them " + Clock(r.their_score) : "")
                        : r.your_turn ? (r.started ? "Your clock is running!" : "Your turn to race") : r.open ? "Waiting for someone to join" : "You finished in " + Clock(r.your_score) + " · waiting on " + name;
                    all.Add(new PvpEntry { Key = "r" + r.id, Badge = "⏱".Length > 0 ? "R" : "R", Title = ("RACE · " + (TypeNames.ContainsKey(r.game) ? TypeNames[r.game] : r.game) + " VS. " + name).ToUpperInvariant(),
                        Sub = sub, Tag = r.Over ? (r.Draw ? "TIE" : r.you_won ? "WON" : "LOST") : r.your_turn ? "RACE" : "WAIT", YourTurn = r.your_turn, Over = r.Over, Updated = r.updated, Open = () => OpenRace(race) });
                }
            if (broadsideGames != null)
                foreach (var b in broadsideGames)
                {
                    var id = b.id; string name = b.open ? "ANYONE" : b.opponent_name;
                    string sub = b.Over ? (b.Draw ? "Draw" : b.you_won ? "You won" : "You lost") : b.open ? "Waiting for someone to join" : b.phase == "place" ? (b.placed ? "Waiting for their fleet" : "Place your fleet") : b.your_turn ? "Your shot" : "Waiting on " + name;
                    all.Add(new PvpEntry { Key = "b" + b.id, Badge = "B", Title = ("BROADSIDE VS. " + name).ToUpperInvariant(), Sub = sub + " · " + Ago(b.updated),
                        Tag = b.Over ? (b.Draw ? "DRAW" : b.you_won ? "WON" : "LOST") : b.your_turn ? "PLAY" : "WAIT", YourTurn = b.your_turn, Over = b.Over, Updated = b.updated, Open = () => OpenBroadside(id) });
                }
            foreach (var kind in BoardKinds)
            {
                BoardSummary[] list; if (!boardGames.TryGetValue(kind, out list)) continue;
                foreach (var g in list)
                {
                    var id = g.id; var k = kind; string name = g.open ? "ANYONE" : g.opponent_name;
                    string score = kind == "dots" ? " · " + g.score + "–" + g.their_score : kind == "checkers" ? " · " + g.pieces + " v " + g.their_pieces : kind == "backgammon" ? " · off " + g.off + " v " + g.their_off : "";
                    string sub = g.Over ? (g.Draw ? "Draw" : g.you_won ? "You won" : "You lost") : g.open && g.moves > 0 ? "Waiting for someone to join" : g.your_turn ? (g.check ? "Your move · CHECK!" : "Your move") : "Waiting on " + name;
                    all.Add(new PvpEntry { Key = kind + g.id, Badge = PvpNames[kind].Substring(0, 1), Title = (PvpNames[kind] + " VS. " + name).ToUpperInvariant(), Sub = sub + score + " · " + Ago(g.updated),
                        Tag = g.Over ? (g.Draw ? "DRAW" : g.you_won ? "WON" : "LOST") : g.your_turn ? "PLAY" : "WAIT", YourTurn = g.your_turn, Over = g.Over, Updated = g.updated, Open = () => OpenBoard(k, id) });
                }
            }
            return all;
        }

        // ---------- the PvP tab ----------
        void PvpScreen()
        {
            RectTransform body;
            Titled("PvP", "Take on a friend or a random player · take your turn any time", Theme.Friends, out body);
            var list = ScrollList(body);
            if (!ServerLink.Online)
            {
                K.Label(Row(list, 34), "OFFLINE: " + (ServerLink.LastError ?? "connecting...").ToUpperInvariant(), Theme.Display, 16, Theme.Soft);
                K.TextButton(Row(list, 54), "Try connecting again", Theme.News, Theme.Hex("141414"), () => { Toast("Connecting..."); ConnectServer(); });
                ListRow(Row(list, 66), "C", "PRACTICE VS. COMPUTER", "Four Down · record " + P.SarahWins + "–" + P.SarahLosses, "PLAY", Theme.Friends, StartFourDown);
                return;
            }

            Section(list, "1 · OPPONENT");
            var seg = Row(list, 54);
            string[] modes = { "friend", "random" }; string[] labels = { "FRIEND", "RANDOM" };
            for (int i = 0; i < 2; i++)
            {
                string m = modes[i];
                var cell = K.Rect(seg, m); K.Place(cell, i / 2f, 0, (i + 1) / 2f, 1);
                cell.offsetMin = new Vector2(i == 0 ? 0 : 5, 0); cell.offsetMax = new Vector2(i == 1 ? 0 : -5, 0);
                K.TextButton(cell, labels[i], pvpMode == m ? Theme.Friends : Theme.Panel, Theme.Ink, () =>
                {
                    pvpMode = m;
                    if (m == "random") { openGames = null; Show(PvpOpenScreen, "friends"); } else Show(PvpFriendPicker, "friends");
                }, 20);
            }
            if (pvpMode == "friend")
            {
                if (pvpGame == "hearts" && heartsInvite.Count > 0)
                {
                    var names = HeartsInviteNames();
                    ListRow(Row(list, 66), "♥", "VS. " + string.Join(", ", names).ToUpperInvariant(), heartsInvite.Count < 3 ? "The computer fills the other " + (3 - heartsInvite.Count) + (heartsInvite.Count == 2 ? " seat" : " seats") : "A full table of friends", "CHANGE", Theme.Friends, () => Show(PvpFriendPicker, "friends"));
                }
                else if (pvpFriend != null)
                    ListRow(Row(list, 66), pvpFriend.name.Substring(0, 1).ToUpperInvariant(), "VS. " + pvpFriend.name.ToUpperInvariant(), "LV " + Math.Max(1, pvpFriend.level) + " · your friend", "CHANGE", Theme.Friends, () => Show(PvpFriendPicker, "friends"));
                else ListRow(Row(list, 66), "?", "CHOOSE A FRIEND", "Pick who you'll play", "PICK", Theme.Friends, () => Show(PvpFriendPicker, "friends"));
            }
            else
            {
                int n = openGames == null ? -1 : openGames.Length;
                ListRow(Row(list, 66), "?", "NEW GAME FOR ANYONE", n < 0 ? "Or join someone waiting" : n == 0 ? "Nobody's waiting: start one and others can join" : n + " game" + (n == 1 ? "" : "s") + " waiting for an opponent · tap to join one", "OPEN", Theme.Friends, () => { openGames = null; Show(PvpOpenScreen, "friends"); });
                if (openGames == null) LoadOpenGames(false);
            }

            Section(list, "2 · GAME");
            if (pvpGame == null) ListRow(Row(list, 66), "?", "SELECT GAME", "Take-turns games and puzzle races", "PICK", Theme.Friends, () => Show(PvpGamePicker, "friends"));
            else ListRow(Row(list, 66), IsRace(pvpGame) ? "R" : PvpName(pvpGame).Substring(0, 1), PvpName(pvpGame).ToUpperInvariant(),
                IsRace(pvpGame) ? "Same puzzle for both · fastest time wins" : PvpBlurbs[pvpGame], "CHANGE", Theme.Friends, () => Show(PvpGamePicker, "friends"));

            var playRow = Row(list, 76);
            var pr = K.Rect(playRow, "Play"); K.Place(pr, .18f, 0, .82f, 1);
            K.TextButton(pr, "PLAY", Theme.Pow, Theme.Ink, PvpPlay, 34);

            var entries = PvpEntries();
            var active = entries.Where(e => !e.Over).OrderByDescending(e => e.YourTurn).ThenByDescending(e => e.Updated).ToList();
            var done = entries.Where(e => e.Over).OrderByDescending(e => e.Updated).Take(5).ToList();
            if (active.Count > 0) { Section(list, "YOUR GAMES"); foreach (var e in active) ListRow(Row(list, 66), e.Badge, e.Title, e.Sub, e.Tag, e.YourTurn ? Theme.Pow : Theme.Friends, e.Open); }
            if (done.Count > 0) { Section(list, "RECENT"); foreach (var e in done) ListRow(Row(list, 66), e.Badge, e.Title, e.Sub, e.Tag, Theme.Friends, e.Open); }
            Section(list, "PRACTICE");
            ListRow(Row(list, 66), "C", "PRACTICE VS. COMPUTER", "Four Down · record " + P.SarahWins + "–" + P.SarahLosses, "PLAY", Theme.Friends, StartFourDown);
            RefreshPvp();
            if (friendsInfo == null) { var _ = LoadFriends(true); }
        }

        List<string> HeartsInviteNames()
        {
            var fs = friendsInfo != null && friendsInfo.friends != null ? friendsInfo.friends : new Person[0];
            return fs.Where(f => heartsInvite.Contains(f.id)).Select(f => f.name).ToList();
        }

        // ---------- pick a friend ----------
        void PvpFriendPicker()
        {
            RectTransform body;
            bool hearts = pvpGame == "hearts";
            Titled("Choose a friend", hearts ? "Hearts: pick up to 3 friends; the computer fills empty seats" : "Who do you want to play?", Theme.Friends, out body);
            var list = ScrollList(body);
            K.TextButton(Row(list, 50), "‹ Back", Theme.Panel, Theme.Ink, () => Show(PvpScreen, "friends"), 18);
            var friends = friendsInfo != null && friendsInfo.friends != null ? friendsInfo.friends : new Person[0];
            if (friendsInfo == null)
            {
                if (!ServerLink.Online) { Note(list, "You're offline. Connect to play your friends.", 40); return; }
                Note(list, "Loading your friends...", 40); var _ = LoadFriendsThen(PvpFriendPicker); return;
            }
            if (friends.Length == 0)
            {
                Note(list, "No friends yet. Add some from the account menu (tap your picture, then FRIENDS), or play a random opponent.", 70);
                K.TextButton(Row(list, 54), "Add friends", Theme.Friends, Theme.Ink, () => { friendsTab = "add"; Show(FriendsList, ""); }, 20);
                return;
            }
            foreach (var x in friends.OrderBy(f => f.name))
            {
                var p = x;
                if (hearts)
                {
                    bool on = heartsInvite.Contains(p.id);
                    PersonRow(list, p.name, on ? "In the game" : "LV " + Math.Max(1, p.level), on ? "IN" : "ADD", on ? Theme.Cards : Theme.Hex("3a3640"), () =>
                    {
                        if (heartsInvite.Contains(p.id)) heartsInvite.Remove(p.id);
                        else if (heartsInvite.Count >= 3) { Toast("Three friends at most"); return; }
                        else heartsInvite.Add(p.id);
                        pvpFriend = p;
                        Show(PvpFriendPicker, "friends");
                    }, null, Color.clear, null);
                }
                else PersonRow(list, p.name, "LV " + Math.Max(1, p.level), "PICK", Theme.Friends, () => { pvpFriend = p; pvpMode = "friend"; Show(PvpScreen, "friends"); }, null, Color.clear, null);
            }
            if (hearts) K.TextButton(Row(list, 56), "Done", Theme.Friends, Theme.Ink, () => { pvpMode = "friend"; Show(PvpScreen, "friends"); }, 20);
        }

        async System.Threading.Tasks.Task LoadFriendsThen(Action screen)
        {
            await LoadFriends(true);
            // Only redraw once the list has actually arrived (otherwise this would ask again forever).
            if (friendsInfo != null && currentScreen == screen) Show(screen, "friends");
        }

        // ---------- pick a game ----------
        void PvpGamePicker()
        {
            RectTransform body;
            Titled("Select game", "Take turns, or race the same puzzle", Theme.Friends, out body);
            var list = ScrollList(body);
            K.TextButton(Row(list, 50), "‹ Back", Theme.Panel, Theme.Ink, () => Show(PvpScreen, "friends"), 18);
            Section(list, "TAKE TURNS");
            foreach (var k in TurnGames)
            {
                var key = k;
                ListRow(Row(list, 66), PvpNames[k].Substring(0, 1), PvpNames[k].ToUpperInvariant(), PvpBlurbs[k], pvpGame == k ? "PICKED" : "PICK",
                    pvpGame == k ? Theme.Pow : Theme.Friends, () => PickPvpGame(key));
            }
            Section(list, "PUZZLE RACES");
            Note(list, "You both get the same puzzle. Fastest time wins; each hint adds 30 seconds.", 48);
            foreach (var g in Daily.All)
            {
                if (!TypeNames.ContainsKey(g)) continue;
                if (Daily.WordGames.Contains(g) && !WordData.Loaded) continue;
                var key = "race:" + g;
                ListRow(Row(list, 66), "R", TypeNames[g].ToUpperInvariant(), TypeBlurbs.ContainsKey(g) ? TypeBlurbs[g] : "", pvpGame == key ? "PICKED" : "PICK",
                    pvpGame == key ? Theme.Pow : Theme.Friends, () => PickPvpGame(key));
            }
        }

        void PickPvpGame(string key)
        {
            pvpGame = key;
            if (key == "hearts" && pvpFriend != null && heartsInvite.Count == 0) heartsInvite.Add(pvpFriend.id);
            Show(PvpScreen, "friends");
        }

        // ---------- random: open games ----------
        async void LoadOpenGames(bool redraw)
        {
            if (openLoading) return;
            openLoading = true;
            try
            {
                var l = await ServerLink.OpenGameList();
                openGames = l != null && l.games != null ? l.games : new OpenGame[0];
            }
            finally { openLoading = false; }
            if (currentScreen == (Action)PvpOpenScreen || currentScreen == (Action)PvpScreen) Show(currentScreen, "friends");
        }

        void PvpOpenScreen()
        {
            RectTransform body;
            Titled("Random opponent", "Join a game someone opened, or start a new one for anyone", Theme.Friends, out body);
            var list = ScrollList(body);
            var top = Row(list, 56);
            var a = K.Rect(top, "Back"); K.Place(a, 0, 0, .3f, 1); a.offsetMax = new Vector2(-5, 0);
            K.TextButton(a, "‹ Back", Theme.Panel, Theme.Ink, () => Show(PvpScreen, "friends"), 18);
            var b = K.Rect(top, "New"); K.Place(b, .3f, 0, 1, 1); b.offsetMin = new Vector2(5, 0);
            K.TextButton(b, "Start a new game", Theme.Friends, Theme.Ink, () => { pvpMode = "random"; Show(pvpGame == null ? (Action)PvpGamePicker : PvpScreen, "friends"); }, 18);
            if (openGames == null) { Note(list, "Looking for open games...", 40); LoadOpenGames(true); return; }
            if (openGames.Length == 0) { Note(list, "Nobody's waiting right now. Start a new game and it'll be listed here for others to join.", 60); return; }
            K.TextButton(Row(list, 56), "Join a random game" + (pvpGame != null && openGames.Any(o => o.game == pvpGame) ? " of " + PvpName(pvpGame) : ""), Theme.Pow, Theme.Ink, () =>
            {
                var pool = pvpGame != null && openGames.Any(o => o.game == pvpGame) ? openGames.Where(o => o.game == pvpGame).ToArray() : openGames;
                JoinOpen(pool[rand.Next(pool.Length)]);
            }, 20);
            Section(list, "WAITING FOR AN OPPONENT");
            foreach (var x in openGames.OrderByDescending(o => o.game == pvpGame).ThenByDescending(o => o.created))
            {
                var o = x;
                string sub = o.host_name + " · LV " + Math.Max(1, o.host_level) + (o.game == "hearts" ? " · " + o.seats_open + " seat" + (o.seats_open == 1 ? "" : "s") + " open" : "") + " · " + Ago(o.created);
                ListRow(Row(list, 66), IsRace(o.game) ? "R" : PvpName(o.game).Substring(0, 1), PvpName(o.game).ToUpperInvariant(), sub, "JOIN", Theme.Friends, () => JoinOpen(o));
            }
        }

        async void JoinOpen(OpenGame o)
        {
            Toast("Joining...");
            var r = await ServerLink.JoinOpenGame(o.id);
            if (r == null) { Toast(ServerLink.LastError ?? "Couldn't join"); openGames = null; Show(PvpOpenScreen, "friends"); return; }
            openGames = null;
            OpenPvp(r.game, r.id);
        }

        /// <summary>Opens any PvP game by its kind and id.</summary>
        async void OpenPvp(string kind, string id)
        {
            if (kind == "fourdown") { var g = await ServerLink.GetGame(id); if (g == null) { Toast(ServerLink.LastError ?? "Couldn't open the game"); return; } var _ = RefreshOnline(); OpenOnlineFour(g); }
            else if (kind == "hearts") OpenHearts(id);
            else if (kind == "broadside") OpenBroadside(id);
            else if (IsRace(kind)) { var r = await ServerLink.RaceGet(id); if (r == null) { Toast(ServerLink.LastError ?? "Couldn't open the race"); return; } OpenRace(r); }
            else OpenBoard(kind, id);
        }

        // ---------- PLAY ----------
        bool pvpBusy;
        async void PvpPlay()
        {
            if (pvpBusy) return;
            if (pvpGame == null) { Toast("Select a game first"); Show(PvpGamePicker, "friends"); return; }
            bool random = pvpMode == "random";
            string opp = null;
            if (!random)
            {
                if (pvpGame == "hearts") { if (heartsInvite.Count == 0 && pvpFriend != null) heartsInvite.Add(pvpFriend.id); }
                else if (pvpFriend == null) { Toast("Choose a friend first"); Show(PvpFriendPicker, "friends"); return; }
                else opp = pvpFriend.id;
                if (pvpGame == "hearts" && heartsInvite.Count == 0) { Toast("Choose a friend first"); Show(PvpFriendPicker, "friends"); return; }
            }
            pvpBusy = true;
            Debug.Log("[pvp] play " + pvpGame + " vs " + (random ? "anyone" : opp ?? "hearts friends"));
            Toast(random ? "Starting a game for anyone..." : "Starting the game...");
            // Never leave PLAY dead if a call never answers.
            float started = Time.realtimeSinceStartup;
            StartCoroutine(After(20f, () => { if (pvpBusy && Time.realtimeSinceStartup - started >= 19f) { pvpBusy = false; Debug.LogWarning("[pvp] play timed out"); } }));
            try
            {
                switch (pvpGame)
                {
                    case "fourdown":
                    {
                        var g = random ? await ServerLink.CreateOpenFourDown() : await ServerLink.Challenge(opp);
                        if (g == null) break;
                        var _ = RefreshOnline(); OpenOnlineFour(g); return;
                    }
                    case "hearts":
                    {
                        var g = random ? await ServerLink.HeartsCreateOpen(heartsTarget) : await ServerLink.HeartsCreate(heartsInvite.ToArray(), heartsTarget);
                        if (g == null) break;
                        heartsGames = null; ShowHearts(g); return;
                    }
                    case "broadside":
                    {
                        var g = await ServerLink.BroadsideCreate(random ? null : opp);
                        if (g == null) break;
                        ShowBroadside(g); return;
                    }
                    default:
                        if (IsRace(pvpGame))
                        {
                            var r = await ServerLink.RaceCreate(RaceKey(pvpGame), random ? null : opp);
                            if (r == null) break;
                            OpenRace(r); return;
                        }
                        await CreateBoard(pvpGame, random ? null : opp);
                        return;
                }
                Debug.LogWarning("[pvp] play failed: " + ServerLink.LastError);
                Toast(ServerLink.LastError ?? "Couldn't start the game");
            }
            catch (Exception e) { Debug.LogException(e); Toast("Couldn't start the game"); }
            finally { pvpBusy = false; }
        }
    }
}
