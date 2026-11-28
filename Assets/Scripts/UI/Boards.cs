// Think Fuel game boards: the 5 puzzles, Golf solitaire and Four Down.
// Boards are redrawn from the game state after every tap, using anchor fractions inside a square frame.
using System;
using System.Linq;
using ThinkFuel.Core;
using UnityEngine;
using UnityEngine.UI;

namespace ThinkFuel.UI
{
    public partial class App
    {
        // ---------- puzzle screen ----------
        IPuzzle playing; bool playingDaily; int playingIndex; float startTime; Text timerText; RectTransform board;
        static readonly Color Line = Color.black, Cell = Theme.Hex("f6f1e4"), CellFixed = Theme.Hex("d6cfbd");
        static readonly Color[] Zones = { Theme.Hex("a8323e"), Theme.Hex("c98a1e"), Theme.Hex("2b6f93"), Theme.Hex("4d7d36"), Theme.Hex("6a4793"), Theme.Hex("b5562a") };
        static readonly Color Orange = Theme.Hex("ff7a00"), Blue = Theme.Hex("2f6bff"), PathRed = Theme.Hex("c8102e");

        void StartPuzzle(IPuzzle p, bool daily, int index)
        {
            Show(() =>
            {
                playing = p; playingDaily = daily; playingIndex = index; startTime = Time.time;
                var area = K.Rect(content, "Puzzle"); K.Place(area, 0, 0, 1, 1, 12);
                var head = K.Strip(K.Rect(area, "Head"), true, 52);
                var back = K.Rect(head, "Back"); back.anchorMin = new Vector2(0, 0); back.anchorMax = new Vector2(0, 1); back.pivot = new Vector2(0, .5f); back.sizeDelta = new Vector2(48, -4);
                K.TextButton(back, "‹", Theme.News, Theme.Hex("141414"), () => GoTab(daily ? "daily" : "puzzles"), 30);
                var title = K.Inked(K.Label(head, p.Name.ToUpperInvariant(), Theme.Display, 32, Theme.Ink, TextAnchor.MiddleLeft, true), 3, daily ? Theme.Daily : Theme.Puzzles);
                title.rectTransform.offsetMin = new Vector2(60, 0); title.rectTransform.offsetMax = new Vector2(-96, 0);
                var tRt = K.Rect(head, "Timer"); tRt.anchorMin = new Vector2(1, .15f); tRt.anchorMax = new Vector2(1, .85f); tRt.pivot = new Vector2(1, .5f); tRt.sizeDelta = new Vector2(86, 0);
                var tIn = K.Panel(tRt, Color.black, 3, 2, 0);
                timerText = K.Label(tIn, "0:00", Theme.Display, 22, Theme.Yellow, TextAnchor.MiddleCenter);

                var rules = K.Label(K.Strip(K.Rect(area, "Rules"), true, 66, 58), p.Rules, Theme.Body, 17, Theme.Soft, TextAnchor.UpperLeft, true);

                var boardArea = K.Rect(area, "BoardArea"); boardArea.offsetMin = new Vector2(0, 72); boardArea.offsetMax = new Vector2(0, -132);
                var frame = K.Rect(boardArea, "Frame");
                var fit = frame.gameObject.AddComponent<AspectRatioFitter>(); fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent; fit.aspectRatio = 1;
                var inner = K.Panel(frame, Theme.News, 7, 3, 0);
                frame.Find("Shadow").GetComponent<Image>().color = daily ? Theme.Daily : Theme.Puzzles;
                board = K.Rect(inner, "Board"); K.Place(board, 0, 0, 1, 1, 8);

                var buttons = K.Strip(K.Rect(area, "Buttons"), false, 56, 4);
                var h = K.Rect(buttons, "Hint"); K.Place(h, 0, 0, .5f, 1); h.offsetMax = new Vector2(-6, 0);
                K.TextButton(h, "AD: Hint", Theme.Yellow, Theme.Hex("141414"), () => Rewarded("a hint", () => { if (playing == p) { p.Hint(); DrawBoard(); } }));
                var r = K.Rect(buttons, "Reset"); K.Place(r, .5f, 0, 1, 1); r.offsetMin = new Vector2(6, 0);
                K.TextButton(r, "Reset", Theme.News, Theme.Hex("141414"), () => { p.Reset(); DrawBoard(); });
                DrawBoard();
            }, daily ? "daily" : "puzzles");
        }

