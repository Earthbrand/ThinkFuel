// Think Fuel: the PvP tab's pop-up cards (Mike, Dec 14 2026).
//   FRIEND        a card with your friend list to scroll; tap one to play them (Hearts: pick up to 3, then DONE).
//   RANDOM        a slot-machine reel spins through the players waiting for an opponent right now (the server's open
//                 games, pvp_open_list) and lands on one at random. CHALLENGE joins their game, RESPIN spins again.
//                 Only real waiting players are shown: the server has no "any player" list, so with nobody waiting the
//                 card offers to open a game for anyone instead.
//   HEAD TO HEAD  the take-turns games to choose from.   PUZZLE RACE  the puzzles to race.
// PopCard() is the shared pop-up: a comic panel over the screen with a title, a line under it, a body and buttons.
using System;
using System.Collections.Generic;
using System.Linq;
using ThinkFuel.Core;
using ThinkFuel.Online;
using UnityEngine;
using UnityEngine.UI;

namespace ThinkFuel.UI
{
    /// <summary>The RANDOM card's reel: names roll past, slow down, and stop on the one picked. Dies with the card.</summary>
    public class NameReel : MonoBehaviour
    {
        public Text above, middle, below;
        public RectTransform strip;
        public float rowHeight = 48;
        string[] names = new string[0];
        int steps, last = -1; float t, duration;
        Action onDone; bool spinning;

        public bool Spinning { get { return spinning; } }

        /// <summary>Rolls through names and stops on names[target] after about 2 seconds.</summary>
        public void Spin(string[] list, int target, Action done)
        {
            names = list; onDone = done; t = 0; last = -1; spinning = names.Length > 0;
            int laps = Mathf.Max(1, Mathf.CeilToInt(22f / Mathf.Max(1, names.Length)));
            steps = laps * names.Length + target;
            duration = 2.1f;
            if (!spinning) return;
            Draw(0);
        }

        void Update()
        {
            if (!spinning) return;
            t += Mathf.Min(Time.unscaledDeltaTime, .1f);
            float p = Mathf.Clamp01(t / duration);
            float pos = steps * (1 - Mathf.Pow(1 - p, 3));   // fast, then easing to a stop
            Draw(pos);
            if (p >= 1) { spinning = false; Draw(steps); var d = onDone; onDone = null; if (d != null) d(); }
        }

        void Draw(float pos)
        {
            int i = Mathf.FloorToInt(pos); float frac = pos - i;
            int n = names.Length; if (n == 0) return;
            Func<int, string> at = k => names[((k % n) + n) % n];
            middle.text = at(i); above.text = at(i - 1); below.text = at(i + 1);
            if (strip != null) strip.anchoredPosition = new Vector2(0, -frac * rowHeight);   // names roll down into view
            if (i != last) { last = i; if (spinning) Sfx.Tap(); }
        }
    }

    public partial class App
    {
        GameObject cardGo; string cardName;   // which card is open (dialog is the same object while it is)
        bool CardOpen(string name) { return cardGo != null && dialog == cardGo && cardName == name; }

