// Think Fuel: Klondike and FreeCell boards. Tap a card to send it (with the cards on top of it) to the best
// legal place: a foundation first, then a column, and in FreeCell a free cell if nothing else fits.
using System;
using System.Collections;
using ThinkFuel.Core;
using UnityEngine;
using UnityEngine.UI;

namespace ThinkFuel.UI
{
    public partial class App
    {
        Klondike klondike; FreeCell freecell;
        Text cardStatus;
        int freeUndos;
        const float CardAspect = .8f;              // board width / height for both games
        const int FreeUndosPerGame = 3;
        static readonly string[] SuitMarks = { "♠", "♥", "♦", "♣" };

        /// <summary>The shared card-game screen: header with timer, the board, and a button bar.</summary>
        void CardScreen(string title)
        {
            var area = K.Rect(content, "Cards"); K.Place(area, 0, 0, 1, 1, 12);
            var head = K.Strip(K.Rect(area, "Head"), true, 52);
            var back = K.Rect(head, "Back"); back.anchorMin = new Vector2(0, 0); back.anchorMax = new Vector2(0, 1); back.pivot = new Vector2(0, .5f); back.sizeDelta = new Vector2(48, -4);
            K.TextButton(back, "‹", Theme.News, Theme.Hex("141414"), () => { klondike = null; freecell = null; GoTab("cards"); }, 30);
            var t = K.Inked(K.Label(head, title, Theme.Display, 32, Theme.Ink, TextAnchor.MiddleLeft, true), 3, Theme.Cards);
            t.rectTransform.offsetMin = new Vector2(60, 0); t.rectTransform.offsetMax = new Vector2(-96, 0);
            TimerBox(head); startTime = Time.time; timerRunning = true;
            cardStatus = K.Label(K.Strip(K.Rect(area, "Status"), false, 22, 62), "", Theme.Body, 15, Theme.Soft, TextAnchor.MiddleCenter, true);
            var boardArea = K.Rect(area, "BoardArea"); boardArea.offsetMax = new Vector2(0, -58); boardArea.offsetMin = new Vector2(0, 88);
            var frame = K.Rect(boardArea, "Frame");
            var fit = frame.gameObject.AddComponent<AspectRatioFitter>(); fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent; fit.aspectRatio = CardAspect;
            board = frame;
        }

        RectTransform CardBack(float x0, float yTop, float w, float h)
        {
            var rt = Box("Back", x0, yTop, x0 + w, yTop + h);
            var sh = K.Img(rt, "Shadow", Color.black); sh.rectTransform.offsetMin = new Vector2(1.5f, -1.5f); sh.rectTransform.offsetMax = new Vector2(1.5f, -1.5f); sh.raycastTarget = false;
            var edge = K.Img(rt, "Edge", Theme.Hex("efe6d2")); edge.raycastTarget = false;
            var face = K.Img(rt, "Face", Theme.Hex("0b5a4f")); K.Place(face.rectTransform, 0, 0, 1, 1, 2); face.raycastTarget = false;
            var g = K.Raw(face.transform, "Grunge", Theme.Grunge, new Color(1, 1, 1, .35f));
            return rt;
        }

        void EmptySlot(float x0, float yTop, float w, float h, string mark, Action onTap)
        {
            var rt = Box("Slot", x0, yTop, x0 + w, yTop + h);
            var i = K.Img(rt, "Fill", new Color(1, 1, 1, .07f));
            var o = K.Img(rt, "Edge", new Color(1, 1, 1, .18f)); K.Place(o.rectTransform, 0, 0, 1, 1); o.raycastTarget = false;
            var inner = K.Img(rt, "In", Theme.Hex("12161a")); K.Place(inner.rectTransform, 0, 0, 1, 1, 1.5f); inner.raycastTarget = false;
            if (!string.IsNullOrEmpty(mark))
            {
                bool suit = Array.IndexOf(SuitMarks, mark) >= 0;
                var t = K.Label(rt, mark, suit ? Theme.Symbols : Theme.Display, 26, new Color(1, 1, 1, .25f), TextAnchor.MiddleCenter, true);
                K.Place(t.rectTransform, .1f, .1f, .9f, .9f);
            }
            if (onTap != null) K.Button(rt, onTap);
        }

        void CardMoved(bool ok, string why)
        {
            if (!ok) { Toast(why); return; }
            if (klondike != null) DrawKlondike(); else DrawFreeCell();
            bool won = (klondike != null && klondike.IsWon) || (freecell != null && freecell.IsWon);
            if (won)
            {
                timerRunning = false; AddFuel(FuelCards);
                Burst("CLEARED!", () => Interstitial(() => { klondike = null; freecell = null; GoTab("cards"); }));
            }
        }

