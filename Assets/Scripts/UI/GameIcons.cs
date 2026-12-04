// Game tiles for the Puzzle Games and Word Games screens: a grid of tiles, each showing a small
// picture of that game's board instead of a number badge. The pictures are built from plain UI
// pieces (boxes, dots, lines, letters) so they stay sharp at any size and need no art files.
using System;
using UnityEngine;
using UnityEngine.UI;
using ThinkFuel.Core;

namespace ThinkFuel.UI
{
    public partial class App
    {
        const int TileColumns = 3;
        const float TileRowHeight = 178;

        /// <summary>Lays out game tiles in rows of three.</summary>
        void GameTileGrid(RectTransform list, string[] games, Color accent, string tab, bool withCrossword)
        {
            int count = games.Length + (withCrossword ? 1 : 0);
            for (int i = 0; i < count; i += TileColumns)
            {
                var row = Row(list, TileRowHeight);
                for (int j = 0; j < TileColumns && i + j < count; j++)
                {
                    var cell = K.Rect(row, "Tile"); K.Place(cell, j / (float)TileColumns, 0, (j + 1) / (float)TileColumns, 1);
                    cell.offsetMin = new Vector2(j == 0 ? 0 : 5, 0); cell.offsetMax = new Vector2(j == TileColumns - 1 ? 0 : -5, 0);
                    int k = i + j;
                    if (k < games.Length)
                    {
                        string key = games[k];
                        GameTile(cell, key, TypeNames[key], TileLine(key), accent, false, () => Show(() => GameScreen(key), tab));
                    }
                    else GameTile(cell, "crossword", "Crossword", "Coming soon", Theme.Panel, true, () => Toast("Crosswords are on the way"));
                }
            }
        }

        string TileLine(string game)
        {
            int solved = 0, packsDone = 0;
            for (int k = 0; k < Packs.Count; k++) { int c = P.PackCount(game, k); solved += c; if (c == Packs.PerPack) packsDone++; }
            if (solved == 0) return "NEW";
            return packsDone + "/" + Packs.Count + " PACKS · " + solved + " SOLVED";
        }

        void GameTile(RectTransform rt, string game, string title, string sub, Color accent, bool soon, Action onTap, bool done = false)
        {
            var inner = K.Panel(rt, Theme.Panel, 4, 3, .8f);
            var iconArea = K.Rect(inner, "Icon"); K.Place(iconArea, 0, .3f, 1, 1);
            iconArea.offsetMin = new Vector2(8, 0); iconArea.offsetMax = new Vector2(-8, -8);
            var sq = K.Rect(iconArea, "Square");
            var fit = sq.gameObject.AddComponent<AspectRatioFitter>(); fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent; fit.aspectRatio = 1;
            var frame = K.Img(sq, "Frame", soon ? Theme.Hex("3a3640") : accent); frame.raycastTarget = false;
            var board = K.Rect(sq, "Board"); K.Stretch(board); board.offsetMin = new Vector2(3, 3); board.offsetMax = new Vector2(-3, -3);
            BoardIcon(board, game);
            if (soon)
            {
                var dim = K.Img(sq, "Dim", new Color(0, 0, 0, .45f)); dim.raycastTarget = false;
                var tagRt = K.Rect(sq, "Soon"); K.Place(tagRt, .12f, .38f, .88f, .62f);
                var tg = K.Panel(tagRt, Theme.Pow, 2, 2, .6f);
                K.Inked(K.Label(tg, "SOON", Theme.Display, 18, Theme.Ink, TextAnchor.MiddleCenter, true), 2, null, false).raycastTarget = false;
            }
            if (done)
            {
                // Checked off: a green stamp across the corner of the board picture.
                var stamp = K.Rect(sq, "Done"); K.Place(stamp, .42f, .68f, 1.04f, .94f);
                stamp.localEulerAngles = new Vector3(0, 0, 12);
                var sp = K.Panel(stamp, Theme.Hex("2f9e44"), 2, 2, .5f);
                K.Inked(K.Label(sp, "DONE", Theme.Display, 18, Theme.Ink, TextAnchor.MiddleCenter, true), 2, null, false).raycastTarget = false;
            }
            var t = K.Inked(K.Label(inner, title.ToUpperInvariant(), Theme.Display, 18, Theme.Ink, TextAnchor.MiddleCenter, true), 2, null, false);
            K.Place(t.rectTransform, 0, .13f, 1, .3f); t.rectTransform.offsetMin = new Vector2(6, 0); t.rectTransform.offsetMax = new Vector2(-6, 0);
            t.raycastTarget = false;
            var s = K.Label(inner, sub, Theme.Body, 13, sub == "NEW" || sub == "PLAY" || sub == "DAILY DEAL READY" ? Theme.Yellow : Theme.Soft, TextAnchor.MiddleCenter, true);
            K.Place(s.rectTransform, 0, .01f, 1, .14f); s.rectTransform.offsetMin = new Vector2(6, 2); s.rectTransform.offsetMax = new Vector2(-6, 0);
            s.raycastTarget = false;
            K.Button(rt, onTap);
        }

