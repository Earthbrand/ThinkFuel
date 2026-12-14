// Boards for Nine Lock (Sudoku-style), Bridges and Circuits, drawn inside the puzzle screen's board.
// Nine Lock uses the tall board (aspect 0.82, like the word games) to fit its number pad.
using System;
using System.Linq;
using ThinkFuel.Core;
using UnityEngine;
using UnityEngine.UI;

namespace ThinkFuel.UI
{
    public partial class App
    {
        static readonly Color[] WireColours = { Theme.Hex("e8402e"), Theme.Hex("2f7dff"), Theme.Hex("3fbf4f"), Theme.Hex("ffcc00"),
                                                Theme.Hex("ff8a1c"), Theme.Hex("d04fd8"), Theme.Hex("2fd6d0"), Theme.Hex("f4efe2") };

        /// <summary>Boards that need a taller frame (a keyboard, number pad or word list under the grid).</summary>
        static bool IsTall(IPuzzle p) { return IsWordGame(p) || p is NineLock; }

        // ================= Nine Lock =================
        void DrawNine(NineLock q)
        {
            float gh = WordAspect, cw = 1f / 9, ch = gh / 9, gap = .006f;
            int sel = q.Selected;
            for (int i = 0; i < 81; i++)
            {
                int r = i / 9, c = i % 9;
                // a wider black gap between the 3 x 3 boxes
                float x0 = c * cw + (c % 3 == 0 ? gap * 2 : gap * .5f), x1 = (c + 1) * cw - (c % 3 == 2 ? gap * 2 : gap * .5f);
                float y0 = r * ch + (r % 3 == 0 ? gap * 2 : gap * .5f), y1 = (r + 1) * ch - (r % 3 == 2 ? gap * 2 : gap * .5f);
                var cell = Box("Cell" + i, x0, y0, x1, y1);
                bool related = sel >= 0 && (sel / 9 == r || sel % 9 == c || (sel / 27 == r / 3 && sel % 9 / 3 == c / 3));
                bool sameNumber = sel >= 0 && q.Cells[sel] != 0 && q.Cells[i] == q.Cells[sel];
                var bg = cell.gameObject.AddComponent<Image>();
                bg.color = i == sel ? Theme.Yellow : sameNumber ? Theme.Hex("6b5a1e") : related ? Theme.Hex("3a3545") : q.Given[i] ? SteelDark : TileGrey;
                if (q.Cells[i] != 0)
                {
                    var ink = i == sel ? Theme.Hex("141414") : q.Clash(i) ? Theme.Hex("ff5a4a") : q.Given[i] ? Theme.Hex("b9b3c4") : Theme.Ink;
                    var t = CellText(cell, q.Cells[i].ToString(), ink, 30); t.raycastTarget = false;
                }
                else if (q.Notes[i] != 0)
                {
                    // Pencil marks: small numbers in a 3 x 3 layout (1 top left ... 9 bottom right).
                    var noteInk = i == sel ? Theme.Hex("141414") : Theme.Hex("c9c2d6");
                    for (int v = 1; v <= 9; v++)
                    {
                        if (!q.HasNote(i, v)) continue;
                        int nr = (v - 1) / 3, nc = (v - 1) % 3;
                        var spot = K.Rect(cell, "Note" + v); K.Place(spot, nc / 3f, 1 - (nr + 1) / 3f, (nc + 1) / 3f, 1 - nr / 3f);
                        var nt = CellText(spot, v.ToString(), noteInk, 13); nt.raycastTarget = false;
                        nt.resizeTextMinSize = 4; nt.verticalOverflow = VerticalWrapMode.Overflow;   // tiny boxes: never hide the mark
                    }
                }
                int ii = i; K.Button(cell, () => TapCell(ii));
            }
            // Number pad: 1-5 and NOTES, then 6-9 and ERASE. In notes mode the numbers pencil in guesses.
            float top = gh + .02f, rowH = (1 - top) / 2f, kw = 1f / 6;
            for (int v = 1; v <= 9; v++)
            {
                int row = (v - 1) / 5, col = (v - 1) % 5, vv = v;
                bool used = NineAllPlaced(q, v);   // all nine placed: greyed out (erasing a square still works)
                var fill = used ? Theme.Hex("2a2830") : q.NoteMode ? Theme.Hex("5b5470") : Theme.Puzzles;
                KeyButton(v.ToString(), col * kw, top + row * rowH, (col + 1) * kw, top + (row + 1) * rowH, fill, () => NinePut(vv), q.NoteMode ? 20 : 26);
            }
            KeyButton(q.NoteMode ? "NOTES ON" : "NOTES", 5 * kw, top, 1, top + rowH, q.NoteMode ? Theme.Yellow : KeyBlank,
                () => { q.NoteMode = !q.NoteMode; DrawBoard(); }, 14);
            KeyButton("ERASE", 4 * kw, top + rowH, 1, 1, KeyBlank, () => NinePut(0), 16);
        }