        void Update()
        {
            if (playing != null && timerText != null) timerText.text = Clock(Mathf.FloorToInt(Time.time - startTime));
        }

        void TapCell(int i)
        {
            if (playing == null) return;
            playing.Tap(i); DrawBoard();
            if (playing.IsSolved()) Solved();
        }

        void Solved()
        {
            int secs = Mathf.FloorToInt(Time.time - startTime); var p = playing; playing = null;
            if (playingDaily) { P.DailyDone[playingIndex] = true; P.DailySeconds[playingIndex] = secs; SubmitDaily(playingIndex, secs); }
            bool up = AddFuel(playingDaily ? 20 : 10);
            string[] words = { "SOLVED!", "POW!", "ZAP!", "KABOOM!" };
            bool all = playingDaily && DailyDoneCount() == 5; bool daily = playingDaily;
            Burst(words[rand.Next(words.Length)], () =>
            {
                Action back = () => { if (up) Toast("Power up! Your hero reached level " + P.Level); GoTab(daily ? "daily" : "puzzles"); };
                if (all) Burst("FULL TANK!", () => Interstitial(back)); else Interstitial(back);
            });
        }

        // Rect helpers for drawing in board fractions (y measured from the top).
        RectTransform Box(string name, float x0, float yTop, float x1, float yBottom)
        {
            var rt = K.Rect(board, name); K.Place(rt, x0, 1 - yBottom, x1, 1 - yTop); return rt;
        }
        Image Fill(string name, float x0, float yTop, float x1, float yBottom, Color c)
        {
            var rt = Box(name, x0, yTop, x1, yBottom); var i = rt.gameObject.AddComponent<Image>(); i.color = c; i.raycastTarget = false; return i;
        }
        Text CellText(RectTransform cell, string s, Color c, float size = 30, Font font = null)
        {
            var t = K.Label(cell, s, font ?? Theme.Display, (int)size, c, TextAnchor.MiddleCenter, true); return t;
        }

        /// <summary>One square of an n-by-n grid inside [x0,x1]x[y0,y1] (fractions, y from top), tappable.</summary>
        RectTransform GridCell(int i, int n, Color c, float x0 = 0, float y0 = 0, float x1 = 1, float y1 = 1)
        {
            float w = (x1 - x0) / n, h = (y1 - y0) / n; int r = i / n, col = i % n;
            var rt = Box("Cell" + i, x0 + col * w, y0 + r * h, x0 + (col + 1) * w, y0 + (r + 1) * h);
            var bg = K.Img(rt, "Line", Line); bg.raycastTarget = false;
            var face = K.Img(rt, "Face", c); K.Place(face.rectTransform, 0, 0, 1, 1, 1);
            int ii = i; K.Button(rt, () => TapCell(ii));
            return rt;
        }

        /// <summary>Thick borders between different groups (zones or cages) and around the outside.</summary>
        void GroupBorders(int n, int[] group, float t = .012f, float x0 = 0, float y0 = 0, float x1 = 1, float y1 = 1)
        {
            float w = (x1 - x0) / n, h = (y1 - y0) / n;
            for (int i = 0; i < n * n; i++)
            {
                int r = i / n, c = i % n;
                if (c < n - 1 && group[i] != group[i + 1]) Fill("V", x0 + (c + 1) * w - t, y0 + r * h, x0 + (c + 1) * w + t, y0 + (r + 1) * h, Line);
                if (r < n - 1 && group[i] != group[i + n]) Fill("H", x0 + c * w, y0 + (r + 1) * h - t, x0 + (c + 1) * w, y0 + (r + 1) * h + t, Line);
            }
            Fill("Top", x0, y0, x1, y0 + t * 1.5f, Line); Fill("Bottom", x0, y1 - t * 1.5f, x1, y1, Line);
            Fill("Left", x0, y0, x0 + t * 1.5f, y1, Line); Fill("Right", x1 - t * 1.5f, y0, x1, y1, Line);
        }

