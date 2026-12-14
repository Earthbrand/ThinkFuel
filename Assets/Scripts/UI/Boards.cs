// Think Fuel game boards: the puzzles, Golf solitaire and Four Down.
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
        IPuzzle playing; bool playingDaily; int playingIndex; string playingTab = "puzzles";
        string playingPackGame; int playingPack = -1;   // set while playing a puzzle from a pack
        float startTime; Text timerText; RectTransform board;
        bool timerRunning;
        // Hinted squares (square -> what it showed right after the hint) and squares "Check" marked wrong.
        readonly System.Collections.Generic.Dictionary<int, int> hinted = new System.Collections.Generic.Dictionary<int, int>();
        readonly System.Collections.Generic.HashSet<int> wrong = new System.Collections.Generic.HashSet<int>();
        Text checkLabel;
        static readonly Color HintColour = Theme.Hex("7cff4f"), WrongColour = Theme.Hex("ff2a2a");
        static readonly Color Line = Color.black, Cell = Theme.Hex("f6f1e4"), CellFixed = Theme.Hex("d6cfbd");
        static readonly Color[] Zones = { Theme.Hex("a8323e"), Theme.Hex("c98a1e"), Theme.Hex("2b6f93"), Theme.Hex("4d7d36"), Theme.Hex("6a4793"), Theme.Hex("b5562a"), Theme.Hex("2a8077") };
        static readonly Color Orange = Theme.Hex("ff7a00"), Blue = Theme.Hex("2f6bff"), PathRed = Theme.Hex("c8102e");

        /// <summary>Opens a puzzle. packGame/pack are set when it comes from a puzzle pack.</summary>
        void StartPuzzle(IPuzzle p, bool daily, int index, string packGame = null, int pack = -1)
        {
            Show(() =>
            {
                racing = raceNext; raceNext = null;
                playing = p; playingDaily = daily; playingIndex = index; startTime = Time.time; timerRunning = true;
                playingPackGame = packGame; playingPack = pack;
                hinted.Clear(); wrong.Clear(); wordSel = -1; wordEnd = -1;
                bool word = IsWordGame(p);
                playingTab = racing != null ? "friends" : daily ? "daily" : word ? "words" : "puzzles";
                var accent = racing != null ? Theme.Friends : daily ? Theme.Daily : word ? Theme.Words : Theme.Puzzles;
                if (racing != null) { startTime = Time.time - racing.elapsed / 1000f; raceHints = 0; }
                var area = K.Rect(content, "Puzzle"); K.Place(area, 0, 0, 1, 1, 12);
                var head = K.Strip(K.Rect(area, "Head"), true, 52);
                var back = K.Rect(head, "Back"); back.anchorMin = new Vector2(0, 0); back.anchorMax = new Vector2(0, 1); back.pivot = new Vector2(0, .5f); back.sizeDelta = new Vector2(48, -4);
                K.TextButton(back, "‹", Theme.News, Theme.Hex("141414"), LeavePuzzle, 30);
                string heading = racing != null ? "RACE · " + p.Name.ToUpperInvariant() : packGame != null ? p.Name.ToUpperInvariant() + " · " + Lv.Names[Packs.LevelOf(index)].ToUpperInvariant() + " " + (index % 3 + 1) : p.Name.ToUpperInvariant();
                var title = K.Inked(K.Label(head, heading, Theme.Display, 32, Theme.Ink, TextAnchor.MiddleLeft, true), 3, accent);
                title.rectTransform.offsetMin = new Vector2(60, 0); title.rectTransform.offsetMax = new Vector2(-96, 0);
                TimerBox(head);

                // Tall boards (keyboards, number pads) need the room: they show a one-line rule with a button for the rest.
                bool tall = IsTall(p);
                float rulesH = tall ? 36 : 66;
                var rulesRt = K.Strip(K.Rect(area, "Rules"), true, rulesH, 58);
                if (tall)
                {
                    rulesRt.offsetMax = new Vector2(-92, rulesRt.offsetMax.y);
                    var more = K.Rect(area, "RulesButton"); K.Strip(more, true, rulesH, 58);
                    more.anchorMin = new Vector2(1, more.anchorMin.y); more.offsetMin = new Vector2(-86, more.offsetMin.y);
                    K.TextButton(more, "RULES", Theme.Panel, Theme.Ink, () => Dialog(p.Name.ToUpperInvariant(), p.Rules, new[] { "GOT IT" }, new Action[] { CloseDialog }, new[] { accent }), 15);
                }
                var rules = K.Label(rulesRt, tall ? p.Rules.Split('.')[0] + "." : p.Rules, Theme.Body, 17, Theme.Soft, TextAnchor.UpperLeft, true);

                var boardArea = K.Rect(area, "BoardArea"); boardArea.offsetMin = new Vector2(0, 72); boardArea.offsetMax = new Vector2(0, -(rulesH + 66));
                var frame = K.Rect(boardArea, "Frame");
                var fit = frame.gameObject.AddComponent<AspectRatioFitter>(); fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
                fit.aspectRatio = IsTall(p) ? .82f : 1; // room for a keyboard, number pad or word list
                var inner = K.Panel(frame, Theme.News, 7, 3, 0);
                frame.Find("Shadow").GetComponent<Image>().color = accent;
                board = K.Rect(inner, "Board"); K.Place(board, 0, 0, 1, 1, 8);

                // Hint (watch an ad) | Check (spend a credit, or an ad when out) | Reset. Word games have no Check,
                // except Crossword, where it marks wrong letters.
                bool noCheck = word && !(p is Crossword);
                var buttons = K.Strip(K.Rect(area, "Buttons"), false, 56, 4);
                float third = noCheck ? .5f : 1 / 3f;
                var h = K.Rect(buttons, "Hint"); K.Place(h, 0, 0, third, 1); h.offsetMax = new Vector2(-4, 0);
                if (P.FreeHints > 0)
                    K.TextButton(h, "Hint (" + P.FreeHints + " free)", Theme.Yellow, Theme.Hex("141414"), () => { if (playing == p) { P.FreeHints--; Save(); GiveHint(p); } }, 18);
                else K.TextButton(h, P.IsVip ? "Hint" : "AD: Hint", Theme.Yellow, Theme.Hex("141414"), () => Rewarded("a hint", () => { if (playing == p) GiveHint(p); }), 20);
                checkLabel = null;
                if (!noCheck)
                {
                    var c = K.Rect(buttons, "Check"); K.Place(c, 1 / 3f, 0, 2 / 3f, 1); c.offsetMin = new Vector2(4, 0); c.offsetMax = new Vector2(-4, 0);
                    checkLabel = K.TextButton(c, "Check", WrongColour, Theme.Ink, () => Check(p), 20).GetComponentInChildren<Text>();
                    UpdateCheckLabel();
                }
                var r = K.Rect(buttons, "Reset"); K.Place(r, noCheck ? .5f : 2 / 3f, 0, 1, 1); r.offsetMin = new Vector2(4, 0);
                K.TextButton(r, "Reset", Theme.News, Theme.Hex("141414"), () => { p.Reset(); hinted.Clear(); wrong.Clear(); DrawBoard(); }, 20);
                DrawBoard();
            }, raceNext != null ? "friends" : daily ? "daily" : IsWordGame(p) ? "words" : "puzzles");
        }

        /// <summary>The puzzle screen's back button: to the pack it came from, else its section.</summary>
        void LeavePuzzle()
        {
            if (racing != null)
            {
                Dialog("LEAVE THE RACE?", "Your clock keeps running while you're away. Come back from the PvP tab to finish.",
                    new[] { "KEEP RACING", "LEAVE" }, new Action[] { CloseDialog, () => { CloseDialog(); racing = null; GoTab("friends"); } }, new[] { Theme.Friends, Theme.Panel });
                return;
            }
            string g = playingPackGame; int pk = playingPack; string tab = playingTab;
            if (g != null) Show(() => PackScreen(g, pk), tab); else GoTab(tab);
        }

        void Update()
        {
            if (timerRunning && timerText != null) timerText.text = Clock(Mathf.FloorToInt(Time.time - startTime));
            AccountTick();
            WordKeys();
            BadgeTick();
        }

        /// <summary>The running clock at the top right of a puzzle or card game.</summary>
        void TimerBox(RectTransform head)
        {
            var tRt = K.Rect(head, "Timer"); tRt.anchorMin = new Vector2(1, .15f); tRt.anchorMax = new Vector2(1, .85f); tRt.pivot = new Vector2(1, .5f); tRt.sizeDelta = new Vector2(86, 0);
            var tIn = K.Panel(tRt, Color.black, 3, 2, 0);
            timerText = K.Label(tIn, "0:00", Theme.Display, 22, Theme.Yellow, TextAnchor.MiddleCenter, true);
            timerText.verticalOverflow = VerticalWrapMode.Overflow; // the box is shorter than a full line of Anton
            tRt.gameObject.SetActive(ShowTimer);   // Settings can hide it; it still counts
        }

        void GiveHint(IPuzzle p)
        {
            if (racing != null) { raceHints++; Toast("Hint: +" + RaceHintSeconds + " seconds on your race time"); }
            wrong.Clear();
            foreach (var cell in p.Hint()) hinted[cell] = p.StateOf(cell);
            DrawBoard();
            if (p.IsSolved()) Solved();
        }

        /// <summary>Marks every square that doesn't match the answer in red. Costs a credit; with none left, an ad.</summary>
        void Check(IPuzzle p)
        {
            if (P.Credits > 0) { P.Credits--; Save(); RunCheck(p); }
            else Rewarded("a check", () => { if (playing == p) RunCheck(p); });
        }

        void RunCheck(IPuzzle p)
        {
            wrong.Clear(); foreach (var cell in p.Wrong()) wrong.Add(cell);
            DrawBoard(); UpdateCheckLabel();
            Sfx.Play(wrong.Count == 0 ? "good" : "error");
            Toast(wrong.Count == 0 ? "Nothing wrong so far. Keep going!" : wrong.Count + (wrong.Count == 1 ? " square is" : " squares are") + " wrong (marked in red)");
        }

        void UpdateCheckLabel()
        {
            if (checkLabel != null) checkLabel.text = P.Credits > 0 ? "CHECK · " + P.Credits : "AD: CHECK";
        }

        /// <summary>Frames hinted squares in green and wrong squares in red, on top of whatever board is drawn.
        /// Every board names its squares "Cell0", "Cell1", ...</summary>
        void DrawMarks()
        {
            if (playing == null || board == null) return;
            foreach (var kv in hinted)
                if (playing.StateOf(kv.Key) == kv.Value) Mark(kv.Key, HintColour, .22f);
            foreach (var cell in wrong) Mark(cell, WrongColour, .3f);
        }

        void Mark(int cell, Color c, float tint)
        {
            // Search from the end: the old squares are still there (destroyed at the end of the frame) before the new ones.
            RectTransform rt = null; string name = "Cell" + cell;
            for (int k = board.childCount - 1; k >= 0 && rt == null; k--) if (board.GetChild(k).name == name) rt = (RectTransform)board.GetChild(k);
            if (rt == null) return;
            var m = K.Rect(rt, "Mark");
            var fill = K.Img(m, "Tint", new Color(c.r, c.g, c.b, tint)); fill.raycastTarget = false;
            const float e = .09f;
            foreach (var r in new[] { new[] { 0, 0, 1, e }, new[] { 0, 1 - e, 1, 1 }, new[] { 0, 0, e, 1 }, new[] { 1 - e, 0, 1, 1 } })
            {
                var edge = K.Img(m, "Edge", c); edge.raycastTarget = false;
                K.Place(edge.rectTransform, r[0], r[1], r[2], r[3]);
            }
            m.SetAsLastSibling();
        }

        void TapCell(int i)
        {
            if (playing == null) return;
            playing.Tap(i); wrong.Clear(); Sfx.Play("piece_place"); DrawBoard();
            if (playing.IsSolved()) Solved();
        }

        void Solved()
        {
            int secs = Mathf.FloorToInt(Time.time - startTime); var p = playing; playing = null; timerRunning = false;
            var groups = p as FourGroups; if (groups != null) secs += groups.Mistakes * FourGroups.PenaltySeconds;   // wrong guesses add time
            if (racing != null) { RaceSolved(secs); return; }
            P.Credits++; // every solved puzzle earns a Check credit
            string packGame = playingPackGame; int pack = playingPack, packIndex = playingIndex;
            // Five Letters is scored on guesses, not time: its "seconds" are the number of guesses.
            var five = p as FiveLetters;
            int result = five != null ? five.Turns : secs;
            if (packGame != null) { P.RecordPack(packGame, pack, packIndex, result); Save(); SubmitPack(packGame, pack, packIndex, result); }
            if (playingDaily) { P.RecordDaily(playingIndex, Daily.TypesFor(DateTime.Today)[playingIndex], result, false); SubmitDaily(playingIndex, secs, five != null ? five.Turns : 0); }
            if (five != null) Toast("Solved in " + five.Turns + " guess" + (five.Turns == 1 ? "" : "es") + (five.Turns <= five.Tries ? ": under par!" : ""));
            Sfx.Play("puzzle_solve");
            bool up = AddFuel(playingDaily ? FuelDaily : FuelPuzzle);
            string[] words = { "SOLVED!", "POW!", "ZAP!", "KABOOM!" };
            bool all = playingDaily && DailyDoneCount() == Daily.Count; bool daily = playingDaily;
            Burst(words[rand.Next(words.Length)], () =>
            {
                string tab = playingTab;
                Action back = () =>
                {
                    if (packGame != null) Show(() => PackScreen(packGame, pack), tab); else GoTab(tab);
                };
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
            var t = K.Label(cell, s, font ?? Theme.Grid, (int)size, c, TextAnchor.MiddleCenter, true); return t;
        }

        /// <summary>One square of an n-by-n grid inside [x0,x1]x[y0,y1] (fractions, y from top), tappable.</summary>
        RectTransform GridCell(int i, int n, Color c, float x0 = 0, float y0 = 0, float x1 = 1, float y1 = 1, bool tappable = true)
        {
            float w = (x1 - x0) / n, h = (y1 - y0) / n; int r = i / n, col = i % n;
            var rt = Box("Cell" + i, x0 + col * w, y0 + r * h, x0 + (col + 1) * w, y0 + (r + 1) * h);
            var bg = K.Img(rt, "Line", Line); bg.raycastTarget = false;
            var face = K.Img(rt, "Face", c); K.Place(face.rectTransform, 0, 0, 1, 1, 1);
            face.raycastTarget = tappable;
            if (tappable) { int ii = i; K.Button(rt, () => TapCell(ii)); }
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

        /// <summary>Makes the whole board take finger presses and drags (see GridDrag) instead of per-square buttons.</summary>
        void BoardDrag(int n, float x0, float y0, float strictness, Action<int, bool> onCell, float x1 = 1, float y1 = 1, Action onUp = null)
        {
            var hit = board.GetComponent<Image>(); if (hit == null) hit = board.gameObject.AddComponent<Image>();
            hit.color = new Color(0, 0, 0, 0);
            var d = board.GetComponent<GridDrag>(); if (d == null) d = board.gameObject.AddComponent<GridDrag>();
            d.n = n; d.x0 = x0; d.y0 = y0; d.x1 = x1; d.y1 = y1; d.strictness = strictness; d.onCell = onCell; d.onUp = onUp;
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
            else if (playing is WordSearch) DrawSearch((WordSearch)playing);
            else if (playing is FiveLetters) DrawFive((FiveLetters)playing);
            else if (playing is WordHive) DrawHive((WordHive)playing);
            else if (playing is Crossword) DrawCross((Crossword)playing);
            else if (playing is Scramble) DrawScramble((Scramble)playing);
            else if (playing is FourGroups) DrawGroups((FourGroups)playing);
            else if (playing is NineLock) DrawNine((NineLock)playing);
            else if (playing is Bridges) DrawBridges((Bridges)playing);
            else if (playing is Circuits) DrawCircuits((Circuits)playing);
            DrawMarks();
        }

        void DrawZip(ZipLine z)
        {
            int n = z.Size; float w = 1f / n; var head = z.Path.Count > 0 ? z.Path[z.Path.Count - 1] : -1;
            // Finger input for the whole board: press and drag to draw the line (GridDrag below).
            BoardDrag(n, 0, 0, .38f, ZipInput);
            for (int i = 0; i < n * n; i++)
            {
                var face = Raised(GridCell(i, n, i == head ? PathHead : z.Path.Contains(i) ? PathTile : Theme.Hex("3b3944"), 0, 0, 1, 1, false), i);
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

        /// <summary>Called by GridDrag with the square under the finger. down = the finger just touched.</summary>
        internal void ZipInput(int cell, bool down)
        {
            var z = playing as ZipLine; if (z == null) return;
            if (down ? z.Press(cell) : z.DragTo(cell))
            {
                wrong.Clear();
                DrawBoard();
                if (playing.IsSolved()) Solved();
            }
        }

        void DrawSpark(SparkDrop s)
        {
            // Raised, worn tiles sitting in deep black trenches between zones.
            int n = s.Size;
            for (int i = 0; i < n * n; i++)
            {
                var cell = GridCell(i, n, Zones[s.Region[i] % Zones.Length]);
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
            GroupBorders(n, s.Region, .016f);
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

        static Texture2D arrowDown, arrowRight;
        int pixelPaint; // the state a drag paints (shade, X or empty), set by the square the finger first touched

        void DrawPixel(PixelPop p)
        {
            int n = p.Size;
            float clue = n <= 5 ? .25f : n <= 7 ? .28f : .3f, gap = .012f; // clue bands on the left and top
            float w = (1 - clue) / n;
            int most = Math.Max(3, (n + 1) / 2);   // the most numbers a clue can hold
            if (arrowDown == null)
            {
                arrowDown = Shapes.Polygon(64, new[] { new Vector2(.08f, .92f), new Vector2(.92f, .92f), new Vector2(.5f, .12f) });
                arrowRight = Shapes.Polygon(64, new[] { new Vector2(.08f, .08f), new Vector2(.08f, .92f), new Vector2(.88f, .5f) });
            }
            var accent = playingDaily ? Theme.Daily : Theme.Puzzles;
            for (int k = 0; k < n; k++)
            {
                // Column clue: a worn slab above the column, numbers stacked top to bottom, arrow pointing down into it.
                bool cDone = p.ColDone(k);
                var cs = Box("ColClue", clue + k * w + gap, gap, clue + (k + 1) * w - gap, clue - gap);
                ClueSlab(cs, cDone, accent);
                var nums = p.ColClues[k]; float slot = .78f / most;
                for (int m = 0; m < nums.Count; m++)
                {
                    var t = K.Inked(K.Label(cs, nums[m].ToString(), Theme.Grid, 18, cDone ? Theme.Soft : Theme.Ink, TextAnchor.MiddleCenter, true), 1.5f, null, false);
                    // stacked from the bottom up, so the last number sits just above the arrow
                    K.Place(t.rectTransform, 0, .22f + (nums.Count - 1 - m) * slot, 1, .22f + (nums.Count - m) * slot);
                }
                var ad = K.Raw(cs, "Arrow", arrowDown, cDone ? new Color(1, 1, 1, .25f) : Theme.Yellow); K.Place(ad.rectTransform, .3f, .03f, .7f, .2f);

                // Row clue: a slab left of the row, numbers spaced out left to right, arrow pointing right into it.
                bool rDone = p.RowDone(k);
                var rs = Box("RowClue", gap, clue + k * w + gap, clue - gap, clue + (k + 1) * w - gap);
                ClueSlab(rs, rDone, accent);
                var rn = p.RowClues[k]; float cw = .8f / most;
                for (int m = 0; m < rn.Count; m++)
                {
                    var t = K.Inked(K.Label(rs, rn[m].ToString(), Theme.Grid, 18, rDone ? Theme.Soft : Theme.Ink, TextAnchor.MiddleCenter, true), 1.5f, null, false);
                    float right = .8f - (rn.Count - 1 - m) * cw; // right-aligned, next to the arrow
                    K.Place(t.rectTransform, right - cw, 0, right, 1);
                }
                var ar = K.Raw(rs, "Arrow", arrowRight, rDone ? new Color(1, 1, 1, .25f) : Theme.Yellow); K.Place(ar.rectTransform, .8f, .3f, .97f, .7f);
            }
            for (int i = 0; i < n * n; i++)
            {
                var cell = GridCell(i, n, p.Cells[i] == 1 ? Theme.Hex("131116") : SteelLight, clue, clue, 1, 1, false);
                var face = p.Cells[i] == 1 ? Pressed(cell) : Raised(cell, i);
                if (p.Cells[i] == 2) K.Inked(CellText(face, "X", new Color(.95f, .91f, .82f, .8f), 26), 2, null, false);
            }
            BoardDrag(n, clue, clue, .45f, PixelInput);
        }

        /// <summary>A worn clue slab in the board's frame colours; dimmed once its line matches the clue.</summary>
        void ClueSlab(RectTransform rt, bool done, Color accent)
        {
            var inner = K.Panel(rt, done ? Theme.Hex("141217") : Theme.Hex("221e26"), 2, 2, .55f);
            var stripe = K.Img(inner, "Accent", done ? new Color(accent.r, accent.g, accent.b, .25f) : accent); stripe.raycastTarget = false;
            K.Strip(stripe.rectTransform, true, 3);
            foreach (var g in rt.GetComponentsInChildren<Graphic>()) g.raycastTarget = false;
        }

        /// <summary>Pixel Pop finger input: the first square touched decides what the drag paints
        /// (empty -> shade -> X -> empty), and every square the finger crosses gets the same.</summary>
        void PixelInput(int cell, bool down)
        {
            var p = playing as PixelPop; if (p == null) return;
            if (down) pixelPaint = (p.Cells[cell] + 1) % 3;
            if (p.Paint(cell, pixelPaint))
            {
                wrong.Clear();
                DrawBoard();
                if (playing.IsSolved()) Solved();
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
                            if (Math.Abs(a / c.Size - b / c.Size) + Math.Abs(a % c.Size - b % c.Size) == 1) used.Add(col[j]);
                int pick = 0; while (used.Contains(pick)) pick++; col[k] = pick % CageColors.Length;
            }
            int n = c.Size; float w = 1f / n, gap = .072f / n, scale = 4f / n;
            for (int i = 0; i < n * n; i++)
            {
                int r = i / n, q = i % n, cg = c.CageOf[i];
                bool T = r == 0 || c.CageOf[i - n] != cg, B = r == n - 1 || c.CageOf[i + n] != cg, L = q == 0 || c.CageOf[i - 1] != cg, R = q == n - 1 || c.CageOf[i + 1] != cg;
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
                    var num = K.Inked(CellText(cell, c.Cells[i].ToString(), Cream, 46 * scale), 3 * scale, null, false);
                    K.Place(num.rectTransform, 0, 0, 1, .82f);
                }
                var cage = c.Cages[cg];
                if (cage.CellsIn[0] == i)
                {
                    var plate = K.Img(cell, "LabelPlate", Color.black); plate.raycastTarget = false;
                    plate.rectTransform.anchorMin = plate.rectTransform.anchorMax = new Vector2(0, 1); plate.rectTransform.pivot = new Vector2(0, 1);
                    plate.rectTransform.anchoredPosition = new Vector2(5 * scale, -5 * scale); plate.rectTransform.sizeDelta = new Vector2(46 * Mathf.Sqrt(scale), 24 * Mathf.Sqrt(scale));
                    K.Label(plate.transform, cage.Target + cage.Op, Theme.Grid, 14, Theme.Yellow, TextAnchor.MiddleCenter, true);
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
                title.rectTransform.offsetMin = new Vector2(60, 0); title.rectTransform.offsetMax = new Vector2(-96, 0);
                TimerBox(head); startTime = Time.time; timerRunning = true;
                var boardArea = K.Rect(area, "BoardArea"); boardArea.offsetMax = new Vector2(0, -60);
                var frame = K.Rect(boardArea, "Frame");
                var fit = frame.gameObject.AddComponent<AspectRatioFitter>(); fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent; fit.aspectRatio = .8f;
                board = frame;
                DrawGolf();
            }, "cards");
        }

        /// <summary>A rounded card image (sliced so the corners stay round at any size).</summary>
        static Image RoundImg(Transform parent, string name, Color c, float corner = 4)
        {
            var i = K.Img(parent, name, c);
            i.sprite = Shapes.Rounded(); i.type = Image.Type.Sliced; i.pixelsPerUnitMultiplier = 20f / corner;
            return i;
        }

        static readonly string[] RankText = { "", "A", "2", "3", "4", "5", "6", "7", "8", "9", "10", "J", "Q", "K" };
        static readonly string[] SuitText = { "\u2660", "\u2665", "\u2666", "\u2663" };

        /// <summary>A playing card. The rank and suit sit together across the top, so they still read when cards
        /// overlap in a column; the middle has a big suit (or a framed J, Q, K).</summary>
        RectTransform CardAt(Card c, float x0, float yTop, float w, float h, bool playable, Action onTap)
        {
            var rt = Box("Card", x0, yTop, x0 + w, yTop + h);
            var sh = RoundImg(rt, "Shadow", new Color(0, 0, 0, .55f)); sh.rectTransform.offsetMin = new Vector2(1.5f, -2.5f); sh.rectTransform.offsetMax = new Vector2(1.5f, -2.5f); sh.raycastTarget = false;
            var edge = RoundImg(rt, "Edge", playable ? Theme.Hex("12b5a2") : Theme.Hex("3b332b"));
            var face = RoundImg(rt, "Face", Theme.Hex("fbf7ec")); K.Place(face.rectTransform, 0, 0, 1, 1, playable ? 2.5f : 1f);
            // A faint warm shade toward the bottom, like card stock under a lamp.
            var shade = K.Raw(face.transform, "Shade", Theme.FadeDown, new Color(.55f, .42f, .25f, .14f)); K.Place(shade.rectTransform, .04f, .02f, .96f, .5f); shade.raycastTarget = false;
            var col = c.Red ? Theme.Hex("c8102e") : Theme.Hex("161616");
            string rank = RankText[c.Rank], suit = SuitText[c.Suit];
            // Corner: rank then suit, along the top.
            var rk = K.Label(face.transform, rank, Theme.Grid, 30, col, TextAnchor.UpperLeft, true);
            K.Place(rk.rectTransform, .07f, .76f, rank.Length > 1 ? .66f : .5f, .98f); rk.resizeTextMinSize = 6; rk.raycastTarget = false;
            var cs = K.Label(face.transform, suit, Theme.Symbols, 30, col, TextAnchor.UpperRight, true);
            K.Place(cs.rectTransform, .52f, .76f, .94f, .98f); cs.resizeTextMinSize = 6; cs.raycastTarget = false;
            if (c.Rank >= 11)
            {
                // Face cards: the letter in a framed panel with a small suit.
                var frame = RoundImg(face.transform, "Frame", Color.Lerp(col, Color.white, .78f), 3); K.Place(frame.rectTransform, .16f, .07f, .84f, .56f);   // below the strip that shows when the card is covered frame.raycastTarget = false;
                var ring = RoundImg(frame.transform, "Ring", col, 3); K.Place(ring.rectTransform, 0, 0, 1, 1); ring.raycastTarget = false;
                var fill = RoundImg(frame.transform, "Fill", Color.Lerp(col, Color.white, .86f), 2.5f); K.Place(fill.rectTransform, 0, 0, 1, 1, 1.5f); fill.raycastTarget = false;
                var big = K.Inked(K.Label(frame.transform, rank, Theme.Display, 40, col, TextAnchor.MiddleCenter, true), 1.2f, new Color(0, 0, 0, .25f), false);
                K.Place(big.rectTransform, .05f, .22f, .95f, .98f); big.raycastTarget = false;
                var small = K.Label(frame.transform, suit, Theme.Symbols, 20, col, TextAnchor.MiddleCenter, true);
                K.Place(small.rectTransform, .2f, .02f, .8f, .34f); small.raycastTarget = false;
            }
            else
            {
                var pip = K.Label(face.transform, suit, Theme.Symbols, 56, col, TextAnchor.MiddleCenter, true);
                K.Place(pip.rectTransform, .1f, .08f, .9f, .72f); pip.resizeTextMaxSize = 80; pip.raycastTarget = false;
            }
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
                        if (!golf.Play(cc)) { Toast("Needs to be one higher or lower (aces go on 2s and kings)"); return; }
                        DrawGolf(); if (golf.IsWon) { timerRunning = false; CardDailyWon(); AddFuel(FuelCards); Burst("CLEARED!", () => Interstitial(() => GoTab("cards"))); }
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
                var inner = K.Panel(frame, Theme.Hex("6e1e42"), 7, 3, .45f);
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
                // The hole: a black rim with a lit lower edge, so empty holes read clearly on the board.
                var lip = K.Raw(cell, "Lip", Theme.Circle, new Color(1, .8f, .85f, .22f)); K.Place(lip.rectTransform, .07f, .04f, .95f, .92f);
                var ring = K.Raw(cell, "Ring", Theme.Circle, Color.black); K.Place(ring.rectTransform, .06f, .08f, .92f, .94f);
                var hole = K.Raw(cell, "Hole", Theme.Circle, Theme.Hex("1b1219")); K.Place(hole.rectTransform, .11f, .13f, .87f, .89f);
                if (v != 0) Chip(cell, v == 1 ? Orange : Theme.Yellow, i);
                if (i == lastDrop) { var hl = K.Raw(cell, "Last", Theme.Circle, new Color(1, 1, 1, .22f)); K.Place(hl.rectTransform, .38f, .38f, .62f, .62f); }
                K.Button(cell, () => TapColumn(cc));
            }
            string them = onlineGame != null ? (onlineGame.open ? "AN OPPONENT" : string.IsNullOrEmpty(onlineGame.opponent_name) ? "YOUR FRIEND" : onlineGame.opponent_name.ToUpperInvariant()) : "THE COMPUTER";
            fourStatus.text = four.Winner == 1 ? "POW! YOU BEAT " + them + "!" : four.Winner == 2 ? them + " WINS THIS ROUND" : four.Winner == 3 ? "DRAW!"
                : four.Turn == 1 ? "YOUR TURN" : onlineGame != null && onlineGame.open ? "WAITING FOR SOMEONE TO JOIN" : onlineGame != null ? "WAITING ON " + them : "THE COMPUTER IS THINKING...";
        }

        static Texture2D chipEdge, chipRing; static Sprite circleSprite;

        /// <summary>A worn poker chip: cream edge inserts, an inner ring, a darker centre inlay,
        /// grunge and a faint shine, all clipped to the round chip.</summary>
        void Chip(RectTransform cell, Color c, int seed)
        {
            if (chipEdge == null)
            {
                chipEdge = RingTexture(128, .74f, .97f, 6, .32f); // six edge inserts
                chipRing = RingTexture(128, .56f, .61f, 24, .62f); // dashed inner ring
                circleSprite = Sprite.Create(Theme.Circle, new UnityEngine.Rect(0, 0, Theme.Circle.width, Theme.Circle.height), new Vector2(.5f, .5f));
            }
            var drop = K.Raw(cell, "ChipDrop", Theme.Circle, new Color(0, 0, 0, .6f)); K.Place(drop.rectTransform, .12f, .06f, .92f, .86f);
            var chip = K.Rect(cell, "Chip"); K.Place(chip, .1f, .12f, .88f, .9f);
            var maskImg = chip.gameObject.AddComponent<Image>(); maskImg.sprite = circleSprite; maskImg.color = Color.black; maskImg.raycastTarget = false;
            chip.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            var body = K.Raw(chip, "Body", Theme.Circle, c); K.Place(body.rectTransform, .04f, .04f, .96f, .96f);
            var edge = K.Raw(chip, "Edge", chipEdge, Theme.Hex("efe3c8")); edge.rectTransform.localEulerAngles = new Vector3(0, 0, seed * 37 % 60);
            var ring = K.Raw(chip, "InnerRing", chipRing, new Color(.94f, .89f, .78f, .85f));
            var inlay = K.Raw(chip, "Inlay", Theme.Circle, Color.Lerp(c, Color.black, .28f)); K.Place(inlay.rectTransform, .25f, .25f, .75f, .75f);
            var g = K.Raw(chip, "Wear", Theme.Grunge, new Color(.15f, .1f, .08f, .75f));
            g.uvRect = new UnityEngine.Rect((seed * .173f) % .6f, (seed * .311f) % .6f, .4f, .4f);
            var shine = K.Raw(chip, "Shine", Theme.Circle, new Color(1, 1, 1, .16f)); K.Place(shine.rectTransform, .12f, .45f, .62f, .92f);
        }

        /// <summary>Ring between two radii (fractions of the half-width), cut into `parts` segments,
        /// each filling `fill` of its arc. White, for tinting.</summary>
        static Texture2D RingTexture(int s, float r0, float r1, int parts, float fill)
        {
            var t = new Texture2D(s, s, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[s * s]; float h = s / 2f;
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float dx = (x + .5f - h) / h, dy = (y + .5f - h) / h, d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = (Mathf.Atan2(dy, dx) / (2 * Mathf.PI) + 1) % 1 * parts % 1;
                    float inRing = Mathf.Clamp01((d - r0) * h) * Mathf.Clamp01((r1 - d) * h);
                    float inArc = Mathf.Clamp01((fill - a) * h * .25f) * Mathf.Clamp01(a * h * .25f + .5f);
                    px[y * s + x] = new Color32(255, 255, 255, (byte)(255 * inRing * inArc));
                }
            t.SetPixels32(px); t.Apply(); return t;
        }

        void TapColumn(int c)
        {
            if (onlineGame != null) { OnlineTap(c); return; }
            if (four == null || four.Winner != 0 || four.Turn != 1 || four.Board[c] != 0) return;
            lastDrop = four.Move(c); Sfx.Play("piece_place"); DrawFour();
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
            if (four.Winner == 1) { AddFuel(FuelFriendWin); Burst("POW!", () => Interstitial(null)); } else Interstitial(null);
        }
    }

    /// <summary>Finger input for a whole grid: press on a square, then drag across squares.
    /// The grid can sit inside part of the board (x0..1, y0..1 as fractions, y measured from the top).</summary>
    public class GridDrag : MonoBehaviour, UnityEngine.EventSystems.IPointerDownHandler, UnityEngine.EventSystems.IDragHandler,
        UnityEngine.EventSystems.IBeginDragHandler, UnityEngine.EventSystems.IPointerUpHandler
    {
        internal Action<int, bool> onCell; // (cell, fingerJustWentDown)
        internal int n = 5;
        internal float x0, y0, x1 = 1, y1 = 1;
        internal Action onUp;              // finger lifted (Word Search uses it to check the selection)
        internal float strictness = .38f;  // while dragging, how far from a square's centre still counts (0.5 = anywhere)
        int last = -1;

        int CellAt(UnityEngine.EventSystems.PointerEventData e, bool strict)
        {
            var rt = (RectTransform)transform; Vector2 local;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, e.position, e.pressEventCamera, out local)) return -1;
            var r = rt.rect; float fx = (local.x - r.xMin) / r.width, fy = (r.yMax - local.y) / r.height;
            fx = (fx - x0) / (x1 - x0); fy = (fy - y0) / (y1 - y0);
            if (fx < 0 || fy < 0 || fx >= 1 || fy >= 1) return -1;
            float cx = fx * n, cy = fy * n; int col = (int)cx, row = (int)cy;
            // While dragging, only count a square once the finger is well inside it, so corners don't jump diagonally.
            if (strict && (Mathf.Abs(cx - col - .5f) > strictness || Mathf.Abs(cy - row - .5f) > strictness)) return -1;
            return row * n + col;
        }

        public void OnPointerDown(UnityEngine.EventSystems.PointerEventData e)
        {
            last = CellAt(e, false);
            if (last >= 0 && onCell != null) onCell(last, true);
        }

        public void OnBeginDrag(UnityEngine.EventSystems.PointerEventData e) { }

        public void OnPointerUp(UnityEngine.EventSystems.PointerEventData e) { if (onUp != null) onUp(); }

        public void OnDrag(UnityEngine.EventSystems.PointerEventData e)
        {
            int c = CellAt(e, true);
            if (c < 0 || c == last || onCell == null) return;
            last = c; onCell(c, false);
        }
    }
}

namespace ThinkFuel.UI
{
    /// <summary>Drag a card (and the cards on top of it) with a finger; on release, onDrop gets where the dragged card's
    /// centre ended up, in board fractions (x from the left, y from the top). If onDrop returns false the cards slide back.
    /// A tap without dragging calls onTap (Klondike and FreeCell: send the card to its foundation).</summary>
    public class CardDrag : MonoBehaviour, UnityEngine.EventSystems.IBeginDragHandler, UnityEngine.EventSystems.IDragHandler,
        UnityEngine.EventSystems.IEndDragHandler, UnityEngine.EventSystems.IPointerDownHandler, UnityEngine.EventSystems.IPointerClickHandler
    {
        internal RectTransform board;
        internal Action onTap;
        internal System.Collections.Generic.List<RectTransform> run = new System.Collections.Generic.List<RectTransform>();
        internal Func<Vector2, bool> onDrop;
        Vector2[] start; bool dragging;

        public void OnPointerDown(UnityEngine.EventSystems.PointerEventData e) { }   // needed so a drag can start here

        public void OnPointerClick(UnityEngine.EventSystems.PointerEventData e) { if (!dragging && !e.dragging && onTap != null) onTap(); }

        public void OnBeginDrag(UnityEngine.EventSystems.PointerEventData e)
        {
            dragging = true;
            start = new Vector2[run.Count];
            for (int i = 0; i < run.Count; i++) { start[i] = run[i].anchoredPosition; run[i].SetAsLastSibling(); }
        }

        public void OnDrag(UnityEngine.EventSystems.PointerEventData e)
        {
            if (!dragging) return;
            var canvas = GetComponentInParent<Canvas>();
            float scale = canvas != null ? canvas.rootCanvas.scaleFactor : 1;
            foreach (var r in run) r.anchoredPosition += e.delta / scale;
        }

        public void OnEndDrag(UnityEngine.EventSystems.PointerEventData e)
        {
            if (!dragging) return;
            dragging = false;
            var me = run[0];
            Vector3 world = me.TransformPoint(me.rect.center);
            Vector3 local = board.InverseTransformPoint(world);
            var r = board.rect;
            var frac = new Vector2((local.x - r.xMin) / r.width, (r.yMax - local.y) / r.height);
            bool ok = onDrop != null && onDrop(frac);
            if (!ok && this != null && start != null)
                for (int i = 0; i < run.Count; i++) if (run[i] != null) run[i].anchoredPosition = start[i];
        }
    }

    /// <summary>A tap on the empty card table (counts towards a double tap in Klondike and FreeCell).</summary>
    public class CardTableTap : MonoBehaviour, UnityEngine.EventSystems.IPointerClickHandler
    {
        internal Action onTap;
        public void OnPointerClick(UnityEngine.EventSystems.PointerEventData e) { if (!e.dragging && onTap != null) onTap(); }
    }
}