        // ---------- the little board pictures ----------
        static Texture2D iconHex;
        static readonly Color IconCream = Theme.Hex("efe6d2"), IconLine = Theme.Hex("2a2630"), IconDark = Theme.Hex("141414");

        static Vector2Int V(int c, int r) { return new Vector2Int(c, r); }

        /// <summary>Draws a miniature of the game's board into a square rect.</summary>
        void BoardIcon(RectTransform b, string game)
        {
            var d = new IconPen(b);
            switch (game)
            {
                case "zip":
                {
                    d.Box(0, 0, 1, 1, Theme.Hex("bfb3a0"));
                    for (int r = 0; r < 5; r++) for (int c = 0; c < 5; c++) d.Cell(5, c, r, IconCream, .05f);
                    // A snake through every square, with three numbered stops.
                    var path = new System.Collections.Generic.List<Vector2Int>();
                    for (int r = 0; r < 5; r++) for (int c = 0; c < 5; c++) path.Add(new Vector2Int(r % 2 == 0 ? c : 4 - c, r));
                    for (int k = 0; k < 16; k++) d.Seg(5, path[k], path[k + 1], .12f, Theme.Hex("e0601c"));
                    d.Dot(5, path[0], .72f, IconDark, "1");
                    d.Dot(5, path[9], .72f, IconDark, "2");
                    d.Dot(5, path[24], .72f, IconDark, "3");
                    break;
                }
                case "spark":
                {
                    string[] zones = { "00111", "02211", "32244", "33244", "33344" };
                    Color[] tints = { Theme.Hex("e9b4a2"), Theme.Hex("a9c7e8"), Theme.Hex("c4dda0"), Theme.Hex("e8d48f"), Theme.Hex("cdb2e2") };
                    d.Box(0, 0, 1, 1, IconLine);
                    for (int r = 0; r < 5; r++) for (int c = 0; c < 5; c++) d.Cell(5, c, r, tints[zones[r][c] - '0'], .03f);
                    int[] col = { 0, 3, 1, 4, 2 };
                    for (int r = 0; r < 5; r++) d.Tex(5, new Vector2Int(col[r], r), .8f, Theme.Star, IconDark);
                    break;
                }
                case "flip":
                {
                    string[] g = { "OBOB.O", "BOBOOB", "O.BBOB", "BBOOBO", "OBB.OB", "BOOBBO" };
                    d.Box(0, 0, 1, 1, IconLine);
                    for (int r = 0; r < 6; r++) for (int c = 0; c < 6; c++)
                        d.Cell(6, c, r, g[r][c] == 'O' ? Theme.Hex("ff7a1a") : g[r][c] == 'B' ? Theme.Hex("2f6bff") : Theme.Hex("3d3946"), .05f);
                    break;
                }
                case "pixel":
                {
                    string[] g = { ".X.X.", "XXXXX", "XXXXX", ".XXX.", "..X.." };
                    d.Box(0, 0, 1, 1, Theme.Hex("2b2833"));
                    // Clue slabs along the top and left, the grid in the corner.
                    float o = .24f, s = (1 - o) / 5;
                    for (int c = 0; c < 5; c++) d.Box(o + c * s + .02f, 1 - o + .03f, o + (c + 1) * s - .02f, .97f, Theme.Hex("4a4554"));
                    for (int r = 0; r < 5; r++) d.Box(.03f, 1 - o - (r + 1) * s + .02f, o - .03f, 1 - o - r * s - .02f, Theme.Hex("4a4554"));
                    for (int r = 0; r < 5; r++) for (int c = 0; c < 5; c++)
                        d.Box(o + c * s + .01f, 1 - o - (r + 1) * s + .01f, o + (c + 1) * s - .01f, 1 - o - r * s - .01f, g[r][c] == 'X' ? IconDark : IconCream);
                    break;
                }
                case "crunch":
                {
                    string[] cages = { "AABB", "CDDB", "CDEE", "FFGE" };
                    Color[] tints = { Theme.Hex("f3e3c2"), Theme.Hex("d8e6c8"), Theme.Hex("e9d0c8"), Theme.Hex("cfdcea") };
                    d.Box(0, 0, 1, 1, IconLine);
                    for (int r = 0; r < 4; r++) for (int c = 0; c < 4; c++) d.Cell(4, c, r, tints[(cages[r][c] - 'A') % 4], .03f);
                    d.Corner(4, 0, 0, "3+"); d.Corner(4, 2, 0, "8×"); d.Corner(4, 0, 1, "5"); d.Corner(4, 1, 1, "6+"); d.Corner(4, 2, 2, "2÷"); d.Corner(4, 0, 3, "7+");
                    d.Letter(4, 1, 0, "2", IconDark); d.Letter(4, 3, 2, "4", IconDark); d.Letter(4, 2, 3, "1", IconDark);
                    break;
                }
                case "nine":
                {
                    d.Box(0, 0, 1, 1, IconLine);
                    string[] g = { "5.3..7...", "6..195...", ".98....6.", "8...6...3", "4..8.3..1", "7...2...6", ".6....28.", "...419..5", "....8..79" };
                    for (int br = 0; br < 3; br++) for (int bc = 0; bc < 3; bc++)
                    {
                        float x0 = bc / 3f + .012f, y1 = 1 - br / 3f - .012f, w = 1 / 3f - .024f;
                        for (int r = 0; r < 3; r++) for (int c = 0; c < 3; c++)
                        {
                            float cx0 = x0 + c * w / 3, cy1 = y1 - r * w / 3;
                            d.Box(cx0 + .004f, cy1 - w / 3 + .004f, cx0 + w / 3 - .004f, cy1 - .004f, IconCream);
                            char ch = g[br * 3 + r][bc * 3 + c];
                            if (ch != '.') d.Text(cx0, cy1 - w / 3, cx0 + w / 3, cy1, ch.ToString(), IconDark);
                        }
                    }
                    break;
                }
                case "bridges":
                {
                    d.Box(0, 0, 1, 1, Theme.Hex("17324f"));
                    var A = new Vector2Int(0, 0); var B = new Vector2Int(4, 0); var C = new Vector2Int(0, 2);
                    var D = new Vector2Int(2, 2); var E = new Vector2Int(2, 4); var F = new Vector2Int(4, 4);
                    var plank = Theme.Hex("d9c9a3");
                    d.Seg(5, A, B, .05f, plank, -.04f); d.Seg(5, A, B, .05f, plank, .04f);
                    d.Seg(5, A, C, .06f, plank); d.Seg(5, C, D, .06f, plank); d.Seg(5, D, E, .06f, plank); d.Seg(5, E, F, .06f, plank); d.Seg(5, B, F, .06f, plank);
                    d.Dot(5, A, .8f, IconCream, "3", IconDark); d.Dot(5, B, .8f, IconCream, "3", IconDark); d.Dot(5, C, .8f, IconCream, "2", IconDark);
                    d.Dot(5, D, .8f, IconCream, "2", IconDark); d.Dot(5, E, .8f, IconCream, "2", IconDark); d.Dot(5, F, .8f, IconCream, "2", IconDark);
                    break;
                }
                case "circuits":
                {
                    d.Box(0, 0, 1, 1, Theme.Hex("15151c"));
                    for (int r = 0; r < 5; r++) for (int c = 0; c < 5; c++) d.Cell(5, c, r, Theme.Hex("22222c"), .06f);
                    var wires = new[]
                    {
                        new[] { V(0, 0), V(4, 0) },
                        new[] { V(0, 1), V(3, 1), V(3, 3) },
                        new[] { V(0, 2), V(0, 4), V(4, 4) },
                        new[] { V(1, 2), V(2, 2), V(2, 3) },
                        new[] { V(4, 1), V(4, 3) },
                    };
                    Color[] cols = { Theme.Hex("ff3b3b"), Theme.Hex("3b8bff"), Theme.Hex("4fd14f"), Theme.Hex("ffd23b"), Theme.Hex("d05bff") };
                    for (int w = 0; w < wires.Length; w++)
                    {
                        for (int k = 0; k + 1 < wires[w].Length; k++) d.Seg(5, wires[w][k], wires[w][k + 1], .14f, cols[w]);
                        d.Dot(5, wires[w][0], .7f, cols[w]); d.Dot(5, wires[w][wires[w].Length - 1], .7f, cols[w]);
                    }
                    break;
                }
                case "search":
                {
                    string[] g = { "QFUEL", "THINK", "ZOPRA", "WORDS", "MBLYE" };
                    d.Box(0, 0, 1, 1, IconCream);
                    d.Box(.03f, 1 - 2 / 5f + .03f, .97f, 1 - 1 / 5f - .03f, new Color(1, .8f, 0, .7f));
                    d.Box(.03f, 1 - 4 / 5f + .03f, .97f, 1 - 3 / 5f - .03f, new Color(.45f, .75f, .25f, .7f));
                    for (int r = 0; r < 5; r++) for (int c = 0; c < 5; c++) d.Letter(5, c, r, g[r][c].ToString(), IconDark);
                    break;
                }
                case "five":
                {
                    string[] words = { "CRANE", "FUELS", "THINK", "" };
                    string[] marks = { "-y--g", "--y-g", "ggggg", "" };
                    Color grey = Theme.Hex("3a3a44"), yel = Theme.Hex("d9a82e"), grn = Theme.Hex("4f8a2a");
                    d.Box(0, 0, 1, 1, Theme.Hex("1b1a20"));
                    for (int r = 0; r < 4; r++) for (int c = 0; c < 5; c++)
                    {
                        float x0 = .04f + c * .184f, y1 = .9f - r * .21f;
                        if (words[r] == "") { d.Box(x0, y1 - .17f, x0 + .16f, y1, Theme.Hex("4a4554")); d.Box(x0 + .015f, y1 - .155f, x0 + .145f, y1 - .015f, Theme.Hex("1b1a20")); continue; }
                        char m = marks[r][c];
                        d.Box(x0, y1 - .17f, x0 + .16f, y1, m == 'g' ? grn : m == 'y' ? yel : grey);
                        d.Text(x0, y1 - .17f, x0 + .16f, y1, words[r][c].ToString(), Theme.Ink);
                    }
                    break;
                }
                case "scramble":
                {
                    // An answer row (TIGER) above its scrambled tiles.
                    d.Box(0, 0, 1, 1, Theme.Hex("1b1a20"));
                    string word = "TIGER", mixed = "GRTEI"; float w = .9f / 5, x = .05f;
                    for (int k = 0; k < 5; k++)
                    {
                        d.Box(x + k * w + .01f, .56f, x + (k + 1) * w - .01f, .56f + w - .02f, k < 3 ? IconCream : Theme.Hex("3a3742"));
                        if (k < 3) d.Text(x + k * w + .01f, .56f, x + (k + 1) * w - .01f, .56f + w - .02f, word[k].ToString(), IconDark);
                        bool used = k == 1 || k == 2 || k == 4;
                        d.Box(x + k * w + .02f, .2f, x + (k + 1) * w - .02f, .2f + w - .04f, used ? Theme.Hex("2a2730") : Theme.Gold);
                        if (!used) d.Text(x + k * w + .02f, .2f, x + (k + 1) * w - .02f, .2f + w - .04f, mixed[k].ToString(), IconDark);
                    }
                    break;
                }
                case "groups":
                {
                    // One found group (a yellow bar) above twelve word tiles, two of them picked.
                    d.Box(0, 0, 1, 1, Theme.Hex("1b1a20"));
                    float s4 = 1f / 4;
                    d.Box(.04f, 1 - s4 + .03f, .96f, 1 - .03f, Theme.Hex("f2c230"));
                    for (int r = 1; r < 4; r++)
                        for (int c = 0; c < 4; c++)
                        {
                            bool pick = (r == 1 && c == 2) || (r == 2 && c == 0);
                            d.Box(c * s4 + .03f, 1 - (r + 1) * s4 + .03f, (c + 1) * s4 - .03f, 1 - r * s4 - .03f, pick ? Theme.Hex("f2c230") : IconCream);
                        }
                    break;
                }
                case "hive":
                {
                    if (iconHex == null)
                    {
                        var pts = new Vector2[6];
                        for (int k = 0; k < 6; k++) { float a = Mathf.PI / 2 + k * Mathf.PI / 3; pts[k] = new Vector2(.5f + .48f * Mathf.Cos(a), .5f + .48f * Mathf.Sin(a)); }
                        iconHex = Shapes.Polygon(96, pts);
                    }
                    d.Box(0, 0, 1, 1, Theme.Hex("1b1a20"));
                    string letters = "RTAINEL";
                    float size = .35f, dist = .315f;
                    for (int k = 0; k < 7; k++)
                    {
                        float cx = .5f, cy = .5f;
                        if (k > 0) { float a = (k - 1) * Mathf.PI / 3; cx += dist * Mathf.Cos(a); cy += dist * Mathf.Sin(a); }
                        d.TexAt(cx - size / 2, cy - size / 2, cx + size / 2, cy + size / 2, iconHex, k == 0 ? Theme.Gold : IconCream);
                        d.Text(cx - size / 2, cy - size / 2, cx + size / 2, cy + size / 2, letters[k].ToString(), IconDark);
                    }
                    break;
                }
                case "hearts":
                {
                    d.Box(0, 0, 1, 1, Theme.Hex("0f4a42"));
                    float w = .26f, h = w * 1.35f;
                    string[] r = { "Q", "A", "K", "7" };
                    float[] xs = { .37f, .1f, .37f, .64f }, ys = { .58f, .32f, .08f, .32f };
                    for (int k = 0; k < 4; k++)
                    {
                        d.Box(xs[k], ys[k], xs[k] + w, ys[k] + h, Theme.Hex("efe6d2"));
                        d.Text(xs[k], ys[k] + h * .35f, xs[k] + w, ys[k] + h, r[k], k == 0 ? IconDark : Theme.Hex("c8102e"));
                    }
                    break;
                }
                case "tripeaks":
                {
                    d.Box(0, 0, 1, 1, Theme.Hex("0f4a42"));
                    float w = .15f, h = w * 1.35f;
                    float[][] rows = { new[] { .14f, .43f, .72f }, new[] { .06f, .22f, .35f, .51f, .64f, .80f } };
                    for (int r = 0; r < 2; r++)
                        for (int k = 0; k < rows[r].Length; k++)
                        {
                            float x = rows[r][k], y1 = .92f - r * .18f;
                            d.Box(x, y1 - h, x + w, y1, Theme.Hex("efe6d2"));
                            if (r == 0) d.Box(x + .01f, y1 - h + .01f, x + w - .01f, y1 - .01f, Theme.Hex("0b5a4f"));
                            else d.Text(x, y1 - h * .5f, x + w, y1, "A7K4Q9"[k].ToString(), k % 2 == 0 ? Theme.Hex("c8102e") : IconDark);
                        }
                    d.Box(.36f, .06f, .52f, .06f + h, Theme.Hex("0b5a4f")); d.Box(.56f, .06f, .72f, .06f + h, Theme.Hex("efe6d2"));
                    d.Text(.56f, .06f + h * .5f, .72f, .06f + h, "8", IconDark);
                    break;
                }
                case "golf":
                case "klondike":
                case "freecell":
                {
                    d.Box(0, 0, 1, 1, Theme.Hex("0f4a42"));
                    int cols = game == "freecell" ? 6 : 5;
                    float w = 1f / cols, cw = w * .8f, chh = cw * 1.35f;
                    string[] ranks = { "A", "7", "K", "4", "9", "Q" };
                    for (int c = 0; c < cols; c++)
                    {
                        float x0 = c * w + (w - cw) / 2;
                        int backs = game == "klondike" ? c % 4 : 0;
                        int depth = game == "golf" ? 3 : game == "freecell" ? 3 + c % 2 : 2;
                        float step = game == "golf" ? .13f : .12f, top = .06f;
                        for (int i = 0; i < backs + depth; i++)
                        {
                            float y1 = 1 - top - i * step, y0 = y1 - chh;
                            if (i < backs) { d.Box(x0, y0, x0 + cw, y1, Theme.Hex("efe6d2")); d.Box(x0 + .01f, y0 + .01f, x0 + cw - .01f, y1 - .01f, Theme.Hex("0b5a4f")); continue; }
                            d.Box(x0, y0, x0 + cw, y1, Theme.Hex("efe6d2"));
                            bool red = (c + i) % 2 == 0;
                            d.Text(x0, y1 - chh * .45f, x0 + cw, y1, ranks[(c + i) % ranks.Length], red ? Theme.Hex("c8102e") : IconDark);
                        }
                    }
                    if (game == "golf") { d.Box(.3f, .04f, .5f, .04f + chh, Theme.Hex("efe6d2")); d.Text(.3f, .04f + chh * .55f, .5f, .04f + chh, "8", IconDark); d.Box(.56f, .04f, .76f, .04f + chh, Theme.Hex("0b5a4f")); }
                    break;
                }
                case "cross":
                case "crossword":
                {
                    string[] g = { "...#.", ".#...", ".....", "...#.", ".#..." };
                    d.Box(0, 0, 1, 1, IconDark);
                    for (int r = 0; r < 5; r++) for (int c = 0; c < 5; c++) if (g[r][c] != '#') d.Cell(5, c, r, IconCream, .03f);
                    d.Corner(5, 0, 0, "1"); d.Corner(5, 1, 0, "2"); d.Corner(5, 4, 0, "3"); d.Corner(5, 2, 1, "4"); d.Corner(5, 0, 2, "5"); d.Corner(5, 0, 3, "6");
                    d.Letter(5, 0, 2, "F", IconDark); d.Letter(5, 1, 2, "U", IconDark); d.Letter(5, 2, 2, "E", IconDark); d.Letter(5, 3, 2, "L", IconDark);
                    break;
                }
                default:
                    d.Box(0, 0, 1, 1, Theme.Panel);
                    break;
            }
        }