        /// <summary>A pop-up card over the screen: title, a line under it, a body to fill, and buttons along the bottom.
        /// Tapping outside closes it. Returns the card's inner rect.</summary>
        RectTransform PopCard(string title, string sub, string[] labels, Action[] actions, Color[] fills, out RectTransform body)
        {
            CloseDialog();
            Sfx.Open();
            var shade = Shade("Card", .65f); dialog = shade.gameObject;
            K.Button(shade, CloseDialog);
            var box = K.Rect(shade, "Box"); K.Place(box, .04f, .09f, .96f, .9f);
            box.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0);
            K.Button(box, () => { });   // taps inside the card don't close it
            var inner = K.Panel(box, Theme.Panel, 6, 3, .7f);
            box.Find("Shadow").GetComponent<Image>().color = Theme.Friends;
            var t = K.Inked(K.Label(inner, title, Theme.Display, 30, Theme.Yellow, TextAnchor.MiddleLeft, true), 2);
            K.Strip(t.rectTransform, true, 42, 10); t.rectTransform.offsetMin = new Vector2(14, t.rectTransform.offsetMin.y); t.rectTransform.offsetMax = new Vector2(-14, t.rectTransform.offsetMax.y);
            var s = K.Label(inner, sub ?? "", Theme.Body, 16, Theme.Soft, TextAnchor.UpperLeft, true);
            K.Strip(s.rectTransform, true, 40, 52); s.rectTransform.offsetMin = new Vector2(14, s.rectTransform.offsetMin.y); s.rectTransform.offsetMax = new Vector2(-14, s.rectTransform.offsetMax.y);
            body = K.Rect(inner, "Body"); body.offsetMin = new Vector2(12, labels.Length > 0 ? 80 : 12); body.offsetMax = new Vector2(-12, -96);
            if (labels.Length > 0)
            {
                var row = K.Strip(K.Rect(inner, "Buttons"), false, 56, 14); row.offsetMin = new Vector2(12, row.offsetMin.y); row.offsetMax = new Vector2(-12, row.offsetMax.y);
                for (int i = 0; i < labels.Length; i++)
                {
                    var a = actions[i];
                    var cell = K.Rect(row, labels[i]); K.Place(cell, i / (float)labels.Length, 0, (i + 1) / (float)labels.Length, 1);
                    cell.offsetMin = new Vector2(i == 0 ? 0 : 5, 0); cell.offsetMax = new Vector2(i == labels.Length - 1 ? 0 : -5, 0);
                    K.TextButton(cell, labels[i], fills[i], Theme.Ink, () => a(), 20);
                }
            }
            cardGo = dialog; cardName = title;
            return inner;
        }

        /// <summary>A big two-line choice button (FRIEND / RANDOM, HEAD TO HEAD / PUZZLE RACE). on: lit in the PvP colour.</summary>
        void ChoiceButton(RectTransform rt, string title, string sub, bool on, Action onTap)
        {
            var inner = K.Panel(rt, on ? Theme.Friends : Theme.Panel, 4, 3, .8f);
            var t = K.Inked(K.Label(inner, title, Theme.Display, 22, Theme.Ink, TextAnchor.LowerLeft, true), 2, null, false);
            K.Place(t.rectTransform, 0, .45f, 1, 1); t.rectTransform.offsetMin = new Vector2(10, 0); t.rectTransform.offsetMax = new Vector2(-8, -4);
            var s = K.Label(inner, sub, Theme.Display, 14, on ? Theme.Ink : Theme.Soft, TextAnchor.UpperLeft, true);
            K.Place(s.rectTransform, 0, 0, 1, .45f); s.rectTransform.offsetMin = new Vector2(10, 4); s.rectTransform.offsetMax = new Vector2(-8, 0);
            K.Button(rt, onTap);
        }

        // ---------- FRIEND ----------
        void FriendPickerCard()
        {
            bool hearts = pvpGame == "hearts";
            RectTransform body;
            PopCard("PICK A FRIEND", hearts ? "Hearts: pick up to 3 friends; the computer fills empty seats" : "Tap the friend you want to play",
                new[] { hearts ? "DONE" : "CLOSE" },
                new Action[] { () => { CloseDialog(); if (hearts && heartsInvite.Count > 0) { pvpMode = "friend"; Show(PvpScreen, "friends"); } } },
                new[] { hearts ? Theme.Friends : Theme.Panel }, out body);
            var list = ScrollList(body);
            if (!ServerLink.Online) { Note(list, "You're offline. Connect to play your friends.", 50); return; }
            if (friendsInfo == null) { Note(list, "Loading your friends...", 40); LoadFriendsForCard(); return; }
            var friends = friendsInfo.friends ?? new Person[0];
            if (friends.Length == 0)
            {
                Note(list, "No friends yet. Invite someone or add them by name on the Friends page, or tap RANDOM to play someone waiting.", 80);
                K.TextButton(Row(list, 54), "Invite or add friends", Theme.Friends, Theme.Ink, () => { CloseDialog(); friendsTab = "friends"; Show(FriendsList, ""); }, 20);
                return;
            }
            foreach (var x in friends.OrderBy(f => f.name))
            {
                var p = x;
                if (hearts)
                {
                    bool on = heartsInvite.Contains(p.id);
                    Action toggle = () =>
                    {
                        if (heartsInvite.Contains(p.id)) heartsInvite.Remove(p.id);
                        else if (heartsInvite.Count >= 3) { Toast("Three friends at most"); return; }
                        else heartsInvite.Add(p.id);
                        pvpFriend = p; pvpMode = "friend";
                        FriendPickerCard();
                    };
                    PersonRow(list, p.name, on ? "In the game" : "LV " + Math.Max(1, p.level), on ? "IN" : "ADD", on ? Theme.Cards : Theme.Hex("3a3640"), toggle, null, Color.clear, null, toggle);
                }
                else
                {
                    bool picked = pvpMode == "friend" && pvpFriend != null && pvpFriend.id == p.id;
                    Action pick = () => { pvpFriend = p; pvpMode = "friend"; CloseDialog(); Show(PvpScreen, "friends"); };
                    PersonRow(list, p.name, "LV " + Math.Max(1, p.level), picked ? "PICKED" : "PICK", picked ? Theme.Pow : Theme.Friends, pick, null, Color.clear, null, pick);
                }
            }
        }

