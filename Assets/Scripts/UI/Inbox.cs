// Think Fuel: messages from Think Fuel (the admin site) and broadcasts to every player.
// New ones pop up once when the app connects; all of them are under account menu > MESSAGES.
// Codes: 900 message, 901 broadcast, 902 warning, 903 account suspended.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ThinkFuel.Online;
using UnityEngine;

namespace ThinkFuel.UI
{
    public partial class App
    {
        Inbox inbox;
        const string SeenBroadcastsKey = "tf.seenBroadcasts";

        int InboxUnread()
        {
            if (inbox == null) return 0;
            int n = inbox.messages != null ? inbox.messages.Count(m => !m.read) : 0;
            return n + UnseenBroadcasts().Count;
        }

        HashSet<string> SeenBroadcasts() { return new HashSet<string>(PlayerPrefs.GetString(SeenBroadcastsKey, "").Split(new[] { '|' }, StringSplitOptions.RemoveEmptyEntries)); }
        void MarkBroadcastSeen(string id)
        {
            var seen = SeenBroadcasts(); seen.Add(id);
            PlayerPrefs.SetString(SeenBroadcastsKey, string.Join("|", seen.Skip(Math.Max(0, seen.Count - 50)))); PlayerPrefs.Save();
        }
        List<Broadcast> UnseenBroadcasts()
        {
            if (inbox == null || inbox.broadcasts == null) return new List<Broadcast>();
            var seen = SeenBroadcasts();
            return inbox.broadcasts.Where(b => !seen.Contains(b.id)).ToList();
        }

        /// <summary>After connecting: loads the inbox and shows the newest unread message or unseen broadcast once.</summary>
        async Task CheckInbox()
        {
            // Rewards waiting (for example from inviting friends): add them now; their message pops up below.
            var rw = await ServerLink.ClaimRewards();
            if (rw != null && rw.rewards != null)
                if (rw.rewards.Length > 0) Sfx.Play("ui_reward");
                foreach (var r in rw.rewards) { P.Credits += r.credits; if (r.vip_days > 0) { P.AddVipDays(r.vip_days); ThinkFuel.Online.Ads.ShowBanner(false); } if (r.fuel > 0) AddFuel(r.fuel); Save(); }
            var ib = await ServerLink.InboxList();
            if (ib == null) return;
            inbox = ib;
            if (dialog != null || playing != null) return;   // don't interrupt; it waits under MESSAGES
            var msg = inbox.messages != null ? inbox.messages.FirstOrDefault(m => !m.read) : null;
            if (msg != null) { ShowInboxMessage(msg); return; }
            var b = UnseenBroadcasts().FirstOrDefault();
            if (b != null) ShowBroadcast(b);
        }

        void ShowInboxMessage(InboxMessage m)
        {
            string title = string.IsNullOrEmpty(m.title) ? "FROM ORBITNORTH" : m.title.ToUpperInvariant();
            Sfx.Play("message_in");
            Dialog(title, m.text, new[] { "GOT IT" }, new Action[] { () => { CloseDialog(); ReadMessage(m); } },
                new[] { m.code == 902 || m.code == 903 ? Theme.Pow : m.code == 904 ? Theme.Gold : Theme.Friends });
        }

        async void ReadMessage(InboxMessage m)
        {
            if (m.read) return;
            m.read = true;
            await ServerLink.InboxRead(new[] { m.id });
            if (currentScreen == (Action)InboxScreen) Show(InboxScreen, "");
        }

        void ShowBroadcast(Broadcast b)
        {
            Sfx.Play("message_in");
            Dialog(string.IsNullOrEmpty(b.title) ? "THINK FUEL NEWS" : b.title.ToUpperInvariant(), b.text, new[] { "GOT IT" },
                new Action[] { () => { CloseDialog(); MarkBroadcastSeen(b.id); } }, new[] { Theme.Gold });
        }

        void Suspended()
        {
            Dialog("ACCOUNT SUSPENDED", "This Think Fuel account has been suspended for breaking the rules, so online play, friends and chat are off. " +
                "Solo puzzles still work. If you think this is a mistake, send a bug report from Help.",
                new[] { "OK" }, new Action[] { CloseDialog }, new[] { Theme.Pow });
        }

        void InboxScreen()
        {
            RectTransform body;
            Titled("Messages", "News and messages from OrbitNorth", Theme.Gold, out body);
            var list = ScrollList(body);
            if (!ServerLink.Online) { Note(list, "You're offline. Messages show here once you're connected.", 50); return; }
            if (inbox == null) { Note(list, "Loading...", 40); RefreshInbox(); return; }
            var bcs = inbox.broadcasts ?? new Broadcast[0];
            var msgs = inbox.messages ?? new InboxMessage[0];
            if (bcs.Length + msgs.Length == 0) { Note(list, "No messages yet.", 40); return; }
            if (bcs.Length > 0)
            {
                Section(list, "NEWS");
                foreach (var x in bcs)
                {
                    var b = x; bool unseen = !SeenBroadcasts().Contains(b.id);
                    ListRow(Row(list, 66), "!", (b.title ?? "Think Fuel news").ToUpperInvariant(), Ago(b.created), unseen ? "NEW" : "READ",
                        unseen ? Theme.Gold : Theme.Panel, () => ShowBroadcast(b));
                }
            }
            if (msgs.Length > 0)
            {
                Section(list, "TO YOU");
                foreach (var x in msgs)
                {
                    var m = x;
                    ListRow(Row(list, 66), m.code == 902 || m.code == 903 ? "!" : "TF", (m.title ?? "Message").ToUpperInvariant(), Ago(m.time),
                        m.read ? "READ" : "NEW", m.read ? Theme.Panel : Theme.Friends, () => ShowInboxMessage(m));
                }
            }
        }

        async void RefreshInbox()
        {
            var ib = await ServerLink.InboxList();
            if (ib == null) return;
            inbox = ib;
            if (currentScreen == (Action)InboxScreen) Show(InboxScreen, "");
        }
    }
}