        void NinePut(int v)
        {
            var q = playing as NineLock; if (q == null) return;
            if (q.Selected < 0) { Toast("Tap a square first"); return; }
            if (q.NoteMode && v > 0)
            {
                if (q.Given[q.Selected] || q.Cells[q.Selected] != 0) { Toast("Notes go in empty squares"); return; }
                if (q.ToggleNote(v)) DrawBoard();
                return;
            }
            if (v > 0 && NineAllPlaced(q, v) && q.Cells[q.Selected] != v) { Toast("All nine " + v + "s are placed"); return; }
            if (q.Put(v)) { wrong.Clear(); DrawBoard(); if (q.IsSolved()) Solved(); }
        }

        static bool NineAllPlaced(NineLock q, int v) { int n = 0; foreach (var c in q.Cells) if (c == v) n++; return n >= 9; }

        // ================= Bridges =================
        int bridgeFrom = -1, bridgeTo = -1, bridgeTap = -1;

        void DrawBridges(Bridges b)
        {
            int n = b.Size; float w = 1f / n;
            // Water (Mike, Dec 5 2026: not plain black): sea blue with the comic grunge over it, then a grid of dots
            // so straight lines are easy to judge.
            var water = Fill("Water", 0, 0, 1, 1, Theme.Hex("1f5a78")); water.raycastTarget = false;
            var grit = K.Raw(water.transform, "Grunge", Theme.Grunge, new Color(1, 1, 1, .22f)); grit.raycastTarget = false;
            for (int i = 0; i < n * n; i++)
            {
                if (b.Islands.ContainsKey(i)) continue;
                float cx = (i % n + .5f) * w, cy = (i / n + .5f) * w, d = w * .08f;
                var dot = Fill("Dot" + i, cx - d, cy - d, cx + d, cy + d, new Color(1, 1, 1, .22f)); dot.raycastTarget = false;
            }
            // Bridges, under the islands.
            foreach (var kv in b.Built)
            {
                int a = Bridges.A(kv.Key), c = Bridges.B(kv.Key);
                bool across = a / n == c / n; float th = w * .09f, off = kv.Value == 2 ? w * .12f : 0;
                for (int k = 0; k < kv.Value; k++)
                {
                    float shift = kv.Value == 2 ? (k == 0 ? -off : off) : 0;
                    float ax = (a % n + .5f) * w, ay = (a / n + .5f) * w, cx = (c % n + .5f) * w, cy = (c / n + .5f) * w;
                    if (across) Fill("Bridge", Math.Min(ax, cx), ay + shift - th / 2, Math.Max(ax, cx), ay + shift + th / 2, Theme.Hex("d9c9a0"));
                    else Fill("Bridge", ax + shift - th / 2, Math.Min(ay, cy), ax + shift + th / 2, Math.Max(ay, cy), Theme.Hex("d9c9a0"));
                }
            }
            // Islands: number in a disc; green when it has exactly enough bridges, red when too many.
            foreach (var kv in b.Islands)
            {
                int i = kv.Key, have = b.Count(i);
                float cx = (i % n + .5f) * w, cy = (i / n + .5f) * w, rad = w * .44f;
                var cell = Box("Cell" + i, cx - rad, cy - rad, cx + rad, cy + rad);
                // Mike, Dec 5 2026: a finished island has to stand out, so it turns solid green (too many: solid red).
                bool full = have == kv.Value, over = have > kv.Value;
                var ring = K.Raw(cell, "Ring", Theme.Circle, full ? Theme.Hex("173d14") : over ? Theme.Hex("5a0010") : Color.black);
                var fillCol = i == bridgeFrom ? Theme.Yellow : full ? Theme.Hex("3fae3a") : over ? Theme.Hex("d01a2e") : Theme.Hex("efe3c8");
                var disc = K.Raw(cell, "Disc", Theme.Circle, fillCol); K.Place(disc.rectTransform, 0, 0, 1, 1, n >= 12 ? 2.5f : 4);
                var t = CellText(cell, kv.Value.ToString(), (full || over) && i != bridgeFrom ? Color.white : Theme.Hex("141414"), 30); t.raycastTarget = false;
                ring.raycastTarget = disc.raycastTarget = false;
            }
            BoardDrag(n, 0, 0, .5f, BridgeInput, 1, 1, BridgeUp);
        }

        void BridgeInput(int cell, bool down)
        {
            var b = playing as Bridges; if (b == null) return;
            if (down) { bridgeFrom = b.Islands.ContainsKey(cell) ? cell : -1; bridgeTap = bridgeFrom < 0 ? cell : -1; bridgeTo = cell; DrawBoard(); }
            else bridgeTo = cell;
        }

