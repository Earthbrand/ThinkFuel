// Think Fuel: the Friends tab. Three views:
//   FRIENDS  friend games, then every friend (CHAT and PLAY), then practice against the computer.
//   PENDING  requests to you (accept/decline), your requests, invite codes nobody has used yet, blocked players.
//   ADD      your friend code, find a player by name / friend code / invite code, invite someone new.
// Someone is only a friend once a request or invite is accepted. Declining removes it from both sides.
using System;
using System.Collections.Generic;
using System.Linq;
using ThinkFuel.Online;
using UnityEngine;
using UnityEngine.UI;

namespace ThinkFuel.UI
{
    public partial class App
    {
        FriendsInfo friendsInfo;
        string friendsTab = "friends";
        bool friendsLoading; float friendsAt = -100;
        Person[] findResults; string findNote, findQuery = "";

        int UnreadTotal() { return friendsInfo == null || friendsInfo.friends == null ? 0 : friendsInfo.friends.Sum(f => f.unread); }
        int IncomingCount() { return friendsInfo == null || friendsInfo.incoming == null ? 0 : friendsInfo.incoming.Length; }

        /// <summary>Reloads the friends lists; redraws the Friends tab (or home) if something changed.</summary>
        async System.Threading.Tasks.Task LoadFriends(bool force)
        {
            if (!ServerLink.Online || friendsLoading) return;
            if (!force && Time.time - friendsAt < 8) return;
            friendsLoading = true; friendsAt = Time.time;
            bool changed = false;
            try
            {
                var f = await ServerLink.Friends();
                if (f != null)
                {
                    changed = friendsInfo == null || JsonUtility.ToJson(f) != JsonUtility.ToJson(friendsInfo);
                    friendsInfo = f;
                }
            }
            finally { friendsLoading = false; }
            if (changed && dialog == null && menu == null && playing == null && golf == null && four == null &&
                (currentScreen == (Action)FriendsList || currentScreen == (Action)Home))
                Show(currentScreen, currentTab);
        }

        void FriendsList()
        {
            RectTransform body;
            Titled("Friends", "Play, chat and keep score with your friends", Theme.Friends, out body);
            if (!ServerLink.Online)
            {
                var off = ScrollList(body);
                var st = Row(off, 34);
                K.Label(st, "OFFLINE: " + (ServerLink.LastError ?? "connecting...").ToUpperInvariant(), Theme.Display, 16, Theme.Soft);
                K.TextButton(Row(off, 54), "Try connecting again", Theme.News, Theme.Hex("141414"), () => { Toast("Connecting..."); ConnectServer(); });
                ListRow(Row(off, 66), "C", "PRACTICE VS. COMPUTER", "Four Down · record " + P.SarahWins + "–" + P.SarahLosses, "PLAY", Theme.Friends, StartFourDown);
                return;
            }

            // FRIENDS | PENDING | ADD
            var tabs = K.Rect(body, "Tabs"); K.Strip(tabs, true, 44);
            int nFriends = friendsInfo != null && friendsInfo.friends != null ? friendsInfo.friends.Length : 0;
            int nIncoming = IncomingCount();
            string[] keys = { "friends", "pending", "add" };
            string[] labels = { "FRIENDS" + (nFriends > 0 ? " (" + nFriends + ")" : ""), "PENDING" + (nIncoming > 0 ? " (" + nIncoming + ")" : ""), "ADD" };
            for (int i = 0; i < 3; i++)
            {
                string key = keys[i];
                var cell = K.Rect(tabs, key); K.Place(cell, i / 3f, 0, (i + 1) / 3f, 1);
                cell.offsetMin = new Vector2(i == 0 ? 0 : 4, 0); cell.offsetMax = new Vector2(i == 2 ? 0 : -4, 0);
                Color fill = friendsTab == key ? Theme.Friends : (key == "pending" && nIncoming > 0 ? Color.Lerp(Theme.Friends, Theme.Panel, .55f) : Theme.Panel);
                K.TextButton(cell, labels[i], fill, Theme.Ink, () => { friendsTab = key; findResults = null; findNote = null; Show(FriendsList, "friends"); }, 18);
            }
            var area = K.Rect(body, "Area"); area.offsetMax = new Vector2(0, -52);
            var list = ScrollList(area);

            if (friendsInfo == null)
            {
                K.Label(Row(list, 40), "Loading your friends...", Theme.Body, 18, Theme.Soft);
            }
            else if (friendsTab == "pending") PendingView(list);
            else if (friendsTab == "add") AddView(list);
            else FriendsView(list);
            var _ = LoadFriends(false);
        }