        void CardButtons(RectTransform bar, Func<bool> undo, Action newDeal, bool canAuto, Action auto)
        {
            K.Clear(bar);
            float x = 0, w = canAuto ? 1f / 3 : .5f;
            var u = K.Rect(bar, "Undo"); K.Place(u, x, 0, x + w, 1); u.offsetMax = new Vector2(-4, 0); x += w;
            if (freeUndos > 0) K.TextButton(u, "Undo (" + freeUndos + " free)", Theme.News, Theme.Hex("141414"), () => { if (undo()) { freeUndos--; Redraw(); } else Toast("Nothing to undo"); }, 17);
            else K.TextButton(u, "AD: Undo", Theme.Yellow, Theme.Hex("141414"), () => Rewarded("undo", () => { if (undo()) Redraw(); }), 17);
            if (canAuto)
            {
                var a = K.Rect(bar, "Auto"); K.Place(a, x, 0, x + w, 1); a.offsetMin = new Vector2(4, 0); a.offsetMax = new Vector2(-4, 0); x += w;
                K.TextButton(a, "Finish", Theme.Pow, Theme.Ink, auto, 18);
            }
            var n = K.Rect(bar, "New"); K.Place(n, x, 0, 1, 1); n.offsetMin = new Vector2(4, 0);
            K.TextButton(n, "New deal", Theme.Cards, Theme.Ink, newDeal, 17);
        }

        void Redraw() { if (klondike != null) DrawKlondike(); else if (freecell != null) DrawFreeCell(); }

        IEnumerator AutoFinish()
        {
            int guard = 0;
            while (guard++ < 120)
            {
                bool moved = klondike != null ? klondike.AutoStep() : freecell != null && freecell.AutoStep();
                if (!moved) break;
                Redraw();
                yield return new WaitForSecondsRealtime(.06f);
            }
            CardMoved(true, null);
        }

        RectTransform cardBar;

        // ---------- Klondike ----------
        void StartKlondike(long seed)
        {
            klondike = new Klondike(seed); freecell = null; freeUndos = FreeUndosPerGame;
            Show(() =>
            {
                CardScreen("KLONDIKE");
                cardBar = K.Strip(K.Rect((RectTransform)board.parent.parent, "Bar"), false, 52, 4);
                DrawKlondike();
            }, "cards");
        }

        void DrawKlondike()
        {
            var k = klondike; if (k == null || board == null) return;
            K.Clear(board);
            float w = .128f, h = w * 1.4f * CardAspect, gap = (1 - 7 * w) / 8;
            Func<int, float> X = c => gap + c * (w + gap);

            // Top row: stock, waste, then the four foundations.
            if (k.Stock.Count > 0) { var s = CardBack(X(0), .01f, w, h); K.Button(s, () => CardMoved(k.Draw(), "No cards left to turn")); }
            else EmptySlot(X(0), .01f, w, h, "AGAIN", () => CardMoved(k.Draw(), "No cards left to turn"));
            if (k.Waste.Count > 0)
            {
                var top = k.Waste[k.Waste.Count - 1];
                CardAt(top, X(1), .01f, w, h, false, () => CardMoved(k.Tap(Pile.Waste, 0), "That card has nowhere to go yet"));
            }
            for (int s = 0; s < 4; s++)
            {
                if (k.Foundations[s] == 0) EmptySlot(X(3 + s), .01f, w, h, SuitMarks[s], null);
                else CardAt(new Card { Rank = k.Foundations[s], Suit = s }, X(3 + s), .01f, w, h, false, null);
            }

            // Columns.
            float y0 = .01f + h + .03f, room = .99f - y0;
            for (int c = 0; c < 7; c++)
            {
                var col = k.Columns[c]; int cc = c;
                if (col.Count == 0) { EmptySlot(X(c), y0, w, h, "K", null); continue; }
                int hidden = k.Hidden[c], up = col.Count - hidden;
                float hs = h * .22f, us = h * .42f;
                float need = hidden * hs + (up - 1) * us + h;
                if (need > room) { float f = (room - h) / (hidden * hs + (up - 1) * us); hs *= f; us *= f; }
                float y = y0;
                for (int i = 0; i < col.Count; i++)
                {
                    int ii = i;
                    if (i < hidden) { CardBack(X(c), y, w, h); y += hs; continue; }
                    CardAt(col[i], X(c), y, w, h, false, () => CardMoved(k.Tap(Pile.Column, cc, ii), "That card has nowhere to go yet"));
                    y += us;
                }
            }
            if (cardStatus != null) cardStatus.text = "Moves " + k.Moves + " · tap a card to move it · tap the deck to turn a card";
            if (cardBar != null)
                CardButtons(cardBar, k.Undo, () => StartKlondike(DateTime.Now.Ticks), k.CanAutoFinish, () => StartCoroutine(AutoFinish()));
        }

        // ---------- FreeCell ----------
        void StartFreeCell(long seed)
        {
            freecell = new FreeCell(seed); klondike = null; freeUndos = FreeUndosPerGame;
            Show(() =>
            {
                CardScreen("FREECELL");
                cardBar = K.Strip(K.Rect((RectTransform)board.parent.parent, "Bar"), false, 52, 4);
                DrawFreeCell();
            }, "cards");
        }