        Image Disc(RectTransform parent, Color c, float inset)
        {
            var o = K.Raw(parent, "Ring", Theme.Circle, Color.black); K.Place(o.rectTransform, inset, inset, 1 - inset, 1 - inset);
            var d = K.Raw(parent, "Disc", Theme.Circle, c); K.Place(d.rectTransform, inset + .07f, inset + .07f, 1 - inset - .07f, 1 - inset - .07f);
            return null;
        }

        void DrawBoard()
        {
            if (board == null || playing == null) return;
            K.Clear(board);
            board.parent.GetComponent<Image>().color = Theme.Hex("050506");
            if (playing is ZipLine) DrawZip((ZipLine)playing);
            else if (playing is SparkDrop) DrawSpark((SparkDrop)playing);
            else if (playing is FlipGrid) DrawFlip((FlipGrid)playing);
            else if (playing is PixelPop) DrawPixel((PixelPop)playing);
            else if (playing is NumberCrunch) DrawCrunch((NumberCrunch)playing);
        }

        void DrawZip(ZipLine z)
        {
            int n = 5; float w = 1f / n; var head = z.Path.Count > 0 ? z.Path[z.Path.Count - 1] : -1;
            for (int i = 0; i < 25; i++)
            {
                var face = Raised(GridCell(i, n, i == head ? PathHead : z.Path.Contains(i) ? PathTile : Theme.Hex("3b3944")), i);
                if (i == head) { var g = K.Raw(face, "Glow", Theme.Vignette, new Color(1, .55f, .15f, .6f)); }
            }
            // The energy line: a blue glow with a hot yellow core, drawn between neighbouring cell centres.
            foreach (var pass in new[] { new { t = .17f * w, c = new Color(.35f, .72f, 1f, .55f) }, new { t = .065f * w, c = Theme.Hex("fff3a6") } })
                for (int k = 1; k < z.Path.Count; k++)
                {
                    int a = z.Path[k - 1], b = z.Path[k];
                    float ax = (a % n + .5f) * w, ay = (a / n + .5f) * w, bx = (b % n + .5f) * w, by = (b / n + .5f) * w;
                    Fill("Seg", Mathf.Min(ax, bx) - pass.t, Mathf.Min(ay, by) - pass.t, Mathf.Max(ax, bx) + pass.t, Mathf.Max(ay, by) + pass.t, pass.c);
                }
            foreach (var kv in z.Numbers)
            {
                int i = kv.Key; var rt = Box("Num", (i % n + .17f) * w, (i / n + .17f) * w, (i % n + .83f) * w, (i / n + .83f) * w);
                K.Raw(rt, "Drop", Theme.Circle, new Color(0, 0, 0, .6f)).rectTransform.offsetMin = new Vector2(0, -3);
                var rim = K.Raw(rt, "Rim", Theme.Circle, Color.black);
                var coin = K.Raw(rt, "Coin", Theme.Circle, Theme.Hex("2a2730")); K.Place(coin.rectTransform, .06f, .06f, .94f, .94f);
                var shine = K.Raw(rt, "Shine", Theme.Circle, new Color(1, 1, 1, .14f)); K.Place(shine.rectTransform, .14f, .4f, .7f, .9f);
                K.Inked(CellText(rt, kv.Value.ToString(), Theme.Yellow, 30), 1.5f, null, false);
            }
        }

        void DrawSpark(SparkDrop s)
        {
            // Raised, worn tiles sitting in deep black trenches between zones.
            for (int i = 0; i < 36; i++)
            {
                var cell = GridCell(i, 6, Zones[s.Region[i]]);
                var face = Raised(cell, i);
                if (s.Cells[i] == 1)
                {
                    var x = K.Inked(CellText(face, "X", new Color(.95f, .91f, .82f, .8f), 28), 2, null, false);
                    x.rectTransform.localEulerAngles = new Vector3(0, 0, 6);
                }
                if (s.Cells[i] == 2)
                {
                    var glow = K.Raw(face, "Glow", Theme.Circle, new Color(.47f, .78f, 1f, .45f)); K.Place(glow.rectTransform, -.1f, -.1f, 1.1f, 1.1f);
                    var o = K.Raw(face, "BoltShadow", Theme.Bolt, Color.black); K.Place(o.rectTransform, .15f, .07f, .93f, .85f);
                    var b = K.Raw(face, "Bolt", Theme.Bolt, Theme.Yellow); K.Place(b.rectTransform, .1f, .12f, .88f, .9f);
                }
            }
            GroupBorders(6, s.Region, .016f);
        }