        async void LoadFriendsForCard()
        {
            await LoadFriends(true);
            if (friendsInfo != null && CardOpen("PICK A FRIEND")) FriendPickerCard();
        }

        // ---------- RANDOM ----------
        OpenGame randomPick;
        NameReel randomReel; Text randomInfo;

        /// <summary>The open games the reel picks from: the selected game's if anyone's waiting for one, else every one.</summary>
        OpenGame[] RandomPool()
        {
            if (openGames == null) return null;
            if (pvpGame != null && openGames.Any(o => o.game == pvpGame)) return openGames.Where(o => o.game == pvpGame).ToArray();
            return openGames;
        }

        void RandomOpponentCard()
        {
            var pool = RandomPool();
            bool any = pool != null && pool.Length > 0;
            bool forGame = any && pvpGame != null && pool[0].game == pvpGame;
            RectTransform body;
            string sub = pool == null ? "Looking for players waiting for a game..."
                : !any ? "Nobody's waiting for an opponent right now"
                : pool.Length + (pool.Length == 1 ? " player is" : " players are") + " waiting" + (forGame ? " for " + PvpName(pvpGame) : " for a game") + " right now";
            if (any)
                PopCard("RANDOM OPPONENT", sub, new[] { "CHALLENGE", "RESPIN" },
                    new Action[] { RandomChallenge, () => SpinRandom(pool) }, new[] { Theme.Pow, Theme.Friends }, out body);
            else
                PopCard("RANDOM OPPONENT", sub, new[] { "CLOSE" }, new Action[] { CloseDialog }, new[] { Theme.Panel }, out body);
            randomPick = null; randomReel = null; randomInfo = null;
            if (!ServerLink.Online) { Note(ScrollList(body), "You're offline. Connect to find a player.", 50); return; }

            if (pool == null) { K.Label(body, "SPINNING UP...", Theme.Display, 22, Theme.Soft, TextAnchor.MiddleCenter, true); LoadOpenForCard(); return; }

            // Two buttons along the bottom of the body: open a game for anyone, or see every open game.
            var foot = K.Strip(K.Rect(body, "Foot"), false, 50, 0);
            var f1 = K.Rect(foot, "Open"); K.Place(f1, 0, 0, .55f, 1); f1.offsetMax = new Vector2(-5, 0);
            K.TextButton(f1, "Open one for anyone", Theme.Panel, Theme.Ink, () => { pvpMode = "random"; CloseDialog(); Show(PvpScreen, "friends"); Toast("PLAY opens a game anyone can join"); }, 16);
            var f2 = K.Rect(foot, "All"); K.Place(f2, .55f, 0, 1, 1); f2.offsetMin = new Vector2(5, 0);
            K.TextButton(f2, "See all open games", Theme.Panel, Theme.Ink, () => { CloseDialog(); Show(PvpOpenScreen, "friends"); }, 16);

            if (!any)
            {
                var n = K.Label(body, "Open a game for anyone and it's listed for other players to join. You'll get a notification when someone does.", Theme.Body, 18, Theme.Ink, TextAnchor.MiddleCenter, true);
                n.rectTransform.offsetMin = new Vector2(10, 60); n.rectTransform.offsetMax = new Vector2(-10, -10);
                return;
            }

            // The reel: a black window, the picked row framed in yellow, names rolling through.
            var win = K.Rect(body, "Reel"); K.Place(win, 0, .42f, 1, .92f);
            var wIn = K.Panel(win, Color.black, 4, 3, .5f);
            wIn.gameObject.AddComponent<RectMask2D>();
            const float rowH = 48;
            var strip = K.Rect(wIn, "Strip"); strip.anchorMin = new Vector2(0, .5f); strip.anchorMax = new Vector2(1, .5f); strip.sizeDelta = new Vector2(0, rowH * 3);
            Func<float, int, Color, Text> line = (y, size, c) =>
            {
                var l = K.Label(strip, "", Theme.Display, size, c, TextAnchor.MiddleCenter, true);
                l.rectTransform.anchorMin = new Vector2(0, .5f); l.rectTransform.anchorMax = new Vector2(1, .5f);
                l.rectTransform.sizeDelta = new Vector2(-20, rowH); l.rectTransform.anchoredPosition = new Vector2(0, y);
                return l;
            };
            var above = line(rowH, 22, new Color(Theme.Ink.r, Theme.Ink.g, Theme.Ink.b, .35f));
            var middle = K.Inked(line(0, 34, Theme.Yellow), 2, Theme.Pow);
            var below = line(-rowH, 22, new Color(Theme.Ink.r, Theme.Ink.g, Theme.Ink.b, .35f));
            var frame = K.Rect(wIn, "Pick"); frame.anchorMin = new Vector2(0, .5f); frame.anchorMax = new Vector2(1, .5f); frame.sizeDelta = new Vector2(-12, rowH + 4);
            var top = K.Img(frame, "Top", Theme.Yellow); K.Strip(top.rectTransform, true, 3); top.raycastTarget = false;
            var bot = K.Img(frame, "Bottom", Theme.Yellow); K.Strip(bot.rectTransform, false, 3); bot.raycastTarget = false;
            randomReel = win.gameObject.AddComponent<NameReel>();
            randomReel.above = above; randomReel.middle = middle; randomReel.below = below; randomReel.strip = strip; randomReel.rowHeight = rowH;

            randomInfo = K.Label(body, "", Theme.Body, 18, Theme.Ink, TextAnchor.MiddleCenter, true);
            K.Place(randomInfo.rectTransform, 0, .2f, 1, .4f);
            SpinRandom(pool);
        }

