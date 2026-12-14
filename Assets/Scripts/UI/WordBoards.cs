// Boards for the word games (Word Search, Five Letters, Word Hive), drawn inside the puzzle screen's board.
// Word boards are taller than wide (aspect 0.82, set in StartPuzzle), so heights below are fractions of the
// board's height and widths fractions of its width.
using System;
using System.Linq;
using ThinkFuel.Core;
using UnityEngine;
using UnityEngine.UI;

namespace ThinkFuel.UI
{
    public partial class App
    {
        int wordSel = -1, wordEnd = -1;  // Word Search: where the drag started and where the finger is now
        static Texture2D hexTex;
        const float WordAspect = .82f;    // board width / height for word games
        static readonly Color Green = Theme.Hex("4a8f3a"), Amber = Theme.Hex("c9a227"), Slate = Theme.Hex("3a3742"),
                              KeyBlank = Theme.Hex("5a5763"), TileGrey = Theme.Hex("2a2730");
        static readonly Color[] FoundColours = { Theme.Hex("2f7d6d"), Theme.Hex("8d3b72"), Theme.Hex("3c5fa8"), Theme.Hex("a5561e"),
                                                 Theme.Hex("6a7d22"), Theme.Hex("7b3fa6"), Theme.Hex("a8333b"), Theme.Hex("2c7ea8") };

        static bool IsWordGame(IPuzzle p) { return p is WordSearch || p is FiveLetters || p is WordHive || p is Crossword || p is Scramble || p is FourGroups; }

        // ================= Word Search =================
        void DrawSearch(WordSearch s)
        {
            int n = s.N; float gh = WordAspect; // the grid is square: as tall as the board is wide
            var sel = wordSel >= 0 ? s.Line(wordSel, wordEnd) : null;
            for (int i = 0; i < n * n; i++)
            {
                int r = i / n, c = i % n;
                var cell = Box("Cell" + i, c / (float)n, r * gh / n, (c + 1) / (float)n, (r + 1) * gh / n);
                bool selected = sel != null && sel.Contains(i);
                int owner = -1;
                for (int w = 0; w < s.Words.Count && owner < 0; w++) if (s.Found.Contains(s.Words[w]) && s.Where[s.Words[w]].Contains(i)) owner = w;
                var bg = cell.gameObject.AddComponent<Image>(); bg.raycastTarget = false;
                bg.color = selected ? Theme.Yellow : owner >= 0 ? FoundColours[owner % FoundColours.Length] : TileGrey;
                var inset = K.Rect(cell, "In"); K.Place(inset, 0, 0, 1, 1, 1.5f);
                var ink = K.Img(inset, "Edge", new Color(0, 0, 0, .35f)); ink.raycastTarget = false;
                var face = K.Img(inset, "Face", bg.color); face.raycastTarget = false; K.Place(face.rectTransform, 0, .08f, .94f, 1);
                var t = CellText(cell, s.Letters[i].ToString(), selected ? Theme.Hex("141414") : Theme.Ink, 24);
                t.raycastTarget = false;
            }
            // Theme and the word list under the grid.
            var theme = K.Inked(K.Label(Box("Theme", 0, gh + .012f, 1, gh + .052f), "THEME: " + s.Theme + "   " + s.Found.Count + "/" + s.Words.Count,
                Theme.Display, 20, Theme.Yellow, TextAnchor.MiddleLeft, true), 1.5f, null, false);
            theme.raycastTarget = false;
            float top = gh + .06f, rowH = (1 - top) / 2f;
            for (int w = 0; w < s.Words.Count; w++)
            {
                int col = w % 4, row = w / 4; bool f = s.Found.Contains(s.Words[w]);
                var rt = Box("Word" + w, col / 4f, top + row * rowH, (col + 1) / 4f, top + (row + 1) * rowH);
                var lbl = K.Label(rt, s.Words[w], Theme.Grid, 14, f ? new Color(.67f, .64f, .73f, .45f) : Theme.Ink, TextAnchor.MiddleCenter, true);
                lbl.raycastTarget = false; K.Place(lbl.rectTransform, .05f, 0, .95f, 1);   // a gap between neighbouring words
                if (f) { var strike = K.Img(rt, "Strike", FoundColours[w % FoundColours.Length]); strike.raycastTarget = false; K.Place(strike.rectTransform, .08f, .46f, .92f, .54f); }
            }
            BoardDrag(n, 0, 0, .5f, SearchInput, 1, gh, SearchUp);
        }

