// Boards for Scramble and Four Groups (the word games that replaced Word Hive, Dec 2026).
// Word boards are taller than wide (WordAspect): heights are fractions of the board's height, widths of its width.
using System;
using System.Linq;
using ThinkFuel.Core;
using UnityEngine;
using UnityEngine.UI;

namespace ThinkFuel.UI
{
    public partial class App
    {
        static readonly Color ScrambleDone = Theme.Hex("4a8f3a"), ScrambleWrong = Theme.Hex("8f2a2a"), ScrambleActive = Theme.Hex("f2c230");
        /// <summary>Four Groups colours by difficulty: yellow, green, blue, purple.</summary>
        static readonly Color[] GroupColours = { Theme.Hex("f2c230"), Theme.Hex("6aa84f"), Theme.Hex("4a78c8"), Theme.Hex("9b59b6") };

        // ================= Scramble =================
        void DrawScramble(Scramble s)
        {
            var th = K.Inked(K.Label(Box("Theme", 0, 0, 1, .055f), "THEME: " + s.Theme, Theme.Display, 22, Theme.Yellow, TextAnchor.MiddleCenter, true), 1.5f, null, false);
            th.raycastTarget = false;
            const float top = .07f; float block = (1 - top) / Scramble.Count;
            float slotH = block * .46f, tileH = block * .41f;
            for (int k = 0; k < Scramble.Count; k++)
            {
                int kk = k; string w = s.Answers[k]; int n = w.Length;
                float y0 = top + k * block;
                // The row's frame (named Cell k so hint marks land on it).
                var frame = Box("Cell" + k, 0, y0, 1, y0 + block - .008f);
                var fbg = frame.gameObject.AddComponent<Image>();
                fbg.color = s.Done[k] ? Theme.Hex("1d2a1a") : k == s.Active ? Theme.Hex("2c2834") : Theme.Hex("17161c");
                K.Button(frame, () => { s.Tap(kk); DrawBoard(); });
                float tw = Math.Min(slotH / WordAspect, .9f / n), left = .5f - tw * n / 2f;
                // Answer squares.
                for (int j = 0; j < n; j++)
                {
                    int jj = j, t = s.Placed[k][j];
                    var sq = Box("Slot" + k + "_" + j, left + j * tw + .004f, y0 + .006f, left + (j + 1) * tw - .004f, y0 + .006f + slotH);
                    var bg = sq.gameObject.AddComponent<Image>();
                    // Empty squares are a clear lighter grey; the next square of the active word is lit up.
                    bg.color = s.Done[k] ? ScrambleDone : s.FullWrong(k) ? ScrambleWrong : t >= 0 ? Theme.Hex("f6f1e4") : Theme.Hex("5c5670");
                    if (k == s.Active && !s.Done[k] && t < 0 && j == Array.IndexOf(s.Placed[k], -1)) bg.color = Theme.Hex("a99be0");
                    if (t >= 0)
                    {
                        var txt = CellText(sq, s.Letters[k][t].ToString(), s.Done[k] || s.FullWrong(k) ? Theme.Ink : Theme.Hex("141414"), 26);
                        txt.raycastTarget = false;
                        if (s.Revealed.Contains(k + ":" + j)) txt.color = s.Done[k] ? Theme.Ink : Theme.Hex("1f6f2a");
                    }
                    if (!s.Done[k]) K.Button(sq, () => { s.TapSlot(kk, jj); Sfx.Play("key_press"); DrawBoard(); });
                }
                // The scrambled letters (hidden once the word is done).
                if (s.Done[k]) continue;
                float ttw = Math.Min(tileH / WordAspect, .9f / n), tleft = .5f - ttw * n / 2f, ty = y0 + .012f + slotH;
                for (int t = 0; t < n; t++)
                {
                    int tt = t; bool used = s.TileUsed(k, t);
                    var tile = Box("Tile" + k + "_" + t, tleft + t * ttw + .006f, ty, tleft + (t + 1) * ttw - .006f, ty + tileH);
                    var tb = tile.gameObject.AddComponent<Image>();
                    tb.color = used ? Theme.Hex("221f28") : k == s.Active ? ScrambleActive : Theme.Hex("8a8496");
                    if (!used)
                    {
                        var lt = CellText(tile, s.Letters[k][t].ToString(), Theme.Hex("141414"), 22); lt.raycastTarget = false;
                        K.Button(tile, () => ScrambleTile(s, kk, tt));
                    }
                }
            }
        }

        void ScrambleTile(Scramble s, int k, int t)
        {
            bool wasDone = s.Done[k];
            s.TapTile(k, t);
            if (s.Done[k] && !wasDone) Sfx.Play(s.IsSolved() ? "solve" : "good"); else Sfx.Play(s.FullWrong(k) ? "error" : "key");
            DrawBoard();
            if (s.IsSolved()) Solved();
        }