        void SpinRandom(OpenGame[] pool)
        {
            if (randomReel == null || pool == null || pool.Length == 0) return;
            if (randomReel.Spinning) return;
            randomPick = null;
            if (randomInfo != null) randomInfo.text = "";
            int target = rand.Next(pool.Length);
            var names = pool.Select(o => (o.host_name ?? "Player").ToUpperInvariant()).ToArray();
            randomReel.Spin(names, target, () =>
            {
                var o = pool[target]; randomPick = o;
                Sfx.Play("ui_reward");
                if (randomInfo != null)
                    randomInfo.text = "LV " + Math.Max(1, o.host_level) + " · " + PvpName(o.game)
                        + (o.game == "hearts" ? " · " + o.seats_open + " seat" + (o.seats_open == 1 ? "" : "s") + " open" : "")
                        + " · waiting " + Ago(o.created).Replace(" ago", "");
            });
        }

        void RandomChallenge()
        {
            if (randomPick == null) { Toast("Still spinning..."); return; }
            var o = randomPick; CloseDialog(); JoinOpen(o);
        }

        async void LoadOpenForCard()
        {
            if (openLoading) return;
            openLoading = true;
            try
            {
                var l = await ServerLink.OpenGameList();
                openGames = l != null && l.games != null ? l.games : new OpenGame[0];
            }
            catch (Exception e) { Debug.Log("[pvp] open list: " + e.Message); openGames = new OpenGame[0]; }
            finally { openLoading = false; }
            if (CardOpen("RANDOM OPPONENT")) RandomOpponentCard();
        }