        /// <summary>Draws boxes, dots, lines and letters at fractions of a square rect (y up, rows counted from the top).</summary>
        class IconPen
        {
            readonly RectTransform b;
            public IconPen(RectTransform b) { this.b = b; }

            public void Box(float x0, float y0, float x1, float y1, Color c)
            {
                var i = K.Img(b, "Box", c); i.raycastTarget = false; K.Place(i.rectTransform, x0, y0, x1, y1);
            }

            public void Cell(int n, int col, int row, Color c, float inset)
            {
                float s = 1f / n;
                Box(col * s + inset * s, 1 - (row + 1) * s + inset * s, (col + 1) * s - inset * s, 1 - row * s - inset * s, c);
            }

            static Vector2 Centre(int n, Vector2Int p) { float s = 1f / n; return new Vector2((p.x + .5f) * s, 1 - (p.y + .5f) * s); }

            /// <summary>A straight line between two cell centres in the same row or column; shift moves it sideways (for double bridges).</summary>
            public void Seg(int n, Vector2Int a, Vector2Int z, float thick, Color c, float shift = 0)
            {
                var p = Centre(n, a); var q = Centre(n, z); float h = thick / n / 2;
                if (a.y == z.y) Box(Mathf.Min(p.x, q.x) - h, p.y - h + shift / n, Mathf.Max(p.x, q.x) + h, p.y + h + shift / n, c);
                else Box(p.x - h + shift / n, Mathf.Min(p.y, q.y) - h, p.x + h + shift / n, Mathf.Max(p.y, q.y) + h, c);
            }