        static readonly Color Steel = Theme.Hex("4b4753"), SteelDark = Theme.Hex("26232b"), SteelLight = Theme.Hex("5d5868"),
            PathTile = Theme.Hex("8f3f1c"), PathHead = Theme.Hex("d8641f"), Cream = Theme.Hex("efe3c8");

        /// <summary>Turns a grid cell's face into a raised, worn tile and returns the face to draw on.</summary>
        RectTransform Raised(RectTransform cell, int i)
        {
            var face = (RectTransform)cell.Find("Face");
            var g = K.Raw(face, "Grunge", Theme.Grunge, new Color(1, 1, 1, .9f));
            g.uvRect = new UnityEngine.Rect((i * .137f) % .6f, (i * .291f) % .6f, .35f, .35f);
            Bevel(face);
            return face;
        }

        /// <summary>Pressed-in tile (Pixel Pop shaded squares): dark top-left, faint light bottom-right.</summary>
        RectTransform Pressed(RectTransform cell)
        {
            var face = (RectTransform)cell.Find("Face");
            var a = K.Img(face, "LoTop", new Color(0, 0, 0, .7f)); K.Place(a.rectTransform, 0, .86f, 1, 1); a.raycastTarget = false;
            var b = K.Img(face, "LoLeft", new Color(0, 0, 0, .7f)); K.Place(b.rectTransform, 0, 0, .14f, .86f); b.raycastTarget = false;
            return face;
        }

        /// <summary>Shaded 3D ball: dark rim, colour body, highlight up and to the left.</summary>
        void Sphere(RectTransform parent, Color c, float inset)
        {
            var sh = K.Raw(parent, "Drop", Theme.Circle, new Color(0, 0, 0, .55f)); K.Place(sh.rectTransform, inset + .04f, inset - .06f, 1 - inset + .04f, 1 - inset - .06f);
            var rim = K.Raw(parent, "Rim", Theme.Circle, Color.black); K.Place(rim.rectTransform, inset, inset, 1 - inset, 1 - inset);
            var dark = K.Raw(parent, "Dark", Theme.Circle, Color.Lerp(c, Color.black, .55f)); K.Place(dark.rectTransform, inset + .04f, inset + .04f, 1 - inset - .04f, 1 - inset - .04f);
            var body = K.Raw(parent, "Body", Theme.Circle, c); K.Place(body.rectTransform, inset + .06f, inset + .12f, 1 - inset - .12f, 1 - inset - .06f);
            var hi = K.Raw(parent, "Shine", Theme.Circle, new Color(1, 1, 1, .7f)); K.Place(hi.rectTransform, inset + .14f, .56f, inset + .34f, .76f);
        }

        /// <summary>Light top-left edges and dark bottom-right edges, so a flat tile reads as raised.</summary>
        void Bevel(RectTransform face)
        {
            var hiTop = K.Img(face, "HiTop", new Color(1, 1, 1, .3f)); K.Place(hiTop.rectTransform, 0, .9f, 1, 1); hiTop.raycastTarget = false;
            var hiLeft = K.Img(face, "HiLeft", new Color(1, 1, 1, .3f)); K.Place(hiLeft.rectTransform, 0, 0, .1f, .9f); hiLeft.raycastTarget = false;
            var loBot = K.Img(face, "LoBottom", new Color(0, 0, 0, .5f)); K.Place(loBot.rectTransform, .1f, 0, 1, .12f); loBot.raycastTarget = false;
            var loRight = K.Img(face, "LoRight", new Color(0, 0, 0, .5f)); K.Place(loRight.rectTransform, .88f, .12f, 1, .9f); loRight.raycastTarget = false;
            var shade = K.Raw(face, "Shade", Theme.Vignette, new Color(0, 0, 0, .45f));
        }

