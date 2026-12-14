// Think Fuel: Hearts with friends (server-run, see hearts.lua). Up to three friends; the computer fills empty seats.
// You sit at the bottom; the player you pass "left" to is on your left. Tap a card to play it; when passing,
// tap three cards and then PASS.
using System;
using System.Collections;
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
        HeartsGame heartsGame;
        HeartsSummary[] heartsGames;
        readonly List<int> heartsPick = new List<int>();
        readonly HashSet<string> heartsInvite = new HashSet<string>();
        int heartsTarget = 50;
        bool heartsBusy;

        static readonly int[] SuitToCard = { 3, 2, 0, 1 };   // server suits clubs, diamonds, spades, hearts -> Card suits
        static Card HeartsCard(int c) { int r = c % 13; return new Card { Rank = r == 12 ? 1 : r + 2, Suit = SuitToCard[c / 13] }; }
        static readonly string[] PassWords = { "LEFT", "RIGHT", "ACROSS", "" };

        int HeartsYourTurns() { return heartsGames == null ? 0 : heartsGames.Count(g => g.your_turn && !g.over); }

        async System.Threading.Tasks.Task LoadHeartsGames()
        {
            if (!ServerLink.Online) return;
            var l = await ServerLink.HeartsGames();
            if (l != null) heartsGames = l.games ?? new HeartsSummary[0];
        }

        // ---------- lobby ----------
        void HeartsLobby()
        {
            RectTransform body;
            Titled("Hearts", "Play with up to 3 friends · the computer fills empty seats · take your turn any time", Theme.Cards, out body);
            var list = ScrollList(body);
            if (!ServerLink.Online) { Note(list, "Hearts is played online. Connect to play.", 50); return; }
            K.TextButton(Row(list, 60), "New game", Theme.Cards, Theme.Ink, () => { heartsInvite.Clear(); Show(HeartsNew, "friends"); }, 22);
            if (heartsGames == null) { Note(list, "Loading your games...", 40); RefreshHeartsLobby(); return; }
            var active = heartsGames.Where(g => !g.over).OrderByDescending(g => g.your_turn).ToList();
            var done = heartsGames.Where(g => g.over).Take(5).ToList();
            if (active.Count + done.Count == 0) Note(list, "No games yet. Tap NEW GAME and pick your friends (or play with the computer).", 60);
            if (active.Count > 0) { Section(list, "GAMES"); foreach (var g in active) HeartsRow(list, g); }
            if (done.Count > 0) { Section(list, "FINISHED"); foreach (var g in done) HeartsRow(list, g); }
            RefreshHeartsLobby();
        }

        void HeartsRow(RectTransform list, HeartsSummary g)
        {
            var id = g.id;
            string with = string.Join(", ", (g.others ?? new string[0]).Select(n => n.Replace(" (computer)", "*")));
            string sub = g.over ? (g.won ? "You won" : "Game over") + " · " + g.score + " pts"
                : (g.your_turn ? "Your turn" : "Waiting") + " · hand " + (g.hand_no + 1) + " · you have " + g.score + " pts";
            ListRow(Row(list, 66), "♥", "WITH " + with.ToUpperInvariant(), sub, g.over ? (g.won ? "WON" : "DONE") : g.your_turn ? "PLAY" : "LOOK",
                g.your_turn ? Theme.Pow : Theme.Cards, () => OpenHearts(id));
        }

        async void RefreshHeartsLobby()
        {
            var before = heartsGames == null ? "" : JsonUtility.ToJson(new HeartsList { games = heartsGames });
            await LoadHeartsGames();
            if (currentScreen == (Action)HeartsLobby && heartsGames != null && JsonUtility.ToJson(new HeartsList { games = heartsGames }) != before)
                GoTab("friends");
        }

        void HeartsNew()
        {
            RectTransform body;
            Titled("New Hearts game", "Pick up to 3 friends. Empty seats go to the computer.", Theme.Cards, out body);
            var list = ScrollList(body);
            var friends = friendsInfo != null && friendsInfo.friends != null ? friendsInfo.friends : new Person[0];
            if (friends.Length == 0) Note(list, "No friends yet: you'll play with three computer players. Add friends in the Friends tab.", 60);
            foreach (var x in friends)
            {
                var p = x; bool on = heartsInvite.Contains(p.id);
                PersonRow(list, p.name, on ? "In the game" : "Tap to invite", on ? "IN" : "ADD", on ? Theme.Cards : Theme.Hex("3a3640"), () =>
                {
                    if (heartsInvite.Contains(p.id)) heartsInvite.Remove(p.id);
                    else if (heartsInvite.Count >= 3) { Toast("Three friends at most"); return; }
                    else heartsInvite.Add(p.id);
                    Show(HeartsNew, "friends");
                }, null, Color.clear, null);
            }
            var t = Row(list, 54);
            var l1 = K.Rect(t, "50"); K.Place(l1, 0, 0, .5f, 1); l1.offsetMax = new Vector2(-4, 0);
            K.TextButton(l1, "Short game: to 50", heartsTarget == 50 ? Theme.Cards : Theme.Panel, Theme.Ink, () => { heartsTarget = 50; Show(HeartsNew, "friends"); }, 17);
            var l2 = K.Rect(t, "100"); K.Place(l2, .5f, 0, 1, 1); l2.offsetMin = new Vector2(4, 0);
            K.TextButton(l2, "Full game: to 100", heartsTarget == 100 ? Theme.Cards : Theme.Panel, Theme.Ink, () => { heartsTarget = 100; Show(HeartsNew, "friends"); }, 17);
            int bots = 3 - heartsInvite.Count;
            K.TextButton(Row(list, 64), "Deal" + (bots > 0 ? " (" + bots + " computer" + (bots == 1 ? ")" : "s)") : ""), Theme.Pow, Theme.Ink, CreateHearts, 22);
            if (friendsInfo == null) { var _ = LoadFriends(true); }
        }

        async void CreateHearts()
        {
            if (heartsBusy) return;
            heartsBusy = true;
            try
            {
                var g = await ServerLink.HeartsCreate(heartsInvite.ToArray(), heartsTarget);
                if (g == null) { Toast(ServerLink.LastError ?? "Couldn't start the game"); return; }
                heartsGames = null;
                ShowHearts(g);
            }
            finally { heartsBusy = false; }
        }

        // ---------- the table ----------
        async void OpenHearts(string id)
        {
            var g = await ServerLink.HeartsGet(id);
            if (g == null) { Toast(ServerLink.LastError ?? "Couldn't open the game"); return; }
            ShowHearts(g);
        }

        void ShowHearts(HeartsGame g)
        {
            bool newGame = heartsGame == null || heartsGame.id != g.id;
            heartsGame = g; if (newGame) heartsPick.Clear();
            Show(HeartsTable, "friends");
            if (newGame) StartCoroutine(HeartsPoll(g.id));
        }

        IEnumerator HeartsPoll(string id)
        {
            while (true)
            {
                yield return new WaitForSecondsRealtime(4);
                if (heartsGame == null || heartsGame.id != id || currentScreen != (Action)HeartsTable) yield break;
                if (heartsBusy || heartsGame.your_turn || heartsGame.phase == "over" || dialog != null) continue;
                RefreshHearts(id);
            }
        }

        async void RefreshHearts(string id)
        {
            var g = await ServerLink.HeartsGet(id);
            if (g == null || heartsGame == null || heartsGame.id != id) return;
            bool changed = JsonUtility.ToJson(g) != JsonUtility.ToJson(heartsGame);
            heartsGame = g;
            if (changed && currentScreen == (Action)HeartsTable) Show(HeartsTable, "friends");
        }

        /// <summary>An open game still filling with random players.</summary>
        void HeartsWaiting(HeartsGame g)
        {
            RectTransform body;
            Titled("Hearts", "Open game · players join from the PvP list", Theme.Cards, out body);
            var list = ScrollList(body);
            K.TextButton(Row(list, 50), "‹ Back", Theme.Panel, Theme.Ink, () => { heartsGame = null; GoTab("friends"); }, 18);
            Section(list, "AT THE TABLE");
            foreach (var seat in g.seats)
                PersonRow(list, seat.open ? "Open seat" : seat.name, seat.you ? "You" : seat.open ? "Waiting for someone to join" : "Joined", null, Color.clear, null, null, Color.clear, null);
            var left = DateTimeOffset.FromUnixTimeMilliseconds(g.open_until) - DateTimeOffset.UtcNow;
            string when = left.TotalMinutes <= 1 ? "any minute" : left.TotalHours >= 1 ? "in about " + Math.Ceiling(left.TotalHours) + " h" : "in " + Math.Ceiling(left.TotalMinutes) + " min";
            Note(list, "The cards are dealt when the table is full, or " + when + " with the computer in any empty seats.", 60);
            if (g.host)
                K.TextButton(Row(list, 60), "Start now (computer fills " + g.open_seats + ")", Theme.Pow, Theme.Ink, async () =>
                {
                    var ng = await ServerLink.HeartsStart(g.id);
                    if (ng == null) { Toast(ServerLink.LastError ?? "Couldn't start"); return; }
                    heartsGames = null; ShowHearts(ng);
                }, 20);
        }

        int Rel(int seat) { return ((seat - heartsGame.you) % 4 + 4) % 4; }   // 0 you, 1 left, 2 across, 3 right

        void HeartsTable()
        {
            var g = heartsGame; if (g == null) { GoTab("friends"); return; }
            if (g.phase == "waiting") { HeartsWaiting(g); return; }
            var area = K.Rect(content, "Hearts"); K.Place(area, 0, 0, 1, 1, 12);
            var head = K.Strip(K.Rect(area, "Head"), true, 52);
            var back = K.Rect(head, "Back"); back.anchorMin = new Vector2(0, 0); back.anchorMax = new Vector2(0, 1); back.pivot = new Vector2(0, .5f); back.sizeDelta = new Vector2(48, -4);
            K.TextButton(back, "‹", Theme.News, Theme.Hex("141414"), () => { heartsGame = null; heartsGames = null; GoTab("friends"); }, 30);
            var t = K.Inked(K.Label(head, "HEARTS", Theme.Display, 32, Theme.Ink, TextAnchor.MiddleLeft, true), 3, Theme.Cards);
            t.rectTransform.offsetMin = new Vector2(60, 0); t.rectTransform.offsetMax = new Vector2(-120, 0);
            var hand = K.Label(head, "HAND " + (g.hand_no + 1) + " · TO " + g.target, Theme.Display, 16, Theme.Soft, TextAnchor.MiddleRight, true);
            hand.rectTransform.offsetMax = new Vector2(-4, 0);

            var status = K.Label(K.Strip(K.Rect(area, "Status"), false, 24, 62), HeartsStatus(g), Theme.Display, 18, g.your_turn ? Theme.Yellow : Theme.Soft, TextAnchor.MiddleCenter, true);
            var bar = K.Strip(K.Rect(area, "Bar"), false, 52, 4);
            var boardArea = K.Rect(area, "BoardArea"); boardArea.offsetMax = new Vector2(0, -58); boardArea.offsetMin = new Vector2(0, 92);
            var frame = K.Rect(boardArea, "Frame");
            var fit = frame.gameObject.AddComponent<AspectRatioFitter>(); fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent; fit.aspectRatio = .74f;
            board = frame;
            K.Img(frame, "Felt", FeltColour).raycastTarget = false;

            // Seats: names, scores, cards left.
            for (int s = 0; s < 4; s++)
            {
                var seat = g.seats[s]; int r = Rel(s);
                if (r == 0) continue;
                float x0 = r == 1 ? 0 : r == 3 ? .72f : .3f, x1 = x0 + (r == 2 ? .4f : .28f);
                float y0 = r == 2 ? .01f : .3f;
                bool turn = g.phase == "play" ? g.turn == s : g.phase == "pass" && !seat.passed;
                var plate = Fill("Seat" + s, x0 + .01f, y0, x1 - .01f, y0 + .1f, turn ? Theme.Hex("6b5a12") : new Color(0, 0, 0, .45f));
                var nm = K.Label(plate.transform, seat.name.Replace(" (computer)", "").ToUpperInvariant() + (seat.bot ? " · CPU" : ""), Theme.Display, 16, Theme.Ink, TextAnchor.UpperCenter, true);
                K.Place(nm.rectTransform, 0, .45f, 1, 1, 2); nm.raycastTarget = false;
                var sc = K.Label(plate.transform, seat.score + " PTS" + (seat.taken > 0 ? " (+" + seat.taken + ")" : "") + " · " + seat.cards + " CARDS", Theme.Body, 13, Theme.Soft, TextAnchor.LowerCenter, true);
                K.Place(sc.rectTransform, 0, 0, 1, .5f, 2); sc.raycastTarget = false;
            }

            // The trick in the middle (or the last trick, faded, between tricks).
            float tw = .15f, th = tw * 1.4f * .74f;
            Vector2[] spot = { new Vector2(.425f, .5f), new Vector2(.27f, .37f), new Vector2(.425f, .23f), new Vector2(.58f, .37f) };
            var plays = g.trick != null && g.trick.Length > 0 ? g.trick : null;
            bool showingLast = plays == null && g.last_trick != null && g.last_trick.cards != null && g.last_trick.cards.Length == 4 && g.phase == "play";
            if (showingLast) plays = g.last_trick.cards;
            if (plays != null)
                foreach (var pl in plays)
                {
                    var p = spot[Rel(pl.seat)];
                    var c = CardAt(HeartsCard(pl.card), p.x, p.y, tw, th, false, null);
                    if (showingLast) { var cg = c.gameObject.AddComponent<CanvasGroup>(); cg.alpha = .45f; }
                }
            if (showingLast)
            {
                var who = Rel(g.last_trick.winner) == 0 ? "You" : g.seats[g.last_trick.winner].name.Replace(" (computer)", "");
                var lt = K.Label(Box("LastTrick", .2f, .655f, .8f, .7f).transform, who + " took the last trick", Theme.Body, 14, Theme.Soft, TextAnchor.MiddleCenter, true);
                lt.raycastTarget = false;
            }

            // Your hand along the bottom.
            var mine = g.hand ?? new int[0];
            var legal = new HashSet<int>(g.legal ?? new int[0]);
            float hw = .15f, hh = hw * 1.4f * .74f, step = mine.Length > 1 ? Mathf.Min(hw * .9f, (1 - hw) / (mine.Length - 1)) : 0;
            float hx0 = (1 - (hw + step * Math.Max(0, mine.Length - 1))) / 2, hy = .99f - hh - .05f;
            var received = new HashSet<int>(g.received ?? new int[0]);
            for (int i = 0; i < mine.Length; i++)
            {
                int card = mine[i];
                bool picked = heartsPick.Contains(card);
                bool playable = g.phase == "play" && g.your_turn && legal.Contains(card);
                float y = hy - (picked ? .05f : playable ? .02f : 0);
                var rt = CardAt(HeartsCard(card), hx0 + i * step, y, hw, hh, playable || picked, () => TapHeartsCard(card));
                if (g.phase == "play" && g.your_turn && !playable) { var cg = rt.gameObject.AddComponent<CanvasGroup>(); cg.alpha = .55f; }
                if (received.Contains(card) && g.hand_no >= 0 && g.phase == "play" && mine.Length == 13) { var mark = Fill("New" + i, hx0 + i * step, y - .012f, hx0 + i * step + hw * .5f, y, Theme.Yellow); }
            }

            // Buttons.
            K.Clear(bar);
            if (g.phase == "pass" && g.your_turn)
            {
                var pb = K.Rect(bar, "Pass"); K.Place(pb, 0, 0, .64f, 1); pb.offsetMax = new Vector2(-4, 0);
                K.TextButton(pb, heartsPick.Count == 3 ? "Pass " + PassWords[g.pass_dir].ToLowerInvariant() : "Pick " + (3 - heartsPick.Count) + " more", heartsPick.Count == 3 ? Theme.Pow : Theme.Panel, Theme.Ink, SendHeartsPass, 20);
                var lb = K.Rect(bar, "Leave"); K.Place(lb, .64f, 0, 1, 1); lb.offsetMin = new Vector2(4, 0);
                K.TextButton(lb, "Leave", Theme.Panel, Theme.Ink, LeaveHearts, 17);
            }
            else if (g.phase == "over")
            {
                K.TextButton(bar, "Back to games", Theme.Cards, Theme.Ink, () => { heartsGame = null; heartsGames = null; GoTab("friends"); }, 20);
            }
            else
            {
                var sb = K.Rect(bar, "Scores"); K.Place(sb, 0, 0, .64f, 1); sb.offsetMax = new Vector2(-4, 0);
                K.TextButton(sb, "Scores", Theme.News, Theme.Hex("141414"), HeartsScores, 18);
                var lb = K.Rect(bar, "Leave"); K.Place(lb, .64f, 0, 1, 1); lb.offsetMin = new Vector2(4, 0);
                K.TextButton(lb, "Leave", Theme.Panel, Theme.Ink, LeaveHearts, 17);
            }
            if (g.phase == "over" && !heartsShownOver.Contains(g.id)) { heartsShownOver.Add(g.id); StartCoroutine(HeartsOver(g)); }
        }

        readonly HashSet<string> heartsShownOver = new HashSet<string>();

        IEnumerator HeartsOver(HeartsGame g)
        {
            yield return new WaitForSecondsRealtime(.4f);
            bool won = g.winners != null && g.winners.Contains(g.you);
            if (won) { AddFuel(FuelFriendWin); Burst("YOU WIN!", null); }
            HeartsScores();
        }

        string HeartsStatus(HeartsGame g)
        {
            if (g.phase == "over")
            {
                bool won = g.winners != null && g.winners.Contains(g.you);
                return won ? "You win with the lowest score!" : "Game over: " + string.Join(" & ", g.winners.Select(w => g.seats[w].name.Replace(" (computer)", ""))) + " won";
            }
            if (g.phase == "pass")
            {
                if (!g.your_turn) return "Waiting for the others to pass...";
                return "Pass 3 cards " + PassWords[g.pass_dir].ToLowerInvariant() + " · tap three, then PASS";
            }
            if (g.your_turn) return g.trick == null || g.trick.Length == 0 ? "Your lead" + (g.hearts_broken ? "" : " (hearts aren't broken yet)") : "Your turn: follow suit if you can";
            return "Waiting for " + g.seats[g.turn].name.Replace(" (computer)", "") + "...";
        }

        void TapHeartsCard(int card)
        {
            var g = heartsGame; if (g == null || heartsBusy) return;
            if (g.phase == "pass")
            {
                if (!g.your_turn) { Toast("Waiting for the others to pass"); return; }
                if (heartsPick.Contains(card)) heartsPick.Remove(card);
                else if (heartsPick.Count < 3) heartsPick.Add(card);
                Show(HeartsTable, "friends");
                return;
            }
            if (g.phase != "play") return;
            if (!g.your_turn) { Toast("Not your turn yet"); return; }
            if (g.legal == null || !g.legal.Contains(card))
            {
                Sfx.Play("ui_error");
                Toast(g.tricks_first() ? "The 2 of clubs leads the first trick" : g.trick != null && g.trick.Length > 0 ? "Follow suit if you can" : "Hearts can't be led until one has been played");
                return;
            }
            PlayHeartsCard(card);
        }

        async void PlayHeartsCard(int card)
        {
            Sfx.Play("card_move");
            heartsBusy = true;
            try
            {
                var g = await ServerLink.HeartsPlayCard(heartsGame.id, card);
                if (g == null) { Toast(ServerLink.LastError ?? "Couldn't play that"); return; }
                heartsGame = g;
                if (currentScreen == (Action)HeartsTable) Show(HeartsTable, "friends");
            }
            finally { heartsBusy = false; }
        }

        async void SendHeartsPass()
        {
            if (heartsPick.Count != 3) { Toast("Pick three cards to pass"); return; }
            heartsBusy = true;
            try
            {
                var g = await ServerLink.HeartsPass(heartsGame.id, heartsPick.ToArray());
                if (g == null) { Toast(ServerLink.LastError ?? "Couldn't pass"); return; }
                heartsPick.Clear(); heartsGame = g;
                Show(HeartsTable, "friends");
            }
            finally { heartsBusy = false; }
        }

        void HeartsScores()
        {
            var g = heartsGame; if (g == null) return;
            string text = string.Join("\n", Enumerable.Range(0, 4).OrderBy(s => g.seats[s].score).Select(s =>
                (s == g.you ? "You" : g.seats[s].name.Replace(" (computer)", "")) + ": " + g.seats[s].score + (g.seats[s].taken > 0 ? "  (+" + g.seats[s].taken + " this hand)" : "")));
            Dialog(g.phase == "over" ? "FINAL SCORES" : "SCORES · TO " + g.target, text, new[] { "OK" }, new Action[] { CloseDialog }, new[] { Theme.Cards });
        }

        void LeaveHearts()
        {
            Dialog("LEAVE THIS GAME?", "The computer takes your seat and the others keep playing. You can't come back to this game.",
                new[] { "LEAVE", "STAY" }, new Action[] { () => { CloseDialog(); DoLeaveHearts(); }, CloseDialog }, new[] { Theme.Pow, Theme.Panel });
        }

        async void DoLeaveHearts()
        {
            var r = await ServerLink.HeartsLeave(heartsGame.id);
            if (r == null) { Toast(ServerLink.LastError ?? "Couldn't leave"); return; }
            heartsGame = null; heartsGames = null;
            GoTab("friends");
        }
    }

    static class HeartsExtensions
    {
        /// <summary>True while the first trick of a hand hasn't been led yet (all 13 cards still in hand).</summary>
        public static bool tricks_first(this HeartsGame g) { return g.hand != null && g.hand.Length == 13 && (g.trick == null || g.trick.Length == 0); }
    }
}