        void BridgeUp()
        {
            var b = playing as Bridges; if (b == null) return;
            if (bridgeFrom < 0)
            {
                // A tap on water: if a bridge runs through that square, take it away (Mike, Dec 5 2026).
                int tap = bridgeTap; bridgeTap = -1;
                if (tap >= 0 && bridgeTo == tap)
                {
                    long hit = BridgeAt(b, tap);
                    if (hit >= 0) { b.Built.Remove(hit); wrong.Clear(); DrawBoard(); Sfx.Play("piece_place"); }
                }
                return;
            }
            int n = b.Size, a = bridgeFrom, to = bridgeTo; bridgeFrom = -1;
            if (to < 0 || to == a) { DrawBoard(); return; }
            // Drag towards an island: the direction of the drag picks the first island that way.
            int dr = to / n - a / n, dc = to % n - a % n;
            int d = Math.Abs(dr) >= Math.Abs(dc) ? (dr < 0 ? 0 : 1) : (dc < 0 ? 2 : 3);
            int target = b.Neighbour(a, d);
            if (target < 0) { Toast("No island that way"); DrawBoard(); return; }
            var err = b.Connect(a, target);
            if (err != null) Toast(err);
            wrong.Clear(); DrawBoard();
            if (b.IsSolved()) Solved();
        }

        /// <summary>The bridge (pair key) that crosses this water square, or -1.</summary>
        static long BridgeAt(Bridges b, int cell)
        {
            int n = b.Size, r = cell / n, c = cell % n;
            foreach (var kv in b.Built)
            {
                int a = Bridges.A(kv.Key), z = Bridges.B(kv.Key);
                if (a / n == z / n) { if (r == a / n && c > Math.Min(a % n, z % n) && c < Math.Max(a % n, z % n)) return kv.Key; }
                else if (c == a % n && r > Math.Min(a / n, z / n) && r < Math.Max(a / n, z / n)) return kv.Key;
            }
            return -1;
        }

        // ================= Circuits =================
        void DrawCircuits(Circuits c)
        {
            int n = c.Size; float w = 1f / n;
            for (int i = 0; i < n * n; i++)
            {
                var cell = Box("Cell" + i, (i % n) * w + .004f, (i / n) * w + .004f, (i % n + 1) * w - .004f, (i / n + 1) * w - .004f);
                int o = c.Owner(i);
                var bg = cell.gameObject.AddComponent<Image>(); bg.raycastTarget = false;
                bg.color = o >= 0 ? Color.Lerp(TileGrey, WireColours[o % WireColours.Length], .28f) : TileGrey;
            }
            // Wires: thick bars from square centre to square centre.
            for (int k = 0; k < c.Pairs; k++)
            {
                var wire = c.Wires[k]; var col = WireColours[k % WireColours.Length]; float th = w * .3f;
                for (int x = 0; x < wire.Count; x++)
                {
                    float cx = (wire[x] % n + .5f) * w, cy = (wire[x] / n + .5f) * w;
                    Fill("Joint", cx - th / 2, cy - th / 2, cx + th / 2, cy + th / 2, col);
                    if (x == 0) continue;
                    float px = (wire[x - 1] % n + .5f) * w, py = (wire[x - 1] / n + .5f) * w;
                    Fill("Wire", Math.Min(px, cx) - th / 2, Math.Min(py, cy) - th / 2, Math.Max(px, cx) + th / 2, Math.Max(py, cy) + th / 2, col);
                }
            }
            // Terminals: a big disc in the pair's colour, ringed in black, with a bright core once connected.
            for (int i = 0; i < n * n; i++)
            {
                int k = c.Terminal[i]; if (k < 0) continue;
                float cx = (i % n + .5f) * w, cy = (i / n + .5f) * w, rad = w * .36f;
                var t = Box("Terminal" + i, cx - rad, cy - rad, cx + rad, cy + rad);
                var ring = K.Raw(t, "Ring", Theme.Circle, Color.black); ring.raycastTarget = false;
                var disc = K.Raw(t, "Disc", Theme.Circle, WireColours[k % WireColours.Length]); K.Place(disc.rectTransform, 0, 0, 1, 1, 3); disc.raycastTarget = false;
                if (c.Complete(k)) { var core = K.Raw(t, "Lit", Theme.Circle, new Color(1, 1, 1, .7f)); K.Place(core.rectTransform, .32f, .32f, .68f, .68f); core.raycastTarget = false; }
            }
            BoardDrag(n, 0, 0, .38f, CircuitInput, 1, 1, () => { var cc = playing as Circuits; if (cc != null) cc.Drawing = -1; });
        }

        void CircuitInput(int cell, bool down)
        {
            var c = playing as Circuits; if (c == null) return;
            bool changed;
            if (down) changed = c.Press(cell);
            else
            {
                // A fast swipe can skip squares: step towards the finger one square at a time.
                changed = false; int n = c.Size;
                for (int guard = 0; guard < 2 * n && c.Drawing >= 0; guard++)
                {
                    var wire = c.Wires[c.Drawing]; if (wire.Count == 0) break;
                    int head = wire[wire.Count - 1]; if (head == cell) break;
                    if (wire.Contains(cell)) { changed |= c.DragTo(cell); break; }
                    int dr = cell / n - head / n, dc = cell % n - head % n;
                    int next = Math.Abs(dr) >= Math.Abs(dc) ? head + Math.Sign(dr) * n : head + Math.Sign(dc);
                    if (!c.DragTo(next)) break;
                    changed = true;
                }
            }
            if (!changed) return;
            wrong.Clear(); DrawBoard();
            if (c.IsSolved()) Solved();
        }
    }
}
