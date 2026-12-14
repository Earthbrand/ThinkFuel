// Think Fuel: the red count on the player picture (top right). Mike, Dec 5 2026: "Notification needs to show on account
// picture so the player sees a message is waiting."
// It counts unread friend messages, friend requests waiting on you, and unread studio messages (MESSAGES).
// While the app is open and online it asks the server every 45 seconds (friends list and inbox), never mid-game
// redraws; the badge itself is redrawn only when the count changes.
using System.Threading.Tasks;
using ThinkFuel.Online;
using UnityEngine;
using UnityEngine.UI;

namespace ThinkFuel.UI
{
    public partial class App
    {
        const float BadgePollSeconds = 45;
        float badgePolledAt;
        bool badgePolling;
        int badgeShown = -1;
        GameObject badgeGo;

        /// <summary>Everything waiting on the player: unread friend messages, friend requests and studio messages.</summary>
        int WaitingCount() { return UnreadTotal() + IncomingCount() + InboxUnread(); }

        /// <summary>Called every frame (Boards.Update): redraws the badge when the count changes, and polls now and then.</summary>
        void BadgeTick()
        {
            if (avatarSlot == null) return;
            int n = ServerLink.Online ? WaitingCount() : 0;
            if (n != badgeShown || (badgeGo == null && n > 0)) DrawBadge(n);
            if (ServerLink.Online && !badgePolling && Time.realtimeSinceStartup - badgePolledAt > BadgePollSeconds)
            {
                badgePolledAt = Time.realtimeSinceStartup;
                var _ = PollWaiting();
                if (currentScreen == (System.Action)Home && playing == null && dialog == null) RefreshActiveGames(false);   // ACTIVE GAMES on home
            }
        }

        async Task PollWaiting()
        {
            badgePolling = true;
            try
            {
                await LoadFriends(false);
                var ib = await ServerLink.InboxList();
                if (ib != null) inbox = ib;
            }
            catch (System.Exception e) { Debug.Log("[badge] poll: " + e.Message); }
            finally { badgePolling = false; }
        }

        void DrawBadge(int n)
        {
            badgeShown = n;
            if (badgeGo != null) Destroy(badgeGo);
            badgeGo = null;
            if (n <= 0 || avatarSlot == null) return;
            var rt = K.Rect(avatarSlot, "Badge");
            rt.anchorMin = rt.anchorMax = new Vector2(1, 1); rt.pivot = new Vector2(.5f, .5f);
            rt.sizeDelta = new Vector2(22, 22); rt.anchoredPosition = new Vector2(-3, -3);
            var ring = K.Raw(rt, "Ring", Theme.Circle, Color.black); ring.raycastTarget = false;
            var dot = K.Raw(rt, "Dot", Theme.Circle, Theme.Pow); dot.raycastTarget = false;
            K.Place(dot.rectTransform, .1f, .1f, .9f, .9f);
            var t = K.Label(rt, n > 9 ? "9+" : n.ToString(), Theme.Display, n > 9 ? 11 : 14, Color.white, TextAnchor.MiddleCenter, true);
            t.raycastTarget = false; t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow;
            badgeGo = rt.gameObject;
        }
    }
}