        void Section(RectTransform list, string text)
        {
            var t = K.Inked(K.Label(Row(list, 30), text, Theme.Display, 18, Theme.Gold, TextAnchor.LowerLeft, true), 2, null, false);
            t.rectTransform.offsetMin = new Vector2(4, 0);
        }

        void Note(RectTransform list, string text, float h = 40)
        {
            var t = K.Label(Row(list, h), text, Theme.Body, 17, Theme.Soft, TextAnchor.MiddleLeft, true);
            t.rectTransform.offsetMin = new Vector2(4, 0);
        }

        /// <summary>A player row with up to two buttons on the right.</summary>
        void PersonRow(RectTransform list, string title, string sub, string b1, Color c1, Action a1, string b2, Color c2, Action a2, Action onTap = null)
        {
            var row = Row(list, 66);
            var inner = K.Panel(row, Theme.Panel, 4, 3, .8f);
            var badgeRt = K.Rect(inner, "Badge"); K.Place(badgeRt, 0, .15f, 0, .85f);
            badgeRt.offsetMin = new Vector2(10, 0); badgeRt.offsetMax = new Vector2(52, 0);
            var b = K.Panel(badgeRt, Theme.Friends, 2, 2, .6f);
            K.Inked(K.Label(b, string.IsNullOrEmpty(title) ? "?" : title.Substring(0, 1).ToUpperInvariant(), Theme.Display, 22, Theme.Ink, TextAnchor.MiddleCenter, true), 2, null, false);
            float textRight = b2 != null ? .5f : .7f;
            var t = K.Label(inner, title.ToUpperInvariant(), Theme.Display, 20, Theme.Ink, TextAnchor.LowerLeft, true);
            K.Place(t.rectTransform, 0, .48f, textRight, 1); t.rectTransform.offsetMin = new Vector2(64, 0); t.rectTransform.offsetMax = new Vector2(0, -4);
            var s = K.Label(inner, sub, Theme.Body, 15, Theme.Soft, TextAnchor.UpperLeft, true);
            K.Place(s.rectTransform, 0, 0, textRight, .48f); s.rectTransform.offsetMin = new Vector2(64, 4);
            if (b2 != null)
            {
                var r1 = K.Rect(inner, "B1"); K.Place(r1, .51f, .18f, .745f, .82f);
                K.TextButton(r1, b1, c1, Theme.Ink, a1, 17);
                var r2 = K.Rect(inner, "B2"); K.Place(r2, .76f, .18f, 1, .82f); r2.offsetMax = new Vector2(-8, 0);
                K.TextButton(r2, b2, c2, Theme.Ink, a2, 17);
            }
            else if (b1 != null)
            {
                var r1 = K.Rect(inner, "B1"); K.Place(r1, .72f, .18f, 1, .82f); r1.offsetMax = new Vector2(-8, 0);
                K.TextButton(r1, b1, c1, Theme.Ink, a1, 18);
            }
            if (onTap != null) K.Button(row, onTap);
        }

        // ---------- FRIENDS ----------
        void FriendsView(RectTransform list)
        {
            var active = onlineGames.Where(g => !g.Over).OrderByDescending(g => g.your_turn).ThenByDescending(g => g.updated).ToList();
            var hearts = heartsGames != null ? heartsGames.Where(g => !g.over).OrderByDescending(g => g.your_turn).ToList() : new List<HeartsSummary>();
            if (active.Count + hearts.Count > 0)
            {
                Section(list, "GAMES");
                foreach (var g in hearts) HeartsRow(list, g);
                foreach (var g in active) GameRow(list, g);
            }
            Section(list, "YOUR FRIENDS");
            var friends = friendsInfo.friends ?? new Person[0];
            if (friends.Length == 0) Note(list, "No friends yet. Tap ADD to find someone or send an invite.", 50);
            foreach (var f in friends)
            {
                var p = f;
                string sub = "LV " + Math.Max(1, p.level) + " \u00b7 " + (p.unread > 0 ? p.unread + " new message" + (p.unread == 1 ? "" : "s") : "Chat or start a game");
                PersonRow(list, p.name, sub, "CHAT", p.unread > 0 ? Theme.Pow : Theme.Friends, () => OpenChat(p),
                    "PLAY", Theme.Hex("3a3640"), () => ChallengeFriend(p), () => OpenChat(p));
            }
            var done = onlineGames.Where(g => g.Over).OrderByDescending(g => g.updated).Take(3).ToList();
            if (done.Count > 0)
            {
                Section(list, "RECENT GAMES");
                foreach (var g in done) GameRow(list, g);
            }
            K.TextButton(Row(list, 56), "New game of Hearts", Theme.Cards, Theme.Ink, () => { heartsInvite.Clear(); Show(HeartsNew, "cards"); }, 19);
            Section(list, "PRACTICE");
            ListRow(Row(list, 66), "C", "PRACTICE VS. COMPUTER", "Four Down · record " + P.SarahWins + "–" + P.SarahLosses, "PLAY", Theme.Friends, StartFourDown);
        }