        // ---------- GAME ----------
        void HeadToHeadCard()
        {
            RectTransform body;
            PopCard("HEAD TO HEAD", "Take turns whenever you like", new[] { "CLOSE" }, new Action[] { CloseDialog }, new[] { Theme.Panel }, out body);
            var list = ScrollList(body);
            foreach (var k in TurnGames)
            {
                var key = k;
                ListRow(Row(list, 66), PvpNames[k].Substring(0, 1), PvpNames[k].ToUpperInvariant(), PvpBlurbs[k], pvpGame == k ? "PICKED" : "PICK",
                    pvpGame == k ? Theme.Pow : Theme.Friends, () => { CloseDialog(); PickPvpGame(key); });
            }
        }

        void PuzzleRaceCard()
        {
            RectTransform body;
            PopCard("PUZZLE RACE", "You both get the same puzzle. Fastest time wins; each hint adds 30 seconds.", new[] { "CLOSE" }, new Action[] { CloseDialog }, new[] { Theme.Panel }, out body);
            var list = ScrollList(body);
            foreach (var g in Daily.All)
            {
                if (!TypeNames.ContainsKey(g)) continue;
                if (Daily.WordGames.Contains(g) && !WordData.Loaded) continue;
                var key = "race:" + g;
                ListRow(Row(list, 66), "R", TypeNames[g].ToUpperInvariant(), TypeBlurbs.ContainsKey(g) ? TypeBlurbs[g] : "", pvpGame == key ? "PICKED" : "PICK",
                    pvpGame == key ? Theme.Pow : Theme.Friends, () => { CloseDialog(); PickPvpGame(key); });
            }
        }

        // ---------- record ----------
        bool pvpShowAllPlayed;

        /// <summary>Bottom of the PvP tab: games played and the share won, then every finished game, newest first.
        /// From the server's game lists, which hold each player's most recent games of each kind.</summary>
        void PvpRecord(RectTransform list, List<PvpEntry> entries)
        {
            if (lifeSummary != null) { LifetimeRecord(list); return; }
            if (ServerLink.Online) LoadLifetime(false);
            // Until the lifetime record arrives (or on a server without it): counted from the game lists.
            var done = entries.Where(e => e.Over).OrderByDescending(e => e.Updated).ToList();
            int played = done.Count, won = done.Count(e => e.Tag == "WON");
            Section(list, "YOUR RECORD");
            var box = K.Panel(Row(list, 70), Theme.Panel, 4, 3, .8f);
            string line = played == 0 ? "NO GAMES FINISHED YET" : "PLAYED " + played + " · WON " + won + " · " + Mathf.RoundToInt(100f * won / played) + "%";
            var t = K.Inked(K.Label(box, line, Theme.Display, 28, Theme.Yellow, TextAnchor.MiddleLeft, true), 2, Theme.Friends);
            K.Place(t.rectTransform, 0, .3f, 1, 1); t.rectTransform.offsetMin = new Vector2(12, 0); t.rectTransform.offsetMax = new Vector2(-12, -4);
            int lost = done.Count(e => e.Tag == "LOST"), other = played - won - lost;
            var s = K.Label(box, played == 0 ? "Finish a PvP game and it shows here" : "Lost " + lost + (other > 0 ? " · drawn or ended " + other : ""), Theme.Body, 15, Theme.Soft, TextAnchor.UpperLeft, true);
            K.Place(s.rectTransform, 0, 0, 1, .34f); s.rectTransform.offsetMin = new Vector2(12, 4); s.rectTransform.offsetMax = new Vector2(-12, 0);
            if (played == 0) return;
            Section(list, "GAMES PLAYED");
            const int First = 25;
            foreach (var e in pvpShowAllPlayed ? done : done.Take(First))
                ListRow(Row(list, 66), e.Badge, e.Title, e.Sub, e.Tag, e.Tag == "WON" ? Theme.Cards : Theme.Friends, e.Open);
            if (!pvpShowAllPlayed && played > First)
                K.TextButton(Row(list, 50), "Show all " + played, Theme.Panel, Theme.Ink, () => { pvpShowAllPlayed = true; Show(PvpScreen, "friends"); }, 18);
        }

        // ---------- lifetime record (server: record.lua, pvp_record) ----------
        PvpSummary lifeSummary;
        readonly List<PvpPlayed> lifeGames = new List<PvpPlayed>();
        string lifeCursor = "";
        bool lifeLoading; float lifeAt = -999;
        const int LifePage = 30;

