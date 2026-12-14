// Think Fuel: the red count on the player picture (top right). Mike, Dec 5 2026: "Notification needs to show on account
// picture so the player sees a message is waiting."
// It counts unread friend messages, friend requests waiting on you, and unread studio messages (MESSAGES).
// While the app is open and online it asks the server every 20 seconds (friends list and inbox), and again when the app
// comes back to the front; the badge is redrawn only when the count changes, and pops (with the message sound) when it goes up.
// Opening a chat clears that friend's count straight away (Chat.cs).
using System.Threading.Tasks;
using ThinkFuel.Online;
using UnityEngine;
using UnityEngine.UI;

namespace ThinkFuel.UI
{
    public partial class App
    {
        const float BadgePollSeconds = 20;   // was 45 (Dec 14 2026: messages should show sooner)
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
            bool more = n > badgeShown && badgeShown >= 0;   // a new message or request since the last count
            badgeShown = n;
            if (badgeGo != null) { if (Application.isPlaying) Destroy(badgeGo); else DestroyImmediate(badgeGo); }   // edit mode: the self-checks
            badgeGo = null;
            if (n <= 0 || avatarSlot == null) return;
            // Dec 14 2026: bigger and bolder (a yellow-rimmed red burst), and it pops when the count goes up.
            var rt = K.Rect(avatarSlot, "Badge");
            rt.anchorMin = rt.anchorMax = new Vector2(1, 1); rt.pivot = new Vector2(.5f, .5f);
            rt.sizeDelta = new Vector2(27, 27); rt.anchoredPosition = new Vector2(-2, -2);
            var ring = K.Raw(rt, "Ring", Theme.Circle, Color.black); ring.raycastTarget = false;
            var rim = K.Raw(rt, "Rim", Theme.Circle, Theme.Yellow); rim.raycastTarget = false;
            K.Place(rim.rectTransform, .07f, .07f, .93f, .93f);
            var dot = K.Raw(rt, "Dot", Theme.Circle, Theme.Pow); dot.raycastTarget = false;
            K.Place(dot.rectTransform, .16f, .16f, .84f, .84f);
            var t = K.Inked(K.Label(rt, n > 9 ? "9+" : n.ToString(), Theme.Display, n > 9 ? 12 : 16, Color.white, TextAnchor.MiddleCenter, true), 1.5f, null, false);
            t.raycastTarget = false; t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow;
            badgeGo = rt.gameObject;
            if (more) { rt.gameObject.AddComponent<BadgePop>(); Sfx.Play("message_in"); }
        }
    }

    /// <summary>A short pop on the badge when the count goes up (about a second), then it sits still. Dies with the badge.</summary>
    public class BadgePop : MonoBehaviour
    {
        float t;
        void Update()
        {
            t += Mathf.Min(Time.unscaledDeltaTime, .1f);
            float s = t < 1.2f ? 1 + .45f * Mathf.Abs(Mathf.Sin(t * Mathf.PI * 2.5f)) * (1 - t / 1.2f) : 1;
            transform.localScale = Vector3.one * s;
            if (t >= 1.2f) Destroy(this);
        }
    }
}