            public void Dot(int n, Vector2Int p, float size, Color c, string label = null, Color? labelColour = null)
            {
                var m = Centre(n, p); float h = size / n / 2;
                TexAt(m.x - h, m.y - h, m.x + h, m.y + h, Theme.Circle, c);
                if (label != null) Text(m.x - h, m.y - h, m.x + h, m.y + h, label, labelColour ?? Theme.Ink);
            }

            public void Tex(int n, Vector2Int p, float size, Texture tex, Color c)
            {
                var m = Centre(n, p); float h = size / n / 2;
                TexAt(m.x - h, m.y - h, m.x + h, m.y + h, tex, c);
            }

            public void TexAt(float x0, float y0, float x1, float y1, Texture tex, Color c)
            {
                var r = K.Raw(b, "Shape", tex, c); K.Place(r.rectTransform, x0, y0, x1, y1);
            }

            public void Letter(int n, int col, int row, string s, Color c)
            {
                float w = 1f / n;
                Text(col * w, 1 - (row + 1) * w, (col + 1) * w, 1 - row * w, s, c);
            }

            /// <summary>A small clue number in a cell's top-left corner.</summary>
            public void Corner(int n, int col, int row, string s)
            {
                float w = 1f / n;
                var t = K.Label(b, s, Theme.Body, 12, IconDark, TextAnchor.UpperLeft, true); t.raycastTarget = false; t.resizeTextMinSize = 3;
                K.Place(t.rectTransform, col * w + w * .08f, 1 - row * w - w * .5f, col * w + w * .95f, 1 - row * w - w * .04f);
            }

            public void Text(float x0, float y0, float x1, float y1, string s, Color c)
            {
                var t = K.Label(b, s, Theme.Display, 40, c, TextAnchor.MiddleCenter, true); t.raycastTarget = false; t.resizeTextMinSize = 3;
                K.Place(t.rectTransform, x0, y0 + (y1 - y0) * .08f, x1, y1 - (y1 - y0) * .04f);
            }
        }
    }
}