        void GameRow(RectTransform list, OnlineGame g)
        {
            var game = g; string name = string.IsNullOrEmpty(g.opponent_name) ? "Friend" : g.opponent_name;
            string sub = g.Over ? (g.Draw ? "Draw" : g.you_won ? "You won" : "You lost") + (g.result == "timeout" ? " (time ran out)" : g.result == "resign" ? " (resigned)" : "") + " · " + Ago(g.updated)
                : g.your_turn ? "Your turn · " + Ago(g.updated) : "Waiting on " + name + " · " + Ago(g.updated);
            string tag = g.Over ? (g.Draw ? "DRAW" : g.you_won ? "WON" : "LOST") : g.your_turn ? "PLAY" : "WAIT";
            ListRow(Row(list, 66), name.Substring(0, 1).ToUpperInvariant(), ("VS. " + name + " · FOUR DOWN").ToUpperInvariant(), sub, tag,
                Theme.Friends, () => OpenOnlineFour(game));
        }

        async void ChallengeFriend(Person p)
        {
            Toast("Starting a game with " + p.name + "...");
            var g = await ServerLink.Challenge(p.id);
            if (g == null || string.IsNullOrEmpty(g.id)) { Toast(ServerLink.LastError ?? "Couldn't start the game"); return; }
            var _ = RefreshOnline();
            OpenOnlineFour(g);
        }

        // ---------- PENDING ----------
        void PendingView(RectTransform list)
        {
            var inc = friendsInfo.incoming ?? new Person[0];
            var outg = friendsInfo.outgoing ?? new Person[0];
            var inv = friendsInfo.invites ?? new FriendInvite[0];
            var blocked = friendsInfo.blocked ?? new Person[0];
            if (inc.Length + outg.Length + inv.Length + blocked.Length == 0) { Note(list, "Nothing pending. Requests and invites you send show up here until they're accepted.", 60); return; }
            if (inc.Length > 0)
            {
                Section(list, "WANT TO BE YOUR FRIEND");
                foreach (var x in inc)
                {
                    var p = x;
                    PersonRow(list, p.name, "Sent you a friend request", "ACCEPT", Theme.Friends, () => AcceptFriend(p), "DECLINE", Theme.Hex("3a3640"), () => RemoveFriend(p, "Request declined"));
                }
            }
            if (outg.Length > 0)
            {
                Section(list, "WAITING FOR THEM");
                foreach (var x in outg)
                {
                    var p = x;
                    PersonRow(list, p.name, "Request sent", "CANCEL", Theme.Hex("3a3640"), () => RemoveFriend(p, "Request cancelled"), null, Color.clear, null);
                }
            }
            if (inv.Length > 0)
            {
                Section(list, "INVITES NOT USED YET");
                foreach (var x in inv)
                {
                    var code = x.code;
                    int days = Mathf.Max(0, (int)Math.Ceiling((DateTimeOffset.FromUnixTimeMilliseconds(x.expires) - DateTimeOffset.UtcNow).TotalDays));
                    PersonRow(list, code, "For someone new · expires in " + days + " day" + (days == 1 ? "" : "s"), "COPY", Theme.Friends, () => CopyInvite(code),
                        "CANCEL", Theme.Hex("3a3640"), () => CancelInvite(code));
                }
            }
            if (blocked.Length > 0)
            {
                Section(list, "BLOCKED");
                foreach (var x in blocked)
                {
                    var p = x;
                    PersonRow(list, p.name, "Can't message you or send requests", "UNBLOCK", Theme.Hex("3a3640"), () => RemoveFriend(p, p.name + " unblocked"), null, Color.clear, null);
                }
            }
        }