        void SearchInput(int cell, bool down)
        {
            if (!(playing is WordSearch)) return;
            if (down) wordSel = cell;
            if (wordSel < 0) return;
            wordEnd = cell; DrawBoard();
        }

        void SearchUp()
        {
            var s = playing as WordSearch; if (s == null || wordSel < 0) return;
            var w = s.Select(wordSel, wordEnd); wordSel = wordEnd = -1;
            if (w != null && !s.IsSolved()) Sfx.Play("word_found");
            DrawBoard();
            if (w != null && s.IsSolved()) Solved();
        }

        // ================= Five Letters =================
        static readonly string[] KeyRows = { "QWERTYUIOP", "ASDFGHJKL", "ZXCVBNM" };

        void DrawFive(FiveLetters f)
        {
            const float gridTop = .05f, gridBottom = .63f;
            float rowH = (gridBottom - gridTop) / FiveLetters.Rows;
            // No limit on guesses: after six rows the board scrolls so the newest guesses and the typing row show.
            int first = Math.Max(0, f.Guesses.Count + (f.IsSolved() ? 0 : 1) - FiveLetters.Rows);
            float tileW = rowH / WordAspect;                       // square tiles, as a fraction of the width
            float left = .5f - tileW * FiveLetters.Len / 2f;
            // Letters revealed by hints, above their columns.
            for (int c = 0; c < FiveLetters.Len; c++)
                if (f.HintLetters[c] != '\0')
                {
                    var hl = CellText(Box("Hint" + c, left + c * tileW, 0, left + (c + 1) * tileW, gridTop - .006f), f.HintLetters[c].ToString(), HintColour, 20);
                    hl.raycastTarget = false;
                }
            for (int g = first; g < first + FiveLetters.Rows; g++)
                for (int c = 0; c < FiveLetters.Len; c++)
                {
                    string letter = ""; Color fill = TileGrey; bool typing = false;
                    if (g < f.Guesses.Count) { letter = f.Guesses[g][c].ToString(); fill = f.Marks[g][c] == 2 ? Green : f.Marks[g][c] == 1 ? Amber : Slate; }
                    else if (g == f.Guesses.Count) { if (f.Slots[c] != '\0') letter = f.Slots[c].ToString(); typing = true; }
                    int vr = g - first; var cell = Box("Cell" + (g * 5 + c), left + c * tileW, gridTop + vr * rowH, left + (c + 1) * tileW, gridTop + (vr + 1) * rowH);
                    var edge = cell.gameObject.AddComponent<Image>(); edge.raycastTarget = false;
                    bool here = typing && c == f.Cursor && !f.IsSolved();
                    edge.color = here ? Theme.Yellow : typing ? Theme.Ink : Color.black;
                    var face = K.Img(cell, "Face", fill); face.raycastTarget = false; K.Place(face.rectTransform, 0, 0, 1, 1, here ? 5 : 3);
                    if (letter != "") { var t = CellText(cell, letter, Theme.Ink, 30); t.raycastTarget = false; }
                    if (typing && !f.IsSolved())
                    {
                        // Tap a square of the typing row: clears its letter and puts the cursor there.
                        int cc = c; edge.raycastTarget = true; K.Button(cell, () => { f.TapSlot(cc); Sfx.Play("key_press"); DrawBoard(); });
                    }
                }
            // On-screen keyboard.
            const float kTop = .66f; float kRow = (1 - kTop) / 3f;
            for (int r = 0; r < 3; r++)
            {
                string keys = KeyRows[r]; float kw = .1f;
                float x = r == 2 ? .15f : .5f - keys.Length * kw / 2f;
                for (int k = 0; k < keys.Length; k++) FiveKey(f, keys[k], x + k * kw, kTop + r * kRow, x + (k + 1) * kw, kTop + (r + 1) * kRow);
            }
            KeyButton("ENTER", 0, kTop + 2 * kRow, .15f, 1, Theme.Pow, FiveEnter, 14);
            KeyButton("DEL", .85f, kTop + 2 * kRow, 1, 1, KeyBlank, () => { f.Back(); DrawBoard(); }, 15);
        }

        void FiveKey(FiveLetters f, char c, float x0, float y0, float x1, float y1)
        {
            int st = f.KeyState(c);
            var col = st == 2 ? Green : st == 1 ? Amber : st == 0 ? Theme.Hex("1d1b22") : KeyBlank;
            KeyButton(c.ToString(), x0, y0, x1, y1, col, () => { f.Type(c); DrawBoard(); }, 20);
        }