        void DrawFlip(FlipGrid f)
        {
            for (int i = 0; i < 36; i++)
            {
                var face = Raised(GridCell(i, 6, f.Fixed[i] ? SteelDark : Steel), i);
                if (f.Cells[i] >= 0) Sphere(face, f.Cells[i] == 0 ? Orange : Blue, .14f);
                if (f.Fixed[i]) { var rv = K.Raw(face, "Rivet", Theme.Circle, Theme.Hex("8a8790")); K.Place(rv.rectTransform, .82f, .82f, .92f, .92f); }
            }
        }

        void DrawPixel(PixelPop p)
        {
            const float clue = .2f; // clue band on the left and top
            for (int k = 0; k < 5; k++)
            {
                var rc = Box("RowClue", 0, clue + k * (1 - clue) / 5, clue - .01f, clue + (k + 1) * (1 - clue) / 5);
                K.Inked(K.Label(rc, string.Join(" ", p.RowClues[k].Select(x => x.ToString()).ToArray()), Theme.Display, 24, Cream, TextAnchor.MiddleRight, true), 1.5f, null, false);
                var cc = Box("ColClue", clue + k * (1 - clue) / 5, 0, clue + (k + 1) * (1 - clue) / 5, clue - .01f);
                K.Inked(K.Label(cc, string.Join("\n", p.ColClues[k].Select(x => x.ToString()).ToArray()), Theme.Display, 22, Cream, TextAnchor.LowerCenter, true), 1.5f, null, false);
            }
            for (int i = 0; i < 25; i++)
            {
                var cell = GridCell(i, 5, p.Cells[i] == 1 ? Theme.Hex("131116") : SteelLight, clue, clue, 1, 1);
                var face = p.Cells[i] == 1 ? Pressed(cell) : Raised(cell, i);
                if (p.Cells[i] == 2) K.Inked(CellText(face, "X", new Color(.95f, .91f, .82f, .8f), 26), 2, null, false);
            }
        }

        static readonly Color[] CageColors = { Theme.Hex("4f4a58"), Theme.Hex("2f5568"), Theme.Hex("6a4a32"), Theme.Hex("3b6141"), Theme.Hex("5f3a58") };

        void DrawCrunch(NumberCrunch c)
        {
            // Give each cage its own colour (neighbouring cages always differ) and bevel only a cage's
            // outer edges, so every cage reads as one raised slab separated by deep black gaps.
            var col = new int[c.Cages.Count];
            for (int k = 0; k < c.Cages.Count; k++)
            {
                var used = new System.Collections.Generic.HashSet<int>();
                for (int j = 0; j < k; j++)
                    foreach (var a in c.Cages[k].CellsIn) foreach (var b in c.Cages[j].CellsIn)
                            if (Math.Abs(a / 4 - b / 4) + Math.Abs(a % 4 - b % 4) == 1) used.Add(col[j]);
                int pick = 0; while (used.Contains(pick)) pick++; col[k] = pick % CageColors.Length;
            }
            const float w = .25f, gap = .018f;
            for (int i = 0; i < 16; i++)
            {
                int r = i / 4, q = i % 4, cg = c.CageOf[i];
                bool T = r == 0 || c.CageOf[i - 4] != cg, B = r == 3 || c.CageOf[i + 4] != cg, L = q == 0 || c.CageOf[i - 1] != cg, R = q == 3 || c.CageOf[i + 1] != cg;
                var cell = Box("Cell" + i, q * w + (L ? gap : 0), r * w + (T ? gap : 0), (q + 1) * w - (R ? gap : 0), (r + 1) * w - (B ? gap : 0));
                var face = cell.gameObject.AddComponent<Image>(); face.color = CageColors[col[cg]];
                var g = K.Raw(cell, "Grunge", Theme.Grunge, new Color(1, 1, 1, .9f));
                g.uvRect = new UnityEngine.Rect((cg * .173f) % .6f + (q * .09f), (cg * .311f) % .6f + (r * .09f), .3f, .3f);
                const float e = .09f;
                if (T) { var x = K.Img(cell, "HiTop", new Color(1, 1, 1, .3f)); K.Place(x.rectTransform, 0, 1 - e, 1, 1); x.raycastTarget = false; }
                if (L) { var x = K.Img(cell, "HiLeft", new Color(1, 1, 1, .3f)); K.Place(x.rectTransform, 0, 0, e, T ? 1 - e : 1); x.raycastTarget = false; }
                if (B) { var x = K.Img(cell, "LoBottom", new Color(0, 0, 0, .55f)); K.Place(x.rectTransform, L ? e : 0, 0, 1, e * 1.2f); x.raycastTarget = false; }
                if (R) { var x = K.Img(cell, "LoRight", new Color(0, 0, 0, .55f)); K.Place(x.rectTransform, 1 - e * 1.2f, B ? e * 1.2f : 0, 1, T ? 1 - e : 1); x.raycastTarget = false; }
                int ii = i; K.Button(cell, () => TapCell(ii));

                if (c.Cells[i] > 0)
                {
                    var num = K.Inked(CellText(cell, c.Cells[i].ToString(), Cream, 46), 3, null, false);
                    K.Place(num.rectTransform, 0, 0, 1, .82f);
                }
                var cage = c.Cages[cg];
                if (cage.CellsIn[0] == i)
                {
                    var plate = K.Img(cell, "LabelPlate", Color.black); plate.raycastTarget = false;
                    plate.rectTransform.anchorMin = plate.rectTransform.anchorMax = new Vector2(0, 1); plate.rectTransform.pivot = new Vector2(0, 1);
                    plate.rectTransform.anchoredPosition = new Vector2(5, -5); plate.rectTransform.sizeDelta = new Vector2(46, 24);
                    K.Label(plate.transform, cage.Target + cage.Op, Theme.Display, 17, Theme.Yellow, TextAnchor.MiddleCenter, true);
                }
            }
        }