        async void AcceptFriend(Person p)
        {
            var r = await ServerLink.AddFriend(p.id);
            if (r == null) { Toast(ServerLink.LastError ?? "Couldn't accept"); return; }
            Toast("You and " + p.name + " are now friends");
            await LoadFriends(true);
        }

        async void RemoveFriend(Person p, string done)
        {
            var r = await ServerLink.RemoveFriend(p.id);
            if (r == null) { Toast(ServerLink.LastError ?? "Couldn't do that"); return; }
            Toast(done);
            await LoadFriends(true);
        }

        async void CancelInvite(string code)
        {
            var r = await ServerLink.CancelInvite(code);
            if (r == null) { Toast(ServerLink.LastError ?? "Couldn't cancel"); return; }
            Toast("Invite cancelled");
            await LoadFriends(true);
        }

        void CopyInvite(string code)
        {
            GUIUtility.systemCopyBuffer = InviteMessage(code);
            Toast("Copied. Paste it into a text to your friend.");
        }

        static string InviteMessage(string code)
        {
            return "Play Think Fuel with me: daily puzzles, word games and solitaire. Get it at https://thinkfuel.app then open Friends > Add and enter my invite code " + code + " (good for 14 days).";
        }

        // ---------- ADD ----------
        void AddView(RectTransform list)
        {
            // Your own code.
            var me = K.Panel(Row(list, 96), Theme.Panel, 4, 3, .8f);
            var ml = K.Label(me, "YOUR FRIEND CODE", Theme.Display, 17, Theme.Soft, TextAnchor.UpperLeft, true);
            K.Place(ml.rectTransform, 0, .66f, .7f, 1); ml.rectTransform.offsetMin = new Vector2(12, 0); ml.rectTransform.offsetMax = new Vector2(0, -8);
            var mc = K.Inked(K.Label(me, string.IsNullOrEmpty(friendsInfo.code) ? "..." : friendsInfo.code, Theme.Display, 36, Theme.Yellow, TextAnchor.MiddleLeft, true), 3, Theme.Friends);
            K.Place(mc.rectTransform, 0, .08f, .66f, .68f); mc.rectTransform.offsetMin = new Vector2(12, 0);
            var cp = K.Rect(me, "Copy"); K.Place(cp, .7f, .2f, 1, .8f); cp.offsetMax = new Vector2(-12, 0);
            string myCode = friendsInfo.code;
            K.TextButton(cp, "COPY", Theme.Friends, Theme.Ink, () =>
            {
                GUIUtility.systemCopyBuffer = "Add me on Think Fuel! My friend code is " + myCode + ".";
                Toast("Copied your friend code");
            }, 18);

            // Find someone.
            var fi = K.Panel(Row(list, 120), Theme.Panel, 4, 3, .8f);
            var ft = K.Inked(K.Label(fi, "ADD A FRIEND", Theme.Display, 22, Theme.Ink, TextAnchor.UpperLeft, true), 3, Theme.Friends);
            K.Place(ft.rectTransform, 0, .64f, 1, 1); ft.rectTransform.offsetMin = new Vector2(12, 0); ft.rectTransform.offsetMax = new Vector2(-12, -8);
            var field = K.Input(fi, "Name, friend code or invite code", 18); var fieldRt = (RectTransform)field.transform.parent;
            K.Place(fieldRt, 0, .1f, .68f, .58f); fieldRt.offsetMin = new Vector2(12, 0);
            field.characterLimit = 24; field.text = findQuery;
            field.onValueChanged.AddListener(v => findQuery = v);
            var go = K.Rect(fi, "Find"); K.Place(go, .7f, .1f, 1, .58f); go.offsetMax = new Vector2(-12, 0);
            K.TextButton(go, "FIND", Theme.Friends, Theme.Ink, () => FindFriend(field.text), 20);
            if (findNote != null) Note(list, findNote, 44);
            if (findResults != null)
                foreach (var x in findResults)
                {
                    var p = x;
                    string state = FriendState(p.id);
                    if (state == null) PersonRow(list, p.name, "Send a friend request", "ADD", Theme.Friends, () => SendRequest(p), null, Color.clear, null);
                    else PersonRow(list, p.name, state, null, Color.clear, null, null, Color.clear, null);
                }

            // Someone who isn't on Think Fuel yet.
            var ni = K.Panel(Row(list, 176), Theme.Panel, 4, 3, .8f);
            var nt = K.Inked(K.Label(ni, "INVITE SOMEONE NEW", Theme.Display, 22, Theme.Ink, TextAnchor.UpperLeft, true), 3, Theme.Friends);
            K.Place(nt.rectTransform, 0, .78f, 1, 1); nt.rectTransform.offsetMin = new Vector2(12, 0); nt.rectTransform.offsetMax = new Vector2(-12, -8);
            var nb = K.Label(ni, "Send an invite by text or email. When they join you get +5 Check credits, and +10 more if they're still playing a week later.", Theme.Body, 16, Theme.Soft, TextAnchor.UpperLeft, true);
            K.Place(nb.rectTransform, 0, .4f, 1, .78f); nb.rectTransform.offsetMin = new Vector2(12, 0); nb.rectTransform.offsetMax = new Vector2(-12, 0);
            string[] how = { "TEXT", "EMAIL", "COPY" };
            for (int i = 0; i < 3; i++)
            {
                string h = how[i];
                var b = K.Rect(ni, h); K.Place(b, i / 3f, .07f, (i + 1) / 3f, .37f);
                b.offsetMin = new Vector2(i == 0 ? 12 : 4, 0); b.offsetMax = new Vector2(i == 2 ? -12 : -4, 0);
                K.TextButton(b, h, i == 2 ? Theme.Panel : Theme.Friends, Theme.Ink, () => SendInvite(h), 20);
            }
        }