        /// <summary>Loads the summary and the first page (more: the next page). Redraws the PvP tab if it's showing.</summary>
        async void LoadLifetime(bool more)
        {
            if (!ServerLink.Online || lifeLoading) return;
            if (!more && Time.realtimeSinceStartup - lifeAt < 30) return;
            if (more && string.IsNullOrEmpty(lifeCursor)) return;
            lifeLoading = true; lifeAt = Time.realtimeSinceStartup;
            string before = LifeSignature();
            try
            {
                var r = await ServerLink.PvpRecord(more ? lifeCursor : null, LifePage);
                if (r == null || r.summary == null) return;   // an older server without the record: keep the counted one
                lifeSummary = r.summary;
                if (!more) lifeGames.Clear();
                if (r.games != null) lifeGames.AddRange(r.games);
                lifeCursor = r.cursor ?? "";
            }
            catch (Exception e) { Debug.Log("[pvp] record: " + e.Message); }
            finally { lifeLoading = false; }
            if ((more || LifeSignature() != before) && currentScreen == (Action)PvpScreen && dialog == null && menu == null) Show(PvpScreen, "friends");
        }

        string LifeSignature() { return lifeSummary == null ? "" : lifeSummary.played + "/" + lifeGames.Count + "/" + (lifeGames.Count > 0 ? lifeGames[0].id : ""); }

        void LifetimeRecord(RectTransform list)
        {
            var s = lifeSummary;
            Section(list, "YOUR RECORD");
            var box = K.Panel(Row(list, 70), Theme.Panel, 4, 3, .8f);
            string line = s.played == 0 ? "NO GAMES FINISHED YET" : "PLAYED " + s.played + " · WON " + s.won + " · " + Mathf.RoundToInt(100f * s.won / s.played) + "%";
            var t = K.Inked(K.Label(box, line, Theme.Display, 28, Theme.Yellow, TextAnchor.MiddleLeft, true), 2, Theme.Friends);
            K.Place(t.rectTransform, 0, .3f, 1, 1); t.rectTransform.offsetMin = new Vector2(12, 0); t.rectTransform.offsetMax = new Vector2(-12, -4);
            string since = s.since > 0 ? " · since " + DateTimeOffset.FromUnixTimeMilliseconds(s.since).ToLocalTime().ToString("MMM d, yyyy") : "";
            var sub = K.Label(box, s.played == 0 ? "Finish a PvP game and it shows here" : "Lost " + s.lost + (s.drawn > 0 ? " · drawn " + s.drawn : "") + since, Theme.Body, 15, Theme.Soft, TextAnchor.UpperLeft, true);
            K.Place(sub.rectTransform, 0, 0, 1, .34f); sub.rectTransform.offsetMin = new Vector2(12, 4); sub.rectTransform.offsetMax = new Vector2(-12, 0);
            LoadLifetime(false);
            if (lifeGames.Count == 0) return;
            Section(list, "GAMES PLAYED");
            foreach (var x in lifeGames)
            {
                var g = x;
                bool race = g.kind == "race";
                string what = race ? "RACE · " + (TypeNames.ContainsKey(g.game ?? "") ? TypeNames[g.game] : g.game ?? "") : PvpName(g.kind);
                string title = (what + (g.kind == "hearts" ? " WITH " : " VS. ") + (g.opponent ?? "Player")).ToUpperInvariant();
                string result = g.result == "won" ? "Won" : g.result == "lost" ? "Lost" : "Draw";
                string how = string.IsNullOrEmpty(g.how) || g.how == "finished" ? "" : " · " + g.how;
                string tag = g.result == "won" ? "WON" : g.result == "lost" ? "LOST" : "DRAW";
                string badge = race ? "R" : g.kind == "hearts" ? "♥" : PvpName(g.kind).Substring(0, 1);
                string kind = race ? "race:" + g.game : g.kind;
                ListRow(Row(list, 66), badge, title, result + how + " · " + Ago(g.finished), tag, g.result == "won" ? Theme.Cards : Theme.Friends, () => OpenPvp(kind, g.id));
            }
            if (!string.IsNullOrEmpty(lifeCursor))
                K.TextButton(Row(list, 50), lifeLoading ? "Loading..." : "Show more", Theme.Panel, Theme.Ink, () => LoadLifetime(true), 18);
        }
    }
}