        // ---------- Golf solitaire ----------
        Golf golf;
        void StartGolf(long seed)
        {
            golf = new Golf(seed);
            Show(() =>
            {
                golf = golf ?? new Golf(seed);
                var area = K.Rect(content, "Golf"); K.Place(area, 0, 0, 1, 1, 12);
                var head = K.Strip(K.Rect(area, "Head"), true, 52);
                var back = K.Rect(head, "Back"); back.anchorMin = new Vector2(0, 0); back.anchorMax = new Vector2(0, 1); back.pivot = new Vector2(0, .5f); back.sizeDelta = new Vector2(48, -4);
                K.TextButton(back, "‹", Theme.News, Theme.Hex("141414"), () => GoTab("cards"), 30);
                var title = K.Inked(K.Label(head, "GOLF", Theme.Display, 32, Theme.Ink, TextAnchor.MiddleLeft, true), 3, Theme.Cards);
                title.rectTransform.offsetMin = new Vector2(60, 0);
                var boardArea = K.Rect(area, "BoardArea"); boardArea.offsetMax = new Vector2(0, -60);
                var frame = K.Rect(boardArea, "Frame");
                var fit = frame.gameObject.AddComponent<AspectRatioFitter>(); fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent; fit.aspectRatio = .8f;
                board = frame;
                DrawGolf();
            }, "cards");
        }

        RectTransform CardAt(Card c, float x0, float yTop, float w, float h, bool playable, Action onTap)
        {
            var rt = Box("Card", x0, yTop, x0 + w, yTop + h);
            var sh = K.Img(rt, "Shadow", Color.black); sh.rectTransform.offsetMin = new Vector2(2, -2); sh.rectTransform.offsetMax = new Vector2(2, -2); sh.raycastTarget = false;
            var edge = K.Img(rt, "Edge", playable ? Theme.Hex("12b5a2") : Color.black);
            var face = K.Img(rt, "Face", Theme.News); K.Place(face.rectTransform, 0, 0, 1, 1, playable ? 3 : 1.5f);
            var col = c.Red ? Theme.Pow : Theme.Hex("141414");
            var rank = K.Label(face.transform, c.ToString().Substring(0, c.ToString().Length - 1), Theme.Display, 22, col, TextAnchor.UpperLeft, true);
            K.Place(rank.rectTransform, .08f, .5f, 1, 1);
            var suit = K.Label(face.transform, c.ToString().Substring(c.ToString().Length - 1), Theme.Symbols, 22, col, TextAnchor.LowerRight, true);
            K.Place(suit.rectTransform, 0, 0, .94f, .55f);
            if (onTap != null) K.Button(rt, onTap);
            return rt;
        }

