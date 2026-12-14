// Think Fuel: Klondike and FreeCell boards. Tap a card to send it (with the cards on top of it) to the best
// legal place: a foundation first, then a column, and in FreeCell a free cell if nothing else fits.
using System;
using System.Collections;
using System.Collections.Generic;
using ThinkFuel.Core;
using UnityEngine;
using UnityEngine.UI;

namespace ThinkFuel.UI
{
    public partial class App
    {
        Klondike klondike; FreeCell freecell; TriPeaks tripeaks;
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
            K.TextButton(back, "‹", Theme.News, Theme.Hex("141414"), () => { klondike = null; freecell = null; tripeaks = null; GoTab("cards"); }, 30);
            var t = K.Inked(K.Label(head, title, Theme.Display, 32, Theme.Ink, TextAnchor.MiddleLeft, true), 3, Theme.Cards);
            t.rectTransform.offsetMin = new Vector2(60, 0); t.rectTransform.offsetMax = new Vector2(-96, 0);
            TimerBox(head); startTime = Time.time; timerRunning = true;
            cardStatus = K.Label(K.Strip(K.Rect(area, "Status"), false, 22, 62), "", Theme.Body, 15, Theme.Soft, TextAnchor.MiddleCenter, true);
            var boardArea = K.Rect(area, "BoardArea"); boardArea.offsetMax = new Vector2(0, -58); boardArea.offsetMin = new Vector2(0, 88);
            var frame = K.Rect(boardArea, "Frame");
            var fit = frame.gameObject.AddComponent<AspectRatioFitter>(); fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent; fit.aspectRatio = CardAspect;
            board = frame;
            K.Img(frame, "Felt", FeltColour).raycastTarget = false;
        }

        RectTransform CardBack(float x0, float yTop, float w, float h)
        {
            var rt = Box("Back", x0, yTop, x0 + w, yTop + h);
            var sh = RoundImg(rt, "Shadow", new Color(0, 0, 0, .55f)); sh.rectTransform.offsetMin = new Vector2(1.5f, -2.5f); sh.rectTransform.offsetMax = new Vector2(1.5f, -2.5f); sh.raycastTarget = false;
            var edge = RoundImg(rt, "Edge", Theme.Hex("f4ecd8")); edge.raycastTarget = false;
            var face = RoundImg(rt, "Face", BackColour, 3); K.Place(face.rectTransform, 0, 0, 1, 1, 2.5f); face.raycastTarget = false;
            var lat = K.Raw(face.transform, "Lattice", Shapes.Lattice(), new Color(1, 1, 1, .22f)); K.Place(lat.rectTransform, 0, 0, 1, 1, 3);
            lat.uvRect = new UnityEngine.Rect(0, 0, 2.5f, 3.5f); lat.raycastTarget = false;
            var g = K.Raw(face.transform, "Grunge", Theme.Grunge, new Color(1, 1, 1, .25f)); g.raycastTarget = false;
            var line = RoundImg(face.transform, "Line", new Color(1, 1, 1, .35f), 2); K.Place(line.rectTransform, 0, 0, 1, 1, 3); line.raycastTarget = false;
            var inner = RoundImg(line.transform, "Inner", Color.clear, 2); K.Place(inner.rectTransform, 0, 0, 1, 1, 1);
            line.fillCenter = false;
            return rt;
        }