        void KeyButton(string label, float x0, float y0, float x1, float y1, Color fill, Action onTap, int size)
        {
            var rt = Box("Key" + label, x0, y0, x1, y1);
            var inner = K.Rect(rt, "In"); K.Place(inner, 0, 0, 1, 1, 2.5f);
            var bg = inner.gameObject.AddComponent<Image>(); bg.color = fill;
            var shade = K.Img(inner, "Shade", new Color(0, 0, 0, .25f)); shade.raycastTarget = false; K.Place(shade.rectTransform, 0, 0, 1, .12f);
            var t = CellText(inner, label, Theme.Ink, size); t.raycastTarget = false;
            var b = inner.gameObject.AddComponent<Button>(); b.targetGraphic = bg; b.onClick.AddListener(() => { Sfx.Play("key_press"); onTap(); });
        }

        void FiveEnter()
        {
            var f = playing as FiveLetters; if (f == null) return;
            var err = f.Enter();
            if (err != null) { Sfx.Play("ui_error"); Toast(err); return; }
            if (!f.IsSolved()) Sfx.Play("piece_place");
            DrawBoard();
            if (f.IsSolved()) Solved();

        }

        // ================= Word Hive =================
        void DrawHive(WordHive h)
        {
            // Score, goal and a progress bar.
            var score = K.Inked(K.Label(Box("Score", 0, 0, 1, .06f), "SCORE " + h.Score + "   GOAL " + h.Goal + "   WORDS " + h.Found.Count,
                Theme.Display, 22, Theme.Yellow, TextAnchor.MiddleCenter, true), 1.5f, null, false);
            score.raycastTarget = false;
            Fill("BarBack", .05f, .07f, .95f, .095f, Slate);
            Fill("Bar", .05f, .07f, .05f + .9f * Mathf.Clamp01(h.Score / (float)Math.Max(1, h.Goal)), .095f, Theme.Yellow);

            // The word being typed: the centre letter in yellow.
            var typed = h.Typing.Length == 0 ? "" : string.Concat(h.Typing.Select(ch => ch == h.Centre ? "<color=#ffcc00>" + ch + "</color>" : ch.ToString()));
            var tt = K.Inked(K.Label(Box("Typed", 0, .11f, 1, .2f), typed, Theme.Grid, 30, Theme.Ink, TextAnchor.MiddleCenter, true), 2, null, false);
            tt.supportRichText = true; tt.raycastTarget = false;

            // The hive: centre plus six around it (pointy-top hexagons).
            if (hexTex == null)
            {
                var pts = new Vector2[6];
                for (int k = 0; k < 6; k++) { float a = Mathf.PI / 2 + k * Mathf.PI / 3; pts[k] = new Vector2(.5f + .48f * Mathf.Cos(a), .5f + .48f * Mathf.Sin(a)); }
                hexTex = Shapes.Polygon(128, pts);
            }
            // hexW: box width (fraction of board width); the box is square on screen, so its height fraction is hexW * WordAspect.
            float cx = .5f, cy = .42f, hexW = .2f, hexH = hexW * WordAspect, dist = hexW * .9f;
            HexKey(h.Centre, cx, cy, hexW, hexH, Theme.Yellow, Theme.Hex("141414"));
            for (int k = 0; k < 6; k++)
            {
                float a = k * Mathf.PI / 3; // pointy-top hexagons touch edge to edge at 0, 60, 120... degrees
                HexKey(h.Outer[k], cx + dist * Mathf.Cos(a), cy - dist * Mathf.Sin(a) * WordAspect, hexW, hexH, Theme.Hex("d8ccb0"), Theme.Hex("141414"));
            }

            // Delete | Shuffle | Enter
            KeyButton("DELETE", .02f, .66f, .34f, .74f, KeyBlank, () => { h.Back(); DrawBoard(); }, 17);
            KeyButton("SHUFFLE", .36f, .66f, .64f, .74f, Theme.Words, () => { h.Shuffle(new Rng(DateTime.Now.Ticks)); DrawBoard(); }, 17);
            KeyButton("ENTER", .66f, .66f, .98f, .74f, Theme.Pow, HiveEnter, 17);

            // Words found so far, then any hints ("TR...").
            var list = h.Found.Count == 0 ? "No words yet. Every word uses the yellow letter." : string.Join(", ", h.Found.ToArray());
            if (h.HintsShown.Count > 0) list += "\n<color=#7cff4f>Hints: " + string.Join(", ", h.HintsShown.ToArray()) + "</color>";
            var lt = K.Label(Box("Found", .02f, .77f, .98f, 1), list, Theme.Body, 17, Theme.Ink, TextAnchor.UpperLeft, true);
            lt.supportRichText = true; lt.raycastTarget = false;
        }