        void DrawGolf()
        {
            if (golf == null || board == null) return;
            K.Clear(board);
            float w = .13f, h = w * 1.4f * .8f, gap = (1 - 7 * w) / 8, step = h * .42f;
            for (int c = 0; c < 7; c++)
            {
                var col = golf.Columns[c]; int cc = c;
                for (int k = 0; k < col.Count; k++)
                {
                    bool top = k == col.Count - 1;
                    CardAt(col[k], gap + c * (w + gap), k * step, w, h, top && golf.CanPlay(c), top ? (Action)(() =>
                    {
                        if (!golf.Play(cc)) { Toast("Needs to be one higher or lower"); return; }
                        DrawGolf(); if (golf.IsWon) { AddFuel(15); Burst("CLEARED!", () => Interstitial(() => GoTab("cards"))); }
                    }) : null);
                }
            }
            // Deck and pile.
            float y = .66f, cw = .2f, ch = cw * 1.4f * .8f;
            var deck = Box("Deck", .27f, y, .27f + cw, y + ch);
            var dIn = K.Panel(deck, Theme.Pow, 3, 2, .9f);
            CellText(dIn, golf.Stock.Count > 0 ? golf.Stock.Count.ToString() : "–", Theme.Ink, 30);
            K.Button(deck, () => { if (!golf.Draw()) Toast("Deck is empty"); DrawGolf(); });
            CardAt(golf.Top, .53f, y, cw, ch, false, null);

            var status = Box("Status", 0, .9f, 1, 1);
            if (golf.IsStuck && !golf.IsWon)
            {
                var l = K.Rect(status, "Undo"); K.Place(l, .02f, 0, .49f, 1);
                K.TextButton(l, "AD: Undo 3 moves", Theme.Yellow, Theme.Hex("141414"), () => Rewarded("undo", () => { golf.Undo(3); DrawGolf(); }), 18);
                var r = K.Rect(status, "New"); K.Place(r, .51f, 0, .98f, 1);
                K.TextButton(r, "New deal", Theme.Cards, Theme.Ink, () => StartGolf(DateTime.Now.Ticks), 18);
            }
            else
            {
                var l = K.Rect(status, "Undo"); K.Place(l, .3f, 0, .7f, 1);
                K.TextButton(l, "AD: Undo", Theme.Yellow, Theme.Hex("141414"), () => Rewarded("undo", () => { golf.Undo(1); DrawGolf(); }), 18);
            }
        }