        void DrawFreeCell()
        {
            var f = freecell; if (f == null || board == null) return;
            K.Clear(board);
            float w = .112f, h = w * 1.4f * CardAspect, gap = (1 - 8 * w) / 9;
            Func<int, float> X = c => gap + c * (w + gap);

            for (int i = 0; i < 4; i++)
            {
                int ii = i;
                if (f.Cells[i] == null) EmptySlot(X(i), .01f, w, h, "", null);
                else CardAt(f.Cells[i].Value, X(i), .01f, w, h, false, () => CardMoved(f.Tap(Pile.FreeCell, ii), "That card has nowhere to go yet"));
            }
            for (int s = 0; s < 4; s++)
            {
                if (f.Foundations[s] == 0) EmptySlot(X(4 + s), .01f, w, h, SuitMarks[s], null);
                else CardAt(new Card { Rank = f.Foundations[s], Suit = s }, X(4 + s), .01f, w, h, false, null);
            }
            float y0 = .01f + h + .03f, room = .99f - y0;
            for (int c = 0; c < 8; c++)
            {
                var col = f.Columns[c]; int cc = c;
                if (col.Count == 0) { EmptySlot(X(c), y0, w, h, "", null); continue; }
                float us = h * .44f;
                if ((col.Count - 1) * us + h > room) us = (room - h) / (col.Count - 1);
                for (int i = 0; i < col.Count; i++)
                {
                    int ii = i;
                    CardAt(col[i], X(c), y0 + i * us, w, h, false, () =>
                        CardMoved(f.Tap(Pile.Column, cc, ii), f.IsRun(cc, ii) ? "No room to move " + (col.Count - ii == 1 ? "that card" : "those cards") + " there" : "Only an ordered run can move together"));
                }
            }
            int free = 0; foreach (var cell in f.Cells) if (cell == null) free++;
            if (cardStatus != null) cardStatus.text = "Moves " + f.Moves + " · free cells " + free + " · tap a card to move it";
            if (cardBar != null)
                CardButtons(cardBar, f.Undo, () => StartFreeCell(DateTime.Now.Ticks), f.CanAutoFinish, () => StartCoroutine(AutoFinish()));
        }

        // ---------- Card Games list ----------
        void CardGamePanel(RectTransform list, string title, string rules, Action daily, Action random)
        {
            var row = Row(list, 196);
            var gi = K.Panel(row, Theme.Panel, 6, 3, .7f);
            var gt = K.Inked(K.Label(gi, title, Theme.Display, 28, Theme.Ink, TextAnchor.UpperLeft, true), 3, Theme.Cards);
            K.Place(gt.rectTransform, 0, .74f, 1, 1); gt.rectTransform.offsetMin = new Vector2(12, 0); gt.rectTransform.offsetMax = new Vector2(-12, -10);
            var r = K.Label(gi, rules, Theme.Body, 16, Theme.Soft, TextAnchor.UpperLeft, true);
            K.Place(r.rectTransform, 0, .34f, 1, .74f); r.rectTransform.offsetMin = new Vector2(12, 0); r.rectTransform.offsetMax = new Vector2(-12, 0);
            var b1 = K.Rect(gi, "Daily"); K.Place(b1, 0, .05f, .5f, .3f); b1.offsetMin = new Vector2(12, 0); b1.offsetMax = new Vector2(-6, 0);
            K.TextButton(b1, "Daily deal", Theme.Cards, Theme.Ink, daily);
            var b2 = K.Rect(gi, "Random"); K.Place(b2, .5f, .05f, 1, .3f); b2.offsetMin = new Vector2(6, 0); b2.offsetMax = new Vector2(-12, 0);
            K.TextButton(b2, "Random deal", Theme.News, Theme.Hex("141414"), random);
        }

        void CardsList()
        {
            RectTransform body;
            Titled("Card Games", "Classic solo card games, any time", Theme.Cards, out body);
            var list = ScrollList(body);
            long today = Daily.DateSeed(DateTime.Today);
            CardGamePanel(list, "GOLF SOLITAIRE",
                "Clear all seven columns. Tap a bottom card one higher or lower than the pile card. Aces go on a 2 or a king. Tap the deck when stuck.",
                () => StartGolf(today), () => StartGolf(DateTime.Now.Ticks));
            CardGamePanel(list, "KLONDIKE",
                "The classic. Build the four suits up from ace to king. Columns go down in alternating colours; only a king fills an empty column.",
                () => StartKlondike(today + 1), () => StartKlondike(DateTime.Now.Ticks));
            CardGamePanel(list, "FREECELL",
                "Every card is face up. Use the four free cells to park cards while you build each suit up from the ace. Almost every deal can be won.",
                () => StartFreeCell(today + 2), () => StartFreeCell(DateTime.Now.Ticks));
        }
    }
}