        void EmptySlot(float x0, float yTop, float w, float h, string mark, Action onTap)
        {
            var rt = Box("Slot", x0, yTop, x0 + w, yTop + h);
            var i = RoundImg(rt, "Fill", new Color(1, 1, 1, .07f));
            var o = RoundImg(rt, "Edge", new Color(1, 1, 1, .22f)); K.Place(o.rectTransform, 0, 0, 1, 1); o.raycastTarget = false;
            var inner = RoundImg(rt, "In", Theme.Hex("12161a")); K.Place(inner.rectTransform, 0, 0, 1, 1, 1.5f); inner.raycastTarget = false;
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
            if (!ok) { Sfx.Play("ui_error"); Toast(why); return; }
            Sfx.Play("card_move");
            if (klondike != null) DrawKlondike(); else if (freecell != null) DrawFreeCell();
            if (tripeaks != null) DrawTriPeaks();
            bool won = (klondike != null && klondike.IsWon) || (freecell != null && freecell.IsWon) || (tripeaks != null && tripeaks.IsWon);
            if (won)
            {
                timerRunning = false; CardDailyWon(); AddFuel(FuelCards);
                Burst("CLEARED!", () => Interstitial(() => { klondike = null; freecell = null; tripeaks = null; GoTab("cards"); }));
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

        void Redraw() { if (klondike != null) DrawKlondike(); else if (freecell != null) DrawFreeCell(); else if (tripeaks != null) DrawTriPeaks(); }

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
            klondike = new Klondike(seed); freecell = null; tripeaks = null; freeUndos = FreeUndosPerGame;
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
                var wr = CardAt(top, X(1), .01f, w, h, false, null);
                Draggable(new List<RectTransform> { wr }, at => KlondikeDrop(Pile.Waste, 0, 0, at, X, w, h), () => klondike != null && klondike.Move(Pile.Waste, 0, 0, Pile.Foundation, 0));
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
                var rects = new List<RectTransform>();
                int hidden = k.Hidden[c], up = col.Count - hidden;
                float hs = h * .22f, us = h * .42f;
                float need = hidden * hs + (up - 1) * us + h;
                if (need > room) { float f = (room - h) / (hidden * hs + (up - 1) * us); hs *= f; us *= f; }
                float y = y0;
                for (int i = 0; i < col.Count; i++)
                {
                    int ii = i;
                    if (i < hidden) { CardBack(X(c), y, w, h); y += hs; continue; }
                    rects.Add(CardAt(col[i], X(c), y, w, h, false, null));
                    y += us;
                }
                for (int i = 0; i < rects.Count; i++)
                {
                    int idx = hidden + i;
                    Draggable(rects.GetRange(i, rects.Count - i), at => KlondikeDrop(Pile.Column, cc, idx, at, X, w, h), () => klondike != null && klondike.Move(Pile.Column, cc, idx, Pile.Foundation, 0));
                }
            }
            if (cardStatus != null) cardStatus.text = "Moves " + k.Moves + " · drag to move · tap: send home · double-tap: all home";
            if (cardBar != null)
                CardButtons(cardBar, k.Undo, () => StartKlondike(DateTime.Now.Ticks), k.CanAutoFinish, () => StartCoroutine(AutoFinish()));
        }

        // ---------- drag and drop (Mike, Dec 2: no tap-to-move) ----------
        // Mike, Dec 5: a tap sends a card up to its foundation when it can go (nowhere else); a double tap sends up
        // every card that can go, one after another.
        void Draggable(List<RectTransform> run, Func<Vector2, bool> drop, Func<bool> toFoundation = null)
        {
            var top = run[0];
            var hit = top.GetComponent<Image>(); if (hit == null) { hit = top.gameObject.AddComponent<Image>(); hit.color = new Color(0, 0, 0, 0); }
            var d = top.gameObject.AddComponent<CardDrag>(); d.board = board; d.run = run; d.onDrop = drop;
            d.onTap = () => CardTapped(toFoundation);
            // Taps on the empty table count towards a double tap too.
            if (board != null && board.GetComponent<CardTableTap>() == null)
            {
                if (board.GetComponent<Graphic>() == null) { var bg = board.gameObject.AddComponent<Image>(); bg.color = new Color(0, 0, 0, 0); }
                board.gameObject.AddComponent<CardTableTap>().onTap = () => CardTapped(null);
            }
        }

        float lastCardTap = -9;

        void CardTapped(Func<bool> toFoundation)
        {
            if (klondike == null && freecell == null) return;
            float now = Time.unscaledTime;
            if (now - lastCardTap < .35f)
            {
                lastCardTap = -9;
                StopCoroutine("AutoFinish");
                StartCoroutine(AutoFinish());
                return;
            }
            lastCardTap = now;
            if (toFoundation != null && toFoundation()) CardMoved(true, null);
        }

        /// <summary>Which column a drop lands on (by the card's centre), or -1.</summary>
        static int DropColumn(Vector2 at, Func<int, float> X, float w, int columns)
        {
            int best = -1; float bestD = w * .9f;
            for (int c = 0; c < columns; c++) { float d = Mathf.Abs(at.x - (X(c) + w / 2)); if (d < bestD) { bestD = d; best = c; } }
            return best;
        }

        bool KlondikeDrop(Pile from, int which, int index, Vector2 at, Func<int, float> X, float w, float h)
        {
            var k = klondike; if (k == null) return false;
            int col = DropColumn(at, X, w, 7);
            if (col < 0) return false;
            bool moved;
            if (at.y < .01f + h + .015f) moved = col >= 3 && k.Move(from, which, index, Pile.Foundation, 0);   // top row: foundations
            else moved = k.Move(from, which, index, Pile.Column, col);
            if (!moved) { Sfx.Play("ui_error"); return false; }
            CardMoved(true, null);
            return true;
        }