        // ---------- Four Down ----------
        FourDown four; Text fourStatus; int lastDrop = -1;
        void StartFourDown()
        {
            four = new FourDown(); lastDrop = -1;
            Show(() =>
            {
                four = four ?? new FourDown();
                var area = K.Rect(content, "Four"); K.Place(area, 0, 0, 1, 1, 12);
                var head = K.Strip(K.Rect(area, "Head"), true, 52);
                var back = K.Rect(head, "Back"); back.anchorMin = new Vector2(0, 0); back.anchorMax = new Vector2(0, 1); back.pivot = new Vector2(0, .5f); back.sizeDelta = new Vector2(48, -4);
                K.TextButton(back, "‹", Theme.News, Theme.Hex("141414"), () => GoTab("friends"), 30);
                var title = K.Inked(K.Label(head, "FOUR DOWN \u00b7 PRACTICE", Theme.Display, 30, Theme.Ink, TextAnchor.MiddleLeft, true), 3, Theme.Friends);
                title.rectTransform.offsetMin = new Vector2(60, 0);
                K.Label(K.Strip(K.Rect(area, "Rules"), true, 44, 56), "You're orange, the computer is yellow. Get four in a row across, down or diagonally. Tap a column to drop.", Theme.Body, 17, Theme.Soft, TextAnchor.UpperLeft, true);
                fourStatus = K.Inked(K.Label(K.Strip(K.Rect(area, "Status"), true, 40, 104), "", Theme.Display, 26, Theme.Ink, TextAnchor.MiddleCenter, true), 3, Theme.Pow);
                var boardArea = K.Rect(area, "BoardArea"); boardArea.offsetMin = new Vector2(0, 70); boardArea.offsetMax = new Vector2(0, -150);
                var frame = K.Rect(boardArea, "Frame");
                var fit = frame.gameObject.AddComponent<AspectRatioFitter>(); fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent; fit.aspectRatio = 7f / 6f;
                var inner = K.Panel(frame, Theme.Hex("2a0a18"), 7, 3, .6f);
                frame.Find("Shadow").GetComponent<Image>().color = Theme.Friends;
                board = K.Rect(inner, "Board"); K.Place(board, 0, 0, 1, 1, 6);
                var buttons = K.Strip(K.Rect(area, "Buttons"), false, 56, 4);
                var rm = K.Rect(buttons, "Rematch"); K.Place(rm, 0, 0, .5f, 1); rm.offsetMax = new Vector2(-6, 0);
                K.TextButton(rm, "Rematch", Theme.Friends, Theme.Ink, () => { P.SarahYourTurn = true; Save(); StartFourDown(); });
                var dn = K.Rect(buttons, "Done"); K.Place(dn, .5f, 0, 1, 1); dn.offsetMin = new Vector2(6, 0);
                K.TextButton(dn, "Done", Theme.News, Theme.Hex("141414"), () => GoTab("friends"));
                DrawFour();
            }, "friends");
        }

        void DrawFour()
        {
            if (four == null || board == null) return;
            K.Clear(board);
            for (int i = 0; i < FourDown.W * FourDown.H; i++)
            {
                int c = i % FourDown.W, r = i / FourDown.W, cc = c;
                var cell = Box("Hole", c / 7f, r / 6f, (c + 1) / 7f, (r + 1) / 6f);
                int v = four.Board[i];
                var ring = K.Raw(cell, "Ring", Theme.Circle, Color.black); K.Place(ring.rectTransform, .06f, .06f, .94f, .94f);
                var hole = K.Raw(cell, "Hole", Theme.Circle, v == 1 ? Orange : v == 2 ? Theme.Yellow : Theme.Hex("0a0a0f"));
                K.Place(hole.rectTransform, .13f, .13f, .87f, .87f);
                if (i == lastDrop) { var hl = K.Raw(cell, "Last", Theme.Circle, new Color(1, 1, 1, .25f)); K.Place(hl.rectTransform, .3f, .3f, .7f, .7f); }
                K.Button(cell, () => TapColumn(cc));
            }
            string them = onlineGame != null ? (string.IsNullOrEmpty(onlineGame.opponent_name) ? "YOUR FRIEND" : onlineGame.opponent_name.ToUpperInvariant()) : "THE COMPUTER";
            fourStatus.text = four.Winner == 1 ? "POW! YOU BEAT " + them + "!" : four.Winner == 2 ? them + " WINS THIS ROUND" : four.Winner == 3 ? "DRAW!"
                : four.Turn == 1 ? "YOUR TURN" : onlineGame != null ? "WAITING ON " + them : "THE COMPUTER IS THINKING...";
        }

        void TapColumn(int c)
        {
            if (onlineGame != null) { OnlineTap(c); return; }
            if (four == null || four.Winner != 0 || four.Turn != 1 || four.Board[c] != 0) return;
            lastDrop = four.Move(c); DrawFour();
            if (four.Winner != 0) { FourOver(); return; }
            var game = four;
            StartCoroutine(After(.9f, () =>
            {
                if (four != game) return; // screen changed
                lastDrop = four.Move(four.AiColumn(new Rng(DateTime.Now.Ticks))); DrawFour();
                if (four.Winner != 0) FourOver();
            }));
        }

        void FourOver()
        {
            if (four.Winner == 1) P.SarahWins++; else if (four.Winner == 2) P.SarahLosses++;
            P.SarahYourTurn = false; Save();
            if (four.Winner == 1) { AddFuel(15); Burst("POW!", () => Interstitial(null)); } else Interstitial(null);
        }
    }
}