        /// <summary>Computer keyboard: a letter takes the first unused matching tile of the active word; backspace returns the last one.</summary>
        void ScrambleKeys(Scramble s)
        {
            foreach (char ch0 in Input.inputString)
            {
                char ch = char.ToUpperInvariant(ch0); int k = s.Active;
                if (ch == '\b')
                {
                    for (int j = s.Placed[k].Length - 1; j >= 0; j--) if (s.Placed[k][j] >= 0 && !s.Revealed.Contains(k + ":" + j)) { s.TapSlot(k, j); break; }
                    DrawBoard();
                }
                else if (char.IsLetter(ch))
                {
                    for (int t = 0; t < s.Letters[k].Length; t++)
                        if (s.Letters[k][t] == ch && !s.TileUsed(k, t)) { ScrambleTile(s, k, t); break; }
                }
                if (playing != s) return;
            }
        }

        // ================= Four Groups =================
        readonly Rng groupsShuffle = new Rng(Environment.TickCount);

        void DrawGroups(FourGroups g)
        {
            const float rowH = .125f, gap = .012f;
            float y = 0;
            // Found groups: a coloured bar each, with the group's name and words.
            foreach (int gi in g.Found)
            {
                var bar = Box("Cell" + gi, 0, y, 1, y + rowH);
                var bb = bar.gameObject.AddComponent<Image>(); bb.color = GroupColours[Mathf.Clamp(g.Groups[gi].Difficulty - 1, 0, 3)];
                var name = K.Label(bar, g.Groups[gi].Name, Theme.Display, 22, Theme.Hex("141414"), TextAnchor.LowerCenter, true);
                K.Place(name.rectTransform, .03f, .48f, .97f, .95f); name.raycastTarget = false;
                var words = K.Label(bar, string.Join(", ", g.Answer[gi]), Theme.Body, 18, Theme.Hex("141414"), TextAnchor.UpperCenter, true);
                K.Place(words.rectTransform, .03f, .06f, .97f, .5f); words.raycastTarget = false;
                y += rowH + gap;
            }
            // Words still to sort: four to a row.
            for (int i = 0; i < g.Board.Count; i++)
            {
                int r = i / 4, c = i % 4; string w = g.Board[i]; bool picked = g.Picked.Contains(w);
                float x0 = c * .25f + .006f, x1 = (c + 1) * .25f - .006f, ry = y + r * (rowH + gap);
                var tile = Box("Word" + i, x0, ry, x1, ry + rowH);
                var tb = tile.gameObject.AddComponent<Image>(); tb.color = picked ? Theme.Yellow : Theme.Hex("f6f1e4");
                var lt = CellText(tile, w, Theme.Hex("141414"), 17); lt.raycastTarget = false;
                lt.horizontalOverflow = HorizontalWrapMode.Wrap; lt.resizeTextMinSize = 6;
                K.Place(lt.rectTransform, .05f, .08f, .95f, .92f);
                K.Button(tile, () => { g.Tap(w); Sfx.Play("key_press"); DrawBoard(); });
            }
            float by = 4 * (rowH + gap) + .01f;
            var ml = K.Label(Box("Mistakes", 0, by, 1, by + .05f),
                g.Mistakes == 0 ? "Pick four words that belong together" : "WRONG GUESSES: " + g.Mistakes + "  (+" + g.Mistakes * FourGroups.PenaltySeconds + "s)",
                Theme.Body, 18, g.Mistakes == 0 ? Theme.Soft : Theme.Hex("ff8a7a"), TextAnchor.MiddleCenter, true);
            ml.raycastTarget = false;
            float b0 = by + .07f, b1 = b0 + .09f;
            KeyButton("SHUFFLE", 0, b0, .32f, b1, KeyBlank, () => { g.Shuffle(groupsShuffle); DrawBoard(); }, 16);
            KeyButton("CLEAR", .34f, b0, .66f, b1, KeyBlank, () => { g.ClearPicks(); DrawBoard(); }, 16);
            KeyButton("SUBMIT", .68f, b0, 1, b1, g.Picked.Count == 4 ? Theme.Pow : Theme.Hex("4a2a2e"), () => GroupsSubmit(g), 18);
        }

        void GroupsSubmit(FourGroups g)
        {
            var msg = g.Submit();
            if (msg == null)
            {
                Sfx.Play(g.IsSolved() ? "solve" : "good");
                DrawBoard();
                if (g.IsSolved()) Solved();
                return;
            }
            Sfx.Play(msg == "Pick four words" || msg == "Already tried" ? "key" : "error");
            Toast(msg == "Not a group" ? "Not a group. +" + FourGroups.PenaltySeconds + " seconds" : msg == "One away!" ? "One away! +" + FourGroups.PenaltySeconds + " seconds" : msg);
            DrawBoard();
        }
    }
}