        /// <summary>A hexagon letter key centred at (x, y from the top), w and h as fractions of the board.</summary>
        void HexKey(char c, float x, float y, float w, float h, Color fill, Color ink)
        {
            var rt = Box("Hex" + c, x - w / 2, y - h / 2, x + w / 2, y + h / 2);
            var shadow = K.Raw(rt, "Shadow", hexTex, new Color(0, 0, 0, .6f)); K.Place(shadow.rectTransform, .03f, -.04f, 1.03f, .96f);
            var face = K.Raw(rt, "Face", hexTex, fill); face.raycastTarget = true;
            var t = CellText(rt, c.ToString(), ink, 34); t.raycastTarget = false;
            var b = rt.gameObject.AddComponent<Button>(); b.targetGraphic = face; b.transition = Selectable.Transition.ColorTint;
            b.onClick.AddListener(() => { Sfx.Play("key_press"); var hv = playing as WordHive; if (hv != null) { hv.Type(c); DrawBoard(); } });
        }

        void HiveEnter()
        {
            var h = playing as WordHive; if (h == null) return;
            var typed = h.Typing;
            var err = h.Enter();
            if (err != null) { Sfx.Play("ui_error"); Toast(err); }
            else { if (!h.IsSolved()) Sfx.Play("word_found"); Toast(h.IsPangram(typed) ? "ALL SEVEN! +" + h.Points(typed) : "+" + h.Points(typed)); }
            DrawBoard();
            if (h.IsSolved()) Solved();
        }

        // ================= shared =================
        /// <summary>A PC keyboard works too (handy in the Unity editor).</summary>
        void WordKeys()
        {
            if (dialog != null || string.IsNullOrEmpty(Input.inputString)) return;
            var nine = playing as NineLock;
            if (nine != null)
            {
                foreach (char ch in Input.inputString)
                {
                    if (ch >= '1' && ch <= '9') NinePut(ch - '0');
                    else if (ch == '\b' || ch == '0') NinePut(0);
                    else if (ch == 'n' || ch == 'N') { nine.NoteMode = !nine.NoteMode; DrawBoard(); }   // N toggles notes
                }
                return;
            }
            var sc = playing as Scramble;
            if (sc != null) { ScrambleKeys(sc); return; }
            var cw = playing as Crossword;
            if (cw != null)
            {
                foreach (char ch in Input.inputString)
                {
                    if (ch == '\b') { cw.Back(); DrawBoard(); }
                    else if (ch == '\n' || ch == '\r' || ch == '\t') { cw.NextWord(); DrawBoard(); }
                    else if (ch == ' ') { cw.Tap(cw.Cursor); DrawBoard(); }
                    else if (char.IsLetter(ch)) { CrossType(char.ToUpperInvariant(ch)); if (playing != cw) return; }
                }
                return;
            }
            var f = playing as FiveLetters; var h = playing as WordHive;
            if (f == null && h == null) return;
            foreach (char ch in Input.inputString)
            {
                if (ch == '\b') { if (f != null) f.Back(); else h.Back(); }
                else if (ch == '\n' || ch == '\r') { if (f != null) { FiveEnter(); return; } HiveEnter(); return; }
                else if (char.IsLetter(ch)) { char u = char.ToUpperInvariant(ch); if (f != null) f.Type(u); else if (h.Centre == u || h.Outer.Contains(u)) h.Type(u); }
            }
            DrawBoard();
        }

        /// <summary>A puzzle that ended without a solve (Five Letters out of tries): no points; a daily one counts as played.</summary>
        void PuzzleLost(string title, string message)
        {
            playing = null; timerRunning = false;
            if (playingDaily) { P.RecordDaily(playingIndex, Daily.TypesFor(DateTime.Today)[playingIndex], 0, true); Save(); }
            string tab = playingTab;
            Dialog(title, message, new[] { "BACK" }, new Action[] { () => { CloseDialog(); GoTab(tab); } }, new[] { Theme.Panel });
        }
    }
}
