// Think Fuel: ACTIVE GAMES (Mike, Dec 14 2026: "Remove the invite. Invite can be on the friend page. Replace with an
// active games banner that flashes when there are games waiting on the player's turn." and, for the PvP tab, "an active
// games button showing a count of active and your turn; if any are your turn the button should flash. When clicked it
// opens a card with all active games sorted by most recent activity. Your turn at the top.")
// The same button sits on home (beside PVP) and at the top of the PvP tab. It shows how many PvP games are going and how
// many wait on the player's move. While any wait on them it pulses: a glowing yellow border, a brightness and size throb,
// and a "YOUR TURN!" sticker. Tapping it opens the ACTIVE GAMES card (your turn first, then the rest, each newest first);
// tapping a game opens it.
// Counts come from the same lists the PvP tab uses (PvpEntries, Pvp.cs). They refresh when the button is drawn, when the
// app comes back to the front, on the PvP tab's refresh, and every 45 seconds with the account badge poll while home is up.
// The pulse is a component on the button itself, so it goes when the screen is cleared: nothing to stop or leak.
using System;
using System.Linq;
using ThinkFuel.Online;
using UnityEngine;
using UnityEngine.UI;

namespace ThinkFuel.UI
{
    /// <summary>The flashing on the ACTIVE GAMES button. Lives on the button, so it dies with the screen.</summary>
    public class ActiveGames : MonoBehaviour
    {
        public RectTransform tile, sticker;
        public Image glow, fill;
        public Color fillColor;
        bool on; float t;

        public bool On
        {
            get { return on; }
            set
            {
                on = value; t = 0;
                if (sticker != null) sticker.gameObject.SetActive(on);
                if (glow != null) glow.gameObject.SetActive(on);
                if (!on) Rest();
            }
        }

        void Rest()
        {
            if (tile != null) tile.localScale = Vector3.one;
            if (fill != null) fill.color = fillColor;
            if (sticker != null) { sticker.localScale = Vector3.one; sticker.localEulerAngles = new Vector3(0, 0, -8); }
        }

        void Update()
        {
            if (!on) return;
            t += Mathf.Min(Time.unscaledDeltaTime, .1f);
            float beat = .5f + .5f * Mathf.Sin(t * Mathf.PI * 2 / 1.1f);           // 0..1, about once a second
            float snap = Mathf.Pow(Mathf.Abs(Mathf.Sin(t * Mathf.PI / 1.1f)), 6);   // a sharp pop on each beat
            if (tile != null) tile.localScale = Vector3.one * (1 + .025f * beat);
            if (fill != null) fill.color = Color.Lerp(fillColor, Color.Lerp(fillColor, Color.white, .45f), beat * .6f);
            if (glow != null) { var c = Theme.Yellow; c.a = .35f + .6f * beat; glow.color = c; }
            if (sticker != null)
            {
                sticker.localScale = Vector3.one * (1 + .14f * snap);
                sticker.localEulerAngles = new Vector3(0, 0, -8 + 4 * Mathf.Sin(t * 5.3f));
            }
        }
    }

    public partial class App
    {
        ActiveGames activeTile;     // the pulse on the button showing now (null when none is)
        Text activeSub;
        bool activeLoading, activeLoaded;
        float activeAt = -999;
        GameObject activeCard;      // the ACTIVE GAMES card, while it's open

        /// <summary>Home: the ACTIVE GAMES tile in [x0,x1] x [y0,y1] of parent, placed like the other tiles.</summary>
        void ActiveGamesTile(RectTransform parent, float x0, float y0, float x1, float y1)
        {
            var rt = K.Rect(parent, "ACTIVE GAMES");
            K.Place(rt, x0, y0, x1, y1);
            rt.offsetMin = new Vector2(x0 <= 0 ? 0 : 7, y0 <= 0 ? 0 : 7); rt.offsetMax = new Vector2(x1 >= 1 ? -4 : -7, y1 >= 1 ? -4 : -7);
            ActiveGamesButton(rt, 30, .5f);
        }