        bool FreeCellDrop(Pile from, int which, int index, Vector2 at, Func<int, float> X, float w, float h)
        {
            var f = freecell; if (f == null) return false;
            int col = DropColumn(at, X, w, 8);
            if (col < 0) return false;
            bool moved;
            if (at.y < .01f + h + .015f) moved = col < 4 ? f.Move(from, which, index, Pile.FreeCell, col) : f.Move(from, which, index, Pile.Foundation, 0);
            else moved = f.Move(from, which, index, Pile.Column, col);
            if (!moved)
            {
                Sfx.Play("ui_error");
                if (from == Pile.Column && f.Columns[which].Count - index > f.MaxRun(col)) Toast("Not enough free cells to move that many cards");
                return false;
            }
            CardMoved(true, null);
            return true;
        }

        // ---------- FreeCell ----------
        void StartFreeCell(long seed)
        {
            freecell = new FreeCell(seed); klondike = null; tripeaks = null; freeUndos = FreeUndosPerGame;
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
                else
                {
                    var cr = CardAt(f.Cells[i].Value, X(i), .01f, w, h, false, null);
                    Draggable(new List<RectTransform> { cr }, at => FreeCellDrop(Pile.FreeCell, ii, 0, at, X, w, h), () => freecell != null && freecell.Move(Pile.FreeCell, ii, 0, Pile.Foundation, 0));
                }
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
                var rects = new List<RectTransform>();
                for (int i = 0; i < col.Count; i++) rects.Add(CardAt(col[i], X(c), y0 + i * us, w, h, false, null));
                for (int i = 0; i < col.Count; i++)
                {
                    int ii = i;
                    if (!f.IsRun(cc, ii)) continue;   // only an ordered run can be picked up
                    Draggable(rects.GetRange(i, rects.Count - i), at => FreeCellDrop(Pile.Column, cc, ii, at, X, w, h), () => freecell != null && freecell.Move(Pile.Column, cc, ii, Pile.Foundation, 0));
                }
            }
            int free = 0; foreach (var cell in f.Cells) if (cell == null) free++;
            if (cardStatus != null) cardStatus.text = "Moves " + f.Moves + " · free cells " + free + " · drag to move · tap: send home · double-tap: all home";
            if (cardBar != null)
                CardButtons(cardBar, f.Undo, () => StartFreeCell(DateTime.Now.Ticks), f.CanAutoFinish, () => StartCoroutine(AutoFinish()));
        }

        // ---------- TriPeaks ----------
        void StartTriPeaks(long seed)
        {
            tripeaks = new TriPeaks(seed); klondike = null; freecell = null; freeUndos = FreeUndosPerGame;
            Show(() =>
            {
                CardScreen("TRIPEAKS");
                cardBar = K.Strip(K.Rect((RectTransform)board.parent.parent, "Bar"), false, 52, 4);
                DrawTriPeaks();
            }, "cards");
        }

        void DrawTriPeaks()
        {
            var t = tripeaks; if (t == null || board == null) return;
            K.Clear(board);
            float w = 1f / 10.6f, h = w * 1.4f * CardAspect, x0 = (1 - 10 * w) / 2;
            float[] xs = new float[28];
            for (int i = 18; i < 28; i++) xs[i] = x0 + (i - 18) * w;
            for (int i = 17; i >= 0; i--) { var cov = TriPeaks.CoveredBy(i); xs[i] = (xs[cov[0]] + xs[cov[1]]) / 2; }
            float rowStep = h * .52f, yTop = .04f;
            for (int i = 0; i < 28; i++)
            {
                if (t.Gone[i]) continue;
                int ii = i; float y = yTop + TriPeaks.RowOf(i) * rowStep;
                if (!t.Exposed(i)) { CardBack(xs[i] + w * .04f, y, w * .92f, h); continue; }
                CardAt(t.Board[i], xs[i] + w * .04f, y, w * .92f, h, t.CanPlay(i), () => CardMoved(t.Play(ii), "Needs to be one higher or lower than the pile card"));
            }
            // Deck and pile.
            float by = yTop + 3 * rowStep + h + .08f, bw = w * 1.3f, bh = bw * 1.4f * CardAspect;
            if (t.Stock.Count > 0) { var s = CardBack(.5f - bw - .03f, by, bw, bh); K.Button(s, () => CardMoved(t.Draw(), "No cards left")); }
            else EmptySlot(.5f - bw - .03f, by, bw, bh, "", null);
            CardAt(t.Top, .5f + .03f, by, bw, bh, false, null);
            if (cardStatus != null)
                cardStatus.text = t.CardsLeft + " cards left \u00b7 " + t.Stock.Count + " in the deck \u00b7 streak " + t.Streak + (t.BestStreak > 1 ? " (best " + t.BestStreak + ")" : "");
            if (t.IsStuck && !t.IsWon) Toast("No moves left. Undo, or tap New deal.");
            if (cardBar != null) CardButtons(cardBar, t.Undo, () => StartTriPeaks(DateTime.Now.Ticks), false, null);
        }

        // ---------- Card Games list: a tile per game; tap to pick the daily deal or a random one ----------
        string cardDaily;   // the game whose daily deal is being played, or null for a random deal
        static string TodayKey() { return DateTime.Today.ToString("yyyyMMdd"); }

        void CardDailyWon()
        {
            if (cardDaily == null) return;
            P.RecordCardDaily(cardDaily, TodayKey(), Mathf.Max(1, Mathf.RoundToInt(Time.time - startTime)));
            Save(); cardDaily = null;
        }

        static readonly string[] CardGames = { "golf", "klondike", "freecell", "tripeaks" };
        static readonly string[] CardNames = { "Golf", "Klondike", "FreeCell", "TriPeaks" };
        static readonly string[] CardRules = {
            "Clear all seven columns. Tap a bottom card one higher or lower than the pile card. Aces go on a 2 or a king.",
            "Build the four suits up from ace to king. Columns go down in alternating colours; only a king fills an empty column.",
            "Every card is face up. Park cards in the four free cells while you build each suit up from the ace.",
            "Clear three peaks. Tap an uncovered card one higher or lower than the pile card; K, A and 2 all link. Long runs score streaks." };

        void StartCard(string game, bool daily)
        {
            long today = Daily.DateSeed(DateTime.Today);
            cardDaily = daily ? game : null;
            long seed = daily ? today + Array.IndexOf(CardGames, game) : DateTime.Now.Ticks;
            if (game == "golf") StartGolf(seed); else if (game == "klondike") StartKlondike(seed); else if (game == "tripeaks") StartTriPeaks(seed); else StartFreeCell(seed);
        }

        void PickDeal(int k)
        {
            string game = CardGames[k];
            int done = P.CardDailyTime(game, TodayKey());
            string dailyLabel = done >= 0 ? "DONE TODAY · " + Clock(done) : "DAILY DEAL";
            Dialog(CardNames[k].ToUpperInvariant(), CardRules[k],
                new[] { dailyLabel, "RANDOM DEAL", "CANCEL" },
                new Action[] {
                    () => { if (done >= 0) { Toast("Today's deal is done in " + Clock(done) + ". New deal tomorrow!"); return; } CloseDialog(); StartCard(game, true); },
                    () => { CloseDialog(); StartCard(game, false); },
                    CloseDialog },
                new[] { done >= 0 ? Theme.Hex("3a3640") : Theme.Cards, Theme.News, Theme.Panel });
        }

        void CardsList()
        {
            RectTransform body;
            Titled("Card Games", "Classic solo card games, any time · a new daily deal every day", Theme.Cards, out body);
            var list = ScrollList(body);
            RectTransform row = null;
            // Hearts lives under Friends (it needs other players), not here (Mike, Dec 2 2026).
            for (int k = 0; k < CardGames.Length; k++)
            {
                int kk = k, c = k % 3;
                if (c == 0) row = Row(list, TileRowHeight);
                var cell = K.Rect(row, "Tile"); K.Place(cell, c / 3f, 0, (c + 1) / 3f, 1);
                cell.offsetMin = new Vector2(c == 0 ? 0 : 5, 0); cell.offsetMax = new Vector2(c == 2 ? 0 : -5, 0);
                int done = P.CardDailyTime(CardGames[k], TodayKey());
                GameTile(cell, CardGames[k], CardNames[k], done >= 0 ? "DONE TODAY · " + Clock(done) : "DAILY DEAL READY", Theme.Cards, false, () => PickDeal(kk), done >= 0);
            }
        }
    }
}