        /// <summary>Null if you could send this player a request; otherwise why not.</summary>
        string FriendState(string id)
        {
            if (id == ServerLink.MyId) return "That's you";
            if (friendsInfo == null) return null;
            if (friendsInfo.friends != null && friendsInfo.friends.Any(p => p.id == id)) return "Already friends";
            if (friendsInfo.outgoing != null && friendsInfo.outgoing.Any(p => p.id == id)) return "Request sent";
            if (friendsInfo.incoming != null && friendsInfo.incoming.Any(p => p.id == id)) return "Wants to be your friend: see PENDING";
            if (friendsInfo.blocked != null && friendsInfo.blocked.Any(p => p.id == id)) return "Blocked: unblock under PENDING";
            return null;
        }

        async void FindFriend(string query)
        {
            query = (query ?? "").Trim();
            if (query.Length < 2) { Toast("Type a name or a code"); return; }
            var r = await ServerLink.FindFriend(query);
            if (r == null) { Toast(ServerLink.LastError ?? "Couldn't search right now"); return; }
            if (r.kind == "invite" && r.friend != null)
            {
                Toast("You and " + r.friend.name + " are now friends!");
                findQuery = ""; findResults = null; findNote = null; friendsTab = "friends";
                await LoadFriends(true);
                Show(FriendsList, "friends");
                return;
            }
            findResults = r.players ?? new Person[0];
            findNote = findResults.Length == 0 ? "No player with that exact name or code. Names have to match exactly." : null;
            Show(FriendsList, "friends");
        }

        async void SendRequest(Person p)
        {
            var r = await ServerLink.AddFriend(p.id);
            if (r == null) { Toast(ServerLink.LastError ?? "Couldn't send the request"); return; }
            Toast(r.state == 0 ? "You and " + p.name + " are now friends" : "Request sent. " + p.name + " shows under PENDING until they accept.");
            findResults = null; findNote = null; findQuery = "";
            await LoadFriends(true);
            Show(FriendsList, "friends");
        }

        /// <summary>Makes a fresh invite code and sends it by text or email (the phone's own apps), or copies it.</summary>
        async void SendInvite(string how)
        {
            var inv = await ServerLink.CreateFriendInvite();
            if (inv == null) { Toast(ServerLink.LastError ?? "Couldn't make an invite"); return; }
            string msg = InviteMessage(inv.code);
            if (how == "TEXT") Application.OpenURL("sms:&body=" + Uri.EscapeDataString(msg));
            else if (how == "EMAIL") Application.OpenURL("mailto:?subject=" + Uri.EscapeDataString("Play Think Fuel with me") + "&body=" + Uri.EscapeDataString(msg));
            else { GUIUtility.systemCopyBuffer = msg; ShowCode(inv.code); }
            var _ = LoadFriends(true);
        }
    }
}