        /// <summary>Builds the ACTIVE GAMES button into rt (comic panel in the PvP colour). stickerX: where the
        /// YOUR TURN! sticker starts, as a fraction of the width.</summary>
        void ActiveGamesButton(RectTransform rt, int titleSize, float stickerX)
        {
            // Glow behind the panel (only while games wait on the player).
            var glow = K.Img(rt, "Glow", Theme.Yellow); glow.raycastTarget = false;
            glow.rectTransform.offsetMin = new Vector2(-5, -11); glow.rectTransform.offsetMax = new Vector2(5, 5);

            var color = Color.Lerp(Theme.Friends, Color.black, .15f);
            var inner = K.Panel(rt, color, 5, 3, .9f);
            var t = K.Inked(K.Label(inner, "ACTIVE GAMES", Theme.Display, titleSize, Theme.Ink, TextAnchor.UpperLeft, true), 3);
            K.Place(t.rectTransform, 0, .42f, 1, 1); t.rectTransform.offsetMin = new Vector2(10, 0); t.rectTransform.offsetMax = new Vector2(-8, -6);
            var s = K.Inked(K.Label(inner, "", Theme.Display, 15, Theme.Ink, TextAnchor.LowerLeft, true), 2, null, false);
            K.Place(s.rectTransform, 0, 0, 1, .4f); s.rectTransform.offsetMin = new Vector2(10, 6); s.rectTransform.offsetMax = new Vector2(-8, 0);

            // "YOUR TURN!" sticker, tilted, on the lower right corner (centre pivot, so it pops and wobbles in place).
            var st = K.Rect(rt, "YourTurn"); K.Place(st, stickerX, -.04f, 1.02f, .46f);
            var sIn = K.Panel(st, Theme.Yellow, 3, 3, .4f);
            var sl = K.Inked(K.Label(sIn, "YOUR TURN!", Theme.Display, 22, Theme.Hex("141414"), TextAnchor.MiddleCenter, true), 2, Theme.Pow, false);
            K.Place(sl.rectTransform, 0, 0, 1, 1, 3);

            K.Button(rt, () =>
            {
                if (!ServerLink.Online) { Toast("Go online to see your games"); return; }
                ActiveGamesCard();
            });

            activeTile = rt.gameObject.AddComponent<ActiveGames>();
            activeTile.tile = rt; activeTile.sticker = st; activeTile.glow = glow;
            activeTile.fill = inner.GetComponent<Image>(); activeTile.fillColor = color;
            activeTile.On = false;
            activeSub = s;
            UpdateActiveTile();
            RefreshActiveGames(false);
        }

        /// <summary>Puts the current counts on the button, and starts or stops the flashing. Safe when none is showing.</summary>
        void UpdateActiveTile()
        {
            if (activeTile == null || activeSub == null) return;   // Unity null: the button was cleared with its screen
            int active = 0, mine = 0;
            if (ServerLink.Online) { var live = PvpEntries().Where(e => !e.Over).ToList(); active = live.Count; mine = live.Count(e => e.YourTurn); }
            activeSub.text = !ServerLink.Online ? "GO ONLINE TO SEE YOUR GAMES"
                : !activeLoaded && active == 0 ? "CHECKING YOUR GAMES..."
                : active == 0 ? "NO ACTIVE GAMES · START ONE"
                : mine > 0 ? active + " ACTIVE · " + mine + " YOUR TURN"
                : active + " ACTIVE · NONE WAITING ON YOU";
            // Keep the count clear of the sticker while it shows.
            activeSub.rectTransform.anchorMax = new Vector2(mine > 0 ? .5f : 1, .4f);
            if (activeTile.On != (mine > 0)) activeTile.On = mine > 0;
        }

        /// <summary>Reloads every PvP list, then updates the button (and the ACTIVE GAMES card if it's open).
        /// force: skip the 15 second gap (coming back to the app).</summary>
        async void RefreshActiveGames(bool force)
        {
            if (!ServerLink.Online || activeLoading) return;
            if (!force && Time.realtimeSinceStartup - activeAt < 15) return;
            activeLoading = true; activeAt = Time.realtimeSinceStartup;
            string before = PvpSignature();
            try { await LoadPvpGames(); activeLoaded = true; }
            catch (Exception e) { Debug.Log("[active] refresh: " + e.Message); }
            finally { activeLoading = false; }
            UpdateActiveTile();
            if (activeCard != null && dialog == activeCard && PvpSignature() != before) ActiveGamesCard();
        }

        /// <summary>The ACTIVE GAMES card: your turn first, then the games waiting on others, each newest first.
        /// Tapping a game opens it.</summary>
        void ActiveGamesCard()
        {
            var live = ServerLink.Online ? PvpEntries().Where(e => !e.Over).ToList() : new System.Collections.Generic.List<PvpEntry>();
            var mine = live.Where(e => e.YourTurn).OrderByDescending(e => e.Updated).ToList();
            var theirs = live.Where(e => !e.YourTurn).OrderByDescending(e => e.Updated).ToList();
            RectTransform body;
            PopCard("ACTIVE GAMES", live.Count == 0 ? "Your PvP games still going" : live.Count + " going · " + (mine.Count > 0 ? mine.Count + " waiting on your move" : "none waiting on you"),
                new[] { "NEW GAME", "CLOSE" }, new Action[] { () => { CloseDialog(); GoTab("friends"); }, CloseDialog }, new[] { Theme.Pow, Theme.Panel }, out body);
            activeCard = dialog;
            var list = ScrollList(body);
            if (!ServerLink.Online) { Note(list, "You're offline. Connect to see your games.", 50); return; }
            if (live.Count == 0) Note(list, activeLoaded ? "No games going right now. Tap NEW GAME to start one." : "Loading your games...", 50);
            if (mine.Count > 0) { Section(list, "YOUR TURN (" + mine.Count + ")"); foreach (var x in mine) { var e = x; ListRow(Row(list, 66), e.Badge, e.Title, e.Sub, e.Tag, Theme.Pow, () => { CloseDialog(); e.Open(); }); } }
            if (theirs.Count > 0) { Section(list, "WAITING ON THEM (" + theirs.Count + ")"); foreach (var x in theirs) { var e = x; ListRow(Row(list, 66), e.Badge, e.Title, e.Sub, e.Tag, Theme.Friends, () => { CloseDialog(); e.Open(); }); } }
            RefreshActiveGames(false);
        }
    }
}
