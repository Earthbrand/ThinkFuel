// Think Fuel: online play. Friend games, invite codes, online Four Down and the real weekly league.
// Everything here falls back to the offline screens when the server can't be reached.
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
        List<OnlineGame> onlineGames = new List<OnlineGame>();
        League league;
        OnlineGame onlineGame;      // the online Four Down game on screen, if any
        bool refreshing; float lastRefresh = -100;

        /// <summary>Signs in quietly in the background; the game works offline until it succeeds.</summary>
        async void ConnectServer()
        {
            bool ok = await ServerLink.Connect(PlayerName());
            if (ok && await CheckForUpdate()) return;   // too old: only the UPDATE NEEDED dialog
            StartAds();
            if (ok) { await CheckName(); var __ = ServerLink.SetLevel(P.Level); await SyncPacks(); await RefreshOnline(); await CheckInbox(); RefreshHolidays(); }
            else if (ServerLink.LastError != null && ServerLink.LastError.ToLowerInvariant().Contains("banned")) Suspended();
        }

        string PlayerName() { return string.IsNullOrEmpty(P.PlayerName) ? null : P.PlayerName; }

        /// <summary>Reloads friend games and the league, then redraws the current list screen.</summary>
        async System.Threading.Tasks.Task RefreshOnline()
        {
            if (!ServerLink.Online || refreshing || Time.time - lastRefresh < 10) return;
            refreshing = true; lastRefresh = Time.time;
            try
            {
                var list = await ServerLink.ListGames();
                if (list != null && list.games != null) onlineGames = list.games.ToList();
                var lg = await ServerLink.WeeklyLeague();
                if (lg != null) league = lg;
                await LoadHeartsGames();
                var fr = await ServerLink.Friends();
                if (fr != null) { friendsInfo = fr; friendsAt = Time.time; }
            }
            finally { refreshing = false; }
            // Redraw only screens that show this data, and never in the middle of a game.
            if (playing == null && golf == null && four == null && menu == null &&
                (currentScreen == (Action)Home || currentScreen == (Action)FriendsList || currentScreen == (Action)DailyList))
                Show(currentScreen, currentTab);
        }

        void OnApplicationFocus(bool focused)
        {
            if (focused && header != null) { var was = holidayDrawn; HolidayTheme.Recheck(); if (HolidayTheme.Current != was) BuildHeader(); }   // a theme started or ended
            if (focused && mustUpdate != null && dialog == null) ShowMustUpdate();   // they came back without updating
            if (focused && ServerLink.Online) { var _ = RefreshOnline(); }
            if (focused && ServerLink.Online && currentScreen == (Action)Home) RefreshActiveGames(true);   // ACTIVE GAMES count (ActiveGames.cs)
        }

        int OnlineYourTurnCount() { return onlineGames.Count(g => !g.Over && g.your_turn); }
        OnlineGame FirstYourTurn() { return onlineGames.FirstOrDefault(g => !g.Over && g.your_turn); }

        static string Ago(long ms)
        {
            var span = DateTimeOffset.UtcNow - DateTimeOffset.FromUnixTimeMilliseconds(ms);
            if (span.TotalMinutes < 1) return "just now";
            if (span.TotalHours < 1) return (int)span.TotalMinutes + " min ago";
            if (span.TotalDays < 1) return (int)span.TotalHours + " h ago";
            return (int)span.TotalDays + " d ago";
        }

        async void MakeInvite()
        {
            var inv = await ServerLink.CreateInvite();
            if (inv == null) { Toast(ServerLink.LastError ?? "Couldn't make an invite"); return; }
            GUIUtility.systemCopyBuffer = "Play me in Think Fuel! Open the app, tap your picture (top right) > Friends > Add, and enter code " + inv.code + " (good for 14 days).";
            ShowCode(inv.code);
        }

        void ShowCode(string code)
        {
            var shade = Shade("Code", .8f);
            var box = K.Rect(shade, "Box"); box.anchorMin = box.anchorMax = new Vector2(.5f, .5f); box.sizeDelta = new Vector2(320, 280);
            var inner = K.Panel(box, Theme.Panel, 8, 3, .7f);
            box.Find("Shadow").GetComponent<Image>().color = Theme.Friends;
            var t = K.Label(inner, "YOUR INVITE CODE", Theme.Display, 22, Theme.Soft, TextAnchor.MiddleCenter); K.Place(t.rectTransform, 0, .78f, 1, .95f);
            var c = K.Inked(K.Label(inner, code, Theme.Display, 52, Theme.Yellow, TextAnchor.MiddleCenter, true), 4, Theme.Friends); K.Place(c.rectTransform, .05f, .48f, .95f, .78f);
            var n = K.Label(inner, "Copied with a message. Paste it into a text to your friend.", Theme.Body, 17, Theme.Ink, TextAnchor.MiddleCenter, true);
            K.Place(n.rectTransform, .08f, .28f, .92f, .48f);
            var ok = K.Rect(inner, "Ok"); K.Place(ok, .2f, .06f, .8f, .24f);
            K.TextButton(ok, "Got it", Theme.Friends, Theme.Ink, () => Destroy(shade.gameObject));
        }

        async void AcceptInvite(string code)
        {
            if (string.IsNullOrEmpty(code) || code.Trim().Length != 8) { Toast("Codes are 8 letters and numbers"); return; }
            var res = await ServerLink.AcceptInvite(code);
            if (res == null) { Toast(ServerLink.LastError ?? "That code didn't work"); return; }
            var _ = RefreshOnline();
            if (res.game != null && !string.IsNullOrEmpty(res.game.id)) { Toast("You and " + res.friend_name + " are now friends. Your move!"); OpenOnlineFour(res.game); }
            else { Toast("You and " + res.friend_name + " are now friends"); Show(FriendsList, ""); }
        }

        // ---------- Online Four Down ----------
        void OpenOnlineFour(OnlineGame g)
        {
            Show(() =>
            {
                onlineGame = g; four = FromOnline(g); lastDrop = g.last;
                string name = g.open ? "ANYONE" : string.IsNullOrEmpty(g.opponent_name) ? "FRIEND" : g.opponent_name.ToUpperInvariant();
                var area = K.Rect(content, "Four"); K.Place(area, 0, 0, 1, 1, 12);
                var head = K.Strip(K.Rect(area, "Head"), true, 52);
                var back = K.Rect(head, "Back"); back.anchorMin = new Vector2(0, 0); back.anchorMax = new Vector2(0, 1); back.pivot = new Vector2(0, .5f); back.sizeDelta = new Vector2(48, -4);
                K.TextButton(back, "‹", Theme.News, Theme.Hex("141414"), () => GoTab("friends"), 30);
                var title = K.Inked(K.Label(head, "FOUR DOWN VS. " + name, Theme.Display, 30, Theme.Ink, TextAnchor.MiddleLeft, true), 3, Theme.Friends);
                title.rectTransform.offsetMin = new Vector2(60, 0);
                K.Label(K.Strip(K.Rect(area, "Rules"), true, 44, 56), g.open ? "You're orange. Make your first move; the game is listed for anyone to join, and they'll play yellow." : "You're orange, " + (g.opponent_name ?? "your friend") + " is yellow. Take your turn any time; they get a notification.", Theme.Body, 17, Theme.Soft, TextAnchor.UpperLeft, true);
                fourStatus = K.Inked(K.Label(K.Strip(K.Rect(area, "Status"), true, 40, 104), "", Theme.Display, 26, Theme.Ink, TextAnchor.MiddleCenter, true), 3, Theme.Pow);
                var boardArea = K.Rect(area, "BoardArea"); boardArea.offsetMin = new Vector2(0, 70); boardArea.offsetMax = new Vector2(0, -150);
                var frame = K.Rect(boardArea, "Frame");
                var fit = frame.gameObject.AddComponent<AspectRatioFitter>(); fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent; fit.aspectRatio = 7f / 6f;
                var inner = K.Panel(frame, Theme.Hex("6e1e42"), 7, 3, .45f);
                frame.Find("Shadow").GetComponent<Image>().color = Theme.Friends;
                board = K.Rect(inner, "Board"); K.Place(board, 0, 0, 1, 1, 6);
                var buttons = K.Strip(K.Rect(area, "Buttons"), false, 56, 4);
                var rf = K.Rect(buttons, "Refresh"); K.Place(rf, 0, 0, .5f, 1); rf.offsetMax = new Vector2(-6, 0);
                K.TextButton(rf, "Refresh", Theme.News, Theme.Hex("141414"), () => PollOnline(true));
                var rs = K.Rect(buttons, "Resign"); K.Place(rs, .5f, 0, 1, 1); rs.offsetMin = new Vector2(6, 0);
                K.TextButton(rs, g.Over ? "Rematch" : "Resign", Theme.Friends, Theme.Ink, () => { if (onlineGame.Over) Rematch(); else ConfirmResign(); });
                DrawFour();
                StartCoroutine(PollWhileOpen(g.id));
            }, "friends");
        }

        static FourDown FromOnline(OnlineGame g)
        {
            var f = new FourDown();
            for (int i = 0; i < f.Board.Length && g.board != null && i < g.board.Length; i++)
                f.Board[i] = g.board[i] == 0 ? 0 : (g.board[i] == g.you ? 1 : 2);   // you are always orange
            f.Turn = g.your_turn ? 1 : 2;
            f.Winner = g.winner == 0 ? 0 : g.winner == 3 ? 3 : (g.winner == g.you ? 1 : 2);
            return f;
        }

        void ApplyOnline(OnlineGame g, bool celebrate)
        {
            bool wasOver = onlineGame != null && onlineGame.Over;
            onlineGame = g; four = FromOnline(g); lastDrop = g.last;
            int k = onlineGames.FindIndex(x => x.id == g.id); if (k >= 0) onlineGames[k] = g; else onlineGames.Insert(0, g);
            DrawFour();
            if (g.Over && !wasOver && celebrate)
            {
                if (g.you_won) { AddFuel(FuelFriendWin); Burst("POW!", () => Interstitial(null)); } else Interstitial(null);
            }
        }

        IEnumerator PollWhileOpen(string id)
        {
            while (onlineGame != null && onlineGame.id == id)
            {
                yield return new WaitForSeconds(8);
                if (onlineGame != null && onlineGame.id == id && !onlineGame.your_turn && !onlineGame.Over) PollOnline(false);
            }
        }

        async void PollOnline(bool manual)
        {
            if (onlineGame == null) return;
            var id = onlineGame.id;
            var g = await ServerLink.GetGame(id);
            if (g == null) { if (manual) Toast(ServerLink.LastError ?? "Couldn't refresh"); return; }
            if (onlineGame != null && onlineGame.id == id) ApplyOnline(g, true);
        }

        async void OnlineTap(int col)
        {
            var g = onlineGame;
            if (g == null || g.Over) return;
            if (!g.your_turn) { Toast("Waiting on " + (g.opponent_name ?? "your friend")); return; }
            if (four.Board[col] != 0) return;
            // Show the move straight away, then confirm it with the server.
            lastDrop = four.Move(col); four.Turn = 2; Sfx.Play("piece_place"); DrawFour();
            var res = await ServerLink.Move(g.id, col);
            if (onlineGame == null || onlineGame.id != g.id) return;
            if (res == null) { Toast(ServerLink.LastError ?? "Move didn't go through"); ApplyOnline(g, false); return; }
            ApplyOnline(res, true);
        }

        void ConfirmResign()
        {
            var shade = Shade("Resign", .75f);
            var box = K.Rect(shade, "Box"); box.anchorMin = box.anchorMax = new Vector2(.5f, .5f); box.sizeDelta = new Vector2(300, 190);
            var inner = K.Panel(box, Theme.Panel, 8, 3, .7f);
            var t = K.Label(inner, "RESIGN THIS GAME?", Theme.Display, 26, Theme.Ink, TextAnchor.MiddleCenter); K.Place(t.rectTransform, 0, .6f, 1, .9f);
            var no = K.Rect(inner, "No"); K.Place(no, .06f, .12f, .48f, .42f);
            K.TextButton(no, "Keep playing", Theme.News, Theme.Hex("141414"), () => Destroy(shade.gameObject), 18);
            var yes = K.Rect(inner, "Yes"); K.Place(yes, .52f, .12f, .94f, .42f);
            K.TextButton(yes, "Resign", Theme.Pow, Theme.Ink, async () =>
            {
                Destroy(shade.gameObject);
                var res = await ServerLink.Resign(onlineGame.id);
                if (res == null) Toast(ServerLink.LastError ?? "Couldn't resign"); else ApplyOnline(res, true);
            }, 18);
        }

        async void Rematch()
        {
            var res = await ServerLink.Challenge(onlineGame.opponent_id);
            if (res == null) { Toast(ServerLink.LastError ?? "Couldn't start a rematch"); return; }
            Toast("Rematch started. Your move!");
            OpenOnlineFour(res);
        }

        // ---------- daily scores ----------
        /// <summary>Sends a pack solve; the server decides the points and adds them to the leaderboards.</summary>
        async void SubmitPack(string game, int pack, int index, int seconds)
        {
            if (!ServerLink.Online) { Toast("Offline: your points will count when you're back online"); return; }
            var r = await ServerLink.SubmitPack(game, pack, index, seconds);
            if (r == null || r.points <= 0) return;
            homeBoardAt = -999;   // refresh the home leaderboard next time it shows
            Toast("+" + r.points + " points" + (r.star ? " · beat par!" : "") + (r.pack_complete ? " · PACK COMPLETE +" + Packs.PackBonus : ""));
        }

        /// <summary>Merges pack progress kept on the server (another phone, a reinstall) into this phone's,
        /// and sends solves made offline.</summary>
        async System.Threading.Tasks.Task SyncPacks()
        {
            var r = await ServerLink.LoadPackProgress();
            if (r == null || r.solved == null) return;
            var onServer = new System.Collections.Generic.HashSet<string>();
            foreach (var line in r.solved)
            {
                PackSolve ps; if (!PackSolve.TryParse(line, out ps)) continue;
                onServer.Add(Packs.Key(ps.Game, ps.Pack, ps.Index));
                P.RecordPack(ps.Game, ps.Pack, ps.Index, ps.Seconds);
            }
            Save();
            foreach (var line in P.PackSolved.ToArray())
            {
                PackSolve ps; if (!PackSolve.TryParse(line, out ps)) continue;
                if (!onServer.Contains(Packs.Key(ps.Game, ps.Pack, ps.Index))) await ServerLink.SubmitPack(ps.Game, ps.Pack, ps.Index, ps.Seconds);
            }
        }

        async void SubmitDaily(int index, int seconds, int turns = 0)
        {
            if (!ServerLink.Online) return;
            var r = await ServerLink.SubmitDaily(DateTime.Today, index, seconds, turns);
            if (r != null && !r.already) { var lg = await ServerLink.WeeklyLeague(); if (lg != null) league = lg; }
        }
    }
}
