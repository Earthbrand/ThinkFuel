// Crossword board: the grid at the top, the current clue under it (with arrows to step through the clues),
// and an on-screen keyboard. Word boards are taller than wide (WordAspect), so heights are fractions of
// the board's height and widths fractions of its width.
using System;
using System.Linq;
using ThinkFuel.Core;
using UnityEngine;
using UnityEngine.UI;

namespace ThinkFuel.UI
{
    public partial class App
    {
        static readonly Color CrossWord = Theme.Hex("f3dc84"), CrossCursor = Theme.Hex("ffb800"), CrossBlock = Theme.Hex("141317");

        void DrawCross(Crossword x)
        {
            int n = x.N;
            const float gh = .6f;                       // grid height (fraction of the board)
            float gw = gh / WordAspect, gx = (1 - gw) / 2;
            var cur = x.Current;
            Fill("GridBack", gx - .006f, -.005f, gx + gw + .006f, gh + .005f, Color.black);
            for (int i = 0; i < n * n; i++)
            {
                if (!x.IsLetter(i)) { GridCell(i, n, CrossBlock, gx, 0, gx + gw, gh, false); continue; }
                var bg = i == x.Cursor ? CrossCursor : cur != null && cur.Cells.Contains(i) ? CrossWord : Cell;
                var rt = GridCell(i, n, bg, gx, 0, gx + gw, gh, true);
                if (x.Numbers[i] > 0)
                {
                    var num = K.Label(rt, x.Numbers[i].ToString(), Theme.Body, 11, Theme.Hex("3a3640"), TextAnchor.UpperLeft, true);
                    K.Place(num.rectTransform, .06f, .55f, .6f, .97f); num.resizeTextMinSize = 3; num.raycastTarget = false;
                }
                if (x.Cells[i] != '\0')
                {
                    var t = CellText(rt, x.Cells[i].ToString(), x.Revealed.Contains(i) ? Theme.Hex("1f6f2a") : Theme.Hex("141414"), 26);
                    K.Place(t.rectTransform, 0, 0, 1, .86f); t.raycastTarget = false;
                }
            }

            // The clue bar: ‹ clue ›. Tapping the clue switches between across and down.
            const float cTop = .62f, cBottom = .715f;
            KeyButton("‹", 0, cTop, .11f, cBottom, KeyBlank, () => { x.PrevWord(); wrong.Clear(); DrawBoard(); }, 26);
            KeyButton("›", .89f, cTop, 1, cBottom, KeyBlank, () => { x.NextWord(); wrong.Clear(); DrawBoard(); }, 26);
            var bar = Box("Clue", .115f, cTop, .885f, cBottom);
            var barBg = K.Img(bar, "Back", Theme.Words); barBg.raycastTarget = true;
            if (cur != null)
            {
                var label = K.Label(bar, "<b>" + cur.Label + "</b>   " + cur.Clue, Theme.Body, 18, Theme.Ink, TextAnchor.MiddleLeft, true);
                label.supportRichText = true; label.raycastTarget = false; K.Place(label.rectTransform, .03f, .04f, .97f, .96f);
            }
            K.Button(bar, () => { x.Tap(x.Cursor); DrawBoard(); });

            // Keyboard: QWERTY with DEL; the bottom-left key switches direction.
            const float kTop = .73f; float kRow = (1 - kTop) / 3f;
            for (int r = 0; r < 3; r++)
            {
                string keys = KeyRows[r]; float kw = .1f;
                float x0 = r == 2 ? .15f : .5f - keys.Length * kw / 2f;
                for (int k = 0; k < keys.Length; k++)
                {
                    char ch = keys[k];
                    KeyButton(ch.ToString(), x0 + k * kw, kTop + r * kRow, x0 + (k + 1) * kw, kTop + (r + 1) * kRow, KeyBlank, () => CrossType(ch), 20);
                }
            }
            KeyButton(x.Across ? "DOWN" : "ACROSS", 0, kTop + 2 * kRow, .15f, 1, Theme.Words, () => { x.Tap(x.Cursor); DrawBoard(); }, 12);
            KeyButton("DEL", .85f, kTop + 2 * kRow, 1, 1, KeyBlank, () => { x.Back(); wrong.Remove(x.Cursor); DrawBoard(); }, 15);
        }

        void CrossType(char ch)
        {
            var x = playing as Crossword; if (x == null) return;
            wrong.Remove(x.Cursor);
            x.Type(ch); DrawBoard();
            if (x.IsSolved()) Solved();
            else if (x.Cells.Where((c, i) => x.IsLetter(i)).All(c => c != '\0')) { Sfx.Play("ui_error"); Toast("Something's not right yet. Try CHECK."); }
        }
    }
}
