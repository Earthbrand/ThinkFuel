// Think Fuel: PvP board games on turnbased.lua: Checkers, Chess, Backgammon, Dots and Boxes (Dec 2 2026).
// The server checks every move and sends the legal moves for the player whose turn it is, so the phone only draws
// the board and lets you pick: tap a piece, then tap where it goes. Nothing moves until you choose where.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using ThinkFuel.Core;
using ThinkFuel.Online;
using UnityEngine;
using UnityEngine.UI;

namespace ThinkFuel.UI
{
    public partial class App
    {
        string bgKind, bgId;               // the board game on screen
        PvpBase bgView;                    // its latest view (a CheckersGame, ChessGame, BackgammonGame or DotsGame)
        string bgJson = "";
        Text bgStatus; RectTransform bgBar;
        readonly List<int> ckPath = new List<int>();      // checkers: the squares picked so far
        int chSel = -1;                                    // chess: the selected square
        readonly List<string> gmChosen = new List<string>(); int gmSel = -1;   // backgammon: moves picked this turn, selected point

        static readonly Color BoardLight = Theme.Hex("e9dcc0"), BoardDark = Theme.Hex("5a3a24");
        static readonly Color Pick = Theme.Hex("ffcc00"), Target = Theme.Hex("7cff4f");

        // ---------- open / create ----------
        async void OpenBoard(string kind, string id)
        {
            PvpBase v = await FetchBoard(kind, id);
            if (v == null) { Toast(ServerLink.LastError ?? "Couldn't open the game"); return; }
            ShowBoard(kind, v);
        }

        async System.Threading.Tasks.Task<PvpBase> FetchBoard(string kind, string id)
        {
            switch (kind)
            {
                case "checkers": return await ServerLink.BoardGet<CheckersGame>(kind, id);
                case "chess": return await ServerLink.BoardGet<ChessGame>(kind, id);
                case "backgammon": return await ServerLink.BoardGet<BackgammonGame>(kind, id);
                default: return await ServerLink.BoardGet<DotsGame>(kind, id);
            }
        }

        async System.Threading.Tasks.Task CreateBoard(string kind, string opponentId)
        {
            PvpBase v;
            switch (kind)
            {
                case "checkers": v = await ServerLink.BoardCreate<CheckersGame>(kind, opponentId); break;
                case "chess": v = await ServerLink.BoardCreate<ChessGame>(kind, opponentId); break;
                case "backgammon": v = await ServerLink.BoardCreate<BackgammonGame>(kind, opponentId); break;
                default: v = await ServerLink.BoardCreate<DotsGame>(kind, opponentId); break;
            }
            if (v == null) { Debug.LogWarning("[pvp] " + kind + " create failed: " + ServerLink.LastError); Toast(ServerLink.LastError ?? "Couldn't start the game"); return; }
            Debug.Log("[pvp] " + kind + " game " + v.id);
            boardGames.Remove(kind);
            ShowBoard(kind, v);
        }

        async void BoardMove(string fields)
        {
            string kind = bgKind, id = bgId;
            PvpBase v;
            switch (kind)
            {
                case "checkers": v = await ServerLink.BoardMove<CheckersGame>(kind, id, fields); break;
                case "chess": v = await ServerLink.BoardMove<ChessGame>(kind, id, fields); break;
                case "backgammon": v = await ServerLink.BoardMove<BackgammonGame>(kind, id, fields); break;
                default: v = await ServerLink.BoardMove<DotsGame>(kind, id, fields); break;
            }
            if (bgId != id) return;
            if (v == null) { Sfx.Play("ui_error"); Toast(ServerLink.LastError ?? "Couldn't make that move"); ClearPicks(); DrawBoardGame(); return; }
            Sfx.Play("piece_place");
            SetBoardView(v);
            if (v.Over) BoardOver(v);
        }

        void BoardOver(PvpBase v)
        {
            boardGames.Remove(bgKind);
            if (v.you_won) Burst("VICTORY!", () => { });
            else Toast(v.Draw ? "It's a draw" : "Game over");
        }

        void SetBoardView(PvpBase v)
        {
            bgView = v; bgJson = JsonUtility.ToJson(v);
            ClearPicks();
            DrawBoardGame();
        }

        void ClearPicks() { ckPath.Clear(); chSel = -1; gmChosen.Clear(); gmSel = -1; }

        // ---------- the shared screen ----------
        void ShowBoard(string kind, PvpBase v)
        {
            Show(() =>
            {
                bgKind = kind; bgId = v.id; bgView = v; bgJson = JsonUtility.ToJson(v); ClearPicks();
                string them = v.open ? "ANYONE" : (v.opponent_name ?? "").ToUpperInvariant();
                var area = K.Rect(content, "BoardGame"); K.Place(area, 0, 0, 1, 1, 12);
                var head = K.Strip(K.Rect(area, "Head"), true, 52);
                var back = K.Rect(head, "Back"); back.anchorMin = new Vector2(0, 0); back.anchorMax = new Vector2(0, 1); back.pivot = new Vector2(0, .5f); back.sizeDelta = new Vector2(48, -4);
                K.TextButton(back, "‹", Theme.News, Theme.Hex("141414"), () => GoTab("friends"), 30);
                var menuRt = K.Rect(head, "Menu"); menuRt.anchorMin = new Vector2(1, 0); menuRt.anchorMax = new Vector2(1, 1); menuRt.pivot = new Vector2(1, .5f); menuRt.sizeDelta = new Vector2(80, -4);
                K.TextButton(menuRt, "MORE", Theme.Panel, Theme.Ink, BoardMenu, 16);
                var title = K.Inked(K.Label(head, PvpNames[kind].ToUpperInvariant() + " VS. " + them, Theme.Display, 28, Theme.Ink, TextAnchor.MiddleLeft, true), 3, Theme.Friends);
                title.rectTransform.offsetMin = new Vector2(60, 0); title.rectTransform.offsetMax = new Vector2(-90, 0);
                bgStatus = K.Inked(K.Label(K.Strip(K.Rect(area, "Status"), true, 40, 58), "", Theme.Display, 24, Theme.Ink, TextAnchor.MiddleCenter, true), 3, Theme.Pow);
                var boardArea = K.Rect(area, "BoardArea"); boardArea.offsetMin = new Vector2(0, 66); boardArea.offsetMax = new Vector2(0, -104);
                var frame = K.Rect(boardArea, "Frame");
                var fit = frame.gameObject.AddComponent<AspectRatioFitter>(); fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
                fit.aspectRatio = kind == "backgammon" ? .72f : 1f;
                var inner = K.Panel(frame, kind == "backgammon" ? Theme.Hex("2b1d14") : kind == "dots" ? Theme.News : Theme.Hex("141414"), 6, 3, kind == "dots" ? 0 : .3f);
                frame.Find("Shadow").GetComponent<Image>().color = Theme.Friends;
                board = K.Rect(inner, "Board"); K.Place(board, 0, 0, 1, 1, kind == "dots" ? 4 : 3);
                bgBar = K.Strip(K.Rect(area, "Bar"), false, 56, 4);
                DrawBoardGame();
                StartCoroutine(PollBoard(v.id));
            }, "friends");
        }

        IEnumerator PollBoard(string id)
        {
            while (bgId == id && currentScreen != null)
            {
                yield return new WaitForSecondsRealtime(6);
                if (bgId != id || bgView == null || bgStatus == null) yield break;
                if (bgView.your_turn || bgView.Over || dialog != null) continue;
                RefreshBoard(id, false);
            }
        }

        async void RefreshBoard(string id, bool manual)
        {
            var v = await FetchBoard(bgKind, id);
            if (v == null) { if (manual) Toast(ServerLink.LastError ?? "Couldn't refresh"); return; }
            if (bgId != id || bgStatus == null) return;
            string j = JsonUtility.ToJson(v);
            if (j == bgJson) { if (manual) Toast("Nothing new yet"); return; }
            bool wasTheirs = !bgView.your_turn;
            SetBoardView(v);
            if (wasTheirs && v.your_turn) { Sfx.Play("card_move"); Toast("Your turn!"); }
            if (v.Over) BoardOver(v);
        }

        void BoardMenu()
        {
            var v = bgView; if (v == null) return;
            var labels = new List<string> { "REFRESH" }; var acts = new List<Action> { () => { CloseDialog(); RefreshBoard(bgId, true); } }; var fills = new List<Color> { Theme.Friends };
            if (!v.Over)
            {
                labels.Add(v.open ? "CANCEL GAME" : "RESIGN"); fills.Add(Theme.Pow);
                acts.Add(() =>
                {
                    CloseDialog();
                    Dialog(v.open ? "CANCEL THIS GAME?" : "RESIGN?", v.open ? "It comes off the open list." : "Your opponent wins this game.", new[] { "YES", "NO" },
                        new Action[] { async () =>
                        {
                            CloseDialog();
                            PvpBase r;
                            switch (bgKind)
                            {
                                case "checkers": r = await ServerLink.BoardResign<CheckersGame>(bgKind, bgId); break;
                                case "chess": r = await ServerLink.BoardResign<ChessGame>(bgKind, bgId); break;
                                case "backgammon": r = await ServerLink.BoardResign<BackgammonGame>(bgKind, bgId); break;
                                default: r = await ServerLink.BoardResign<DotsGame>(bgKind, bgId); break;
                            }
                            if (r == null) { Toast(ServerLink.LastError ?? "Couldn't do that"); return; }
                            boardGames.Remove(bgKind);
                            SetBoardView(r);
                        }, CloseDialog }, new[] { Theme.Pow, Theme.Panel });
                });
            }
            else if (!v.open && !string.IsNullOrEmpty(v.opponent_id))
            {
                labels.Add("REMATCH"); fills.Add(Theme.Pow);
                string kind = bgKind, opp = v.opponent_id;
                acts.Add(async () => { CloseDialog(); await CreateBoard(kind, opp); });
            }
            labels.Add("RULES"); fills.Add(Theme.Panel); acts.Add(() => { CloseDialog(); Dialog(PvpNames[bgKind].ToUpperInvariant(), BoardRules(bgKind), new[] { "GOT IT" }, new Action[] { CloseDialog }, new[] { Theme.Friends }); });
            labels.Add("CLOSE"); fills.Add(Theme.Panel); acts.Add(CloseDialog);
            Dialog(PvpNames[bgKind].ToUpperInvariant(), v.Over ? BoardResultLine(v) : v.your_turn ? "Your move." : "Waiting on " + (v.open ? "someone to join" : v.opponent_name) + ".", labels.ToArray(), acts.ToArray(), fills.ToArray());
        }

        static string BoardRules(string kind)
        {
            switch (kind)
            {
                case "checkers": return "Move diagonally forward; jump to capture. Captures are compulsory and a jumping piece keeps going while it can. Reach the far row to crown a king, which moves both ways. Take or block every piece to win.";
                case "chess": return "Standard chess: castling, en passant and promotion included. Checkmate wins; stalemate, repetition and 50 quiet moves are draws. Tap a piece, then its square.";
                case "backgammon": return "Move your 15 checkers home (your bottom-right quarter) and bear them off. The dice decide how far; use both if you can. A single checker can be hit to the bar. Tap a checker, then where it goes; DONE ends your turn.";
                default: return "Take turns drawing one line between neighbouring dots. Close a box to claim it and go again. Most boxes wins.";
            }
        }

        static string BoardResultLine(PvpBase v)
        {
            string how = string.IsNullOrEmpty(v.result) ? "" : " (" + v.result + ")";
            return (v.Draw ? "Draw" : v.you_won ? "You won" : "You lost") + how + ".";
        }

        void BoardBar(string left, Color lc, Action la, string right, Color rc, Action ra)
        {
            if (bgBar == null) return;
            K.Clear(bgBar);
            if (left != null)
            {
                var l = K.Rect(bgBar, "L"); K.Place(l, 0, 0, right != null ? .5f : 1, 1); if (right != null) l.offsetMax = new Vector2(-6, 0);
                K.TextButton(l, left, lc, Theme.Ink, la, 20);
            }
            if (right != null)
            {
                var r = K.Rect(bgBar, "R"); K.Place(r, left != null ? .5f : 0, 0, 1, 1); if (left != null) r.offsetMin = new Vector2(6, 0);
                K.TextButton(r, right, rc, Theme.Ink, ra, 20);
            }
        }

        string BoardStatusText(PvpBase v, string yourTurn)
        {
            string them = v.open ? "AN OPPONENT" : (v.opponent_name ?? "").ToUpperInvariant();
            if (v.Over) return v.result == "cancelled" ? "CANCELLED" : v.Draw ? "DRAW!" : v.you_won ? "POW! YOU BEAT " + them + "!" : them + " WINS";
            if (v.your_turn) return yourTurn;
            if (v.open) return "WAITING FOR SOMEONE TO JOIN";
            return "WAITING ON " + them;
        }

        void DrawBoardGame()
        {
            if (board == null || bgView == null) return;
            K.Clear(board);
            switch (bgKind)
            {
                case "checkers": DrawCheckers((CheckersGame)bgView); break;
                case "chess": DrawChess((ChessGame)bgView); break;
                case "backgammon": DrawBackgammon((BackgammonGame)bgView); break;
                default: DrawDots((DotsGame)bgView); break;
            }
            if (bgView.Over || !bgView.your_turn)
                BoardBar("Refresh", Theme.News, () => RefreshBoard(bgId, true), bgView.Over && !bgView.open ? "Rematch" : null, Theme.Friends, BoardMenu);
        }

        /// <summary>A square of an 8x8 board, drawn from your side (player 2 sees it turned round).</summary>
        RectTransform Square(int i, bool flip, Color c)
        {
            int d = flip ? 63 - i : i; int r = d / 8, col = d % 8;
            var rt = Box("Cell" + i, col / 8f, r / 8f, (col + 1) / 8f, (r + 1) / 8f);
            var img = rt.gameObject.AddComponent<Image>(); img.color = c;
            return rt;
        }
        static bool DarkSquare(int i) { return ((i / 8) + (i % 8)) % 2 == 1; }
        void Mark(RectTransform cell, Color c, float inset) { var m = K.Raw(cell, "Mark", Theme.Circle, c); K.Place(m.rectTransform, inset, inset, 1 - inset, 1 - inset); m.raycastTarget = false; }

        // ---------- Checkers ----------
        List<int[]> CheckersPaths(CheckersGame g)
        {
            var out_ = new List<int[]>();
            if (g.legal != null) foreach (var s in g.legal) out_.Add(s.Split('-').Select(int.Parse).ToArray());
            return out_;
        }

        void DrawCheckers(CheckersGame g)
        {
            bool flip = g.you == 2;
            var paths = CheckersPaths(g);
            var next = new HashSet<int>();
            if (ckPath.Count > 0)
                foreach (var p in paths) if (p.Length > ckPath.Count && Prefix(p, ckPath)) next.Add(p[ckPath.Count]);
            var movable = new HashSet<int>(paths.Select(p => p[0]));
            for (int i = 0; i < 64; i++)
            {
                bool dark = DarkSquare(i);
                Color c = dark ? BoardDark : BoardLight;
                if (g.last != null && g.last.Contains(i)) c = Color.Lerp(c, Theme.Yellow, .25f);
                if (ckPath.Contains(i)) c = Color.Lerp(c, Pick, .55f);
                var cell = Square(i, flip, c);
                int p = g.board != null && g.board.Length == 64 ? g.board[i] : 0;
                if (p != 0)
                {
                    bool mine = (p > 0) == (g.you == 1);
                    Disc(cell, p > 0 ? Theme.Pow : Theme.Hex("262626"), .1f);
                    if (Math.Abs(p) == 2) { var k = K.Inked(K.Label(cell, "K", Theme.Display, 26, Theme.Yellow, TextAnchor.MiddleCenter, true), 2); k.raycastTarget = false; }
                    if (mine && g.your_turn && ckPath.Count == 0 && movable.Contains(i)) Mark(cell, new Color(1, 1, 1, .18f), .02f);
                }
                if (next.Contains(i)) Mark(cell, Target, .36f);
                int ii = i;
                if (dark) K.Button(cell, () => CheckersTap(ii));
            }
            bgStatus.text = BoardStatusText(g, ckPath.Count > 1 ? "KEEP JUMPING!" : paths.Any(p => p.Length > 2 || Math.Abs(p[0] / 8 - p[1] / 8) == 2) ? "YOUR MOVE · YOU MUST JUMP" : "YOUR MOVE");
            if (g.your_turn && !g.Over) BoardBar(ckPath.Count > 0 ? "Undo pick" : null, Theme.News, () => { ckPath.Clear(); DrawBoardGame(); }, null, Color.clear, null);
        }

        static bool Prefix(int[] p, List<int> pre) { for (int k = 0; k < pre.Count; k++) if (p[k] != pre[k]) return false; return true; }

        void CheckersTap(int i)
        {
            var g = bgView as CheckersGame; if (g == null || !g.your_turn || g.Over) return;
            var paths = CheckersPaths(g);
            if (ckPath.Count > 0)
            {
                var cands = paths.Where(p => p.Length > ckPath.Count && Prefix(p, ckPath) && p[ckPath.Count] == i).ToList();
                if (cands.Count > 0)
                {
                    ckPath.Add(i);
                    var done = cands.FirstOrDefault(p => p.Length == ckPath.Count);
                    if (done != null) { BoardMove("\"path\":[" + string.Join(",", done) + "]"); return; }
                    Sfx.Play("piece_place"); DrawBoardGame(); return;
                }
                if (ckPath.Count > 1) { Toast("Keep jumping: tap a green square"); return; }
            }
            if (paths.Any(p => p[0] == i)) { ckPath.Clear(); ckPath.Add(i); DrawBoardGame(); return; }
            int piece = g.board[i];
            if (piece != 0 && (piece > 0) == (g.you == 1))
                Toast(paths.Any(p => Math.Abs(p[0] / 8 - p[1] / 8) == 2) ? "You have to jump with another piece" : "That piece can't move");
            ckPath.Clear(); DrawBoardGame();
        }

        // ---------- Chess ----------
        static readonly Dictionary<char, string> ChessGlyph = new Dictionary<char, string> {
            { 'K', "♚" }, { 'Q', "♛" }, { 'R', "♜" }, { 'B', "♝" }, { 'N', "♞" }, { 'P', "♟" } };

        void DrawChess(ChessGame g)
        {
            bool flip = g.you == 2;
            var legal = g.legal ?? new string[0];
            var targets = new HashSet<int>();
            if (chSel >= 0) foreach (var m in legal) { var p = m.Split('-'); if (int.Parse(p[0]) == chSel) targets.Add(int.Parse(p[1])); }
            int checkSq = -1;
            if (g.check && g.board != null)
                for (int i = 0; i < 64; i++) { string pc = g.board[i]; if (pc == ((g.turn == 1) ? "K" : "k")) checkSq = i; }
            for (int i = 0; i < 64; i++)
            {
                Color c = DarkSquare(i) ? Theme.Hex("7b5536") : Theme.Hex("ead9b5");
                if (i == g.last_from || i == g.last_to) c = Color.Lerp(c, Theme.Yellow, .3f);
                if (i == chSel) c = Color.Lerp(c, Pick, .6f);
                if (i == checkSq) c = Color.Lerp(c, Theme.Pow, .65f);
                var cell = Square(i, flip, c);
                // File and rank letters on the edge squares, from your side.
                int d = flip ? 63 - i : i;
                if (d % 8 == 0) { var rk = K.Label(cell, (flip ? (d / 8 + 1) : (8 - d / 8)).ToString(), Theme.Body, 11, new Color(0, 0, 0, .55f), TextAnchor.UpperLeft); K.Place(rk.rectTransform, .04f, 0, 1, .98f); rk.raycastTarget = false; }
                if (d / 8 == 7) { var fl = K.Label(cell, ((char)('a' + (flip ? 7 - d % 8 : d % 8))).ToString(), Theme.Body, 11, new Color(0, 0, 0, .55f), TextAnchor.LowerRight); K.Place(fl.rectTransform, 0, .02f, .96f, 1); fl.raycastTarget = false; }
                string pcs = g.board != null && g.board.Length == 64 ? g.board[i] : "";
                if (!string.IsNullOrEmpty(pcs))
                {
                    bool white = char.IsUpper(pcs[0]);
                    var t = K.Label(cell, ChessGlyph[char.ToUpperInvariant(pcs[0])], Theme.Symbols, 44, white ? Theme.Hex("fbf6ea") : Theme.Hex("161616"), TextAnchor.MiddleCenter, true);
                    t.resizeTextMaxSize = 60;
                    var o = t.gameObject.AddComponent<Outline>(); o.effectColor = white ? Theme.Hex("161616") : Theme.Hex("d9cfb8"); o.effectDistance = new Vector2(1.4f, -1.4f);
                    t.raycastTarget = false;
                }
                if (targets.Contains(i)) Mark(cell, new Color(.2f, .85f, .2f, .65f), string.IsNullOrEmpty(pcs) ? .36f : .06f);
                int ii = i; K.Button(cell, () => ChessTap(ii));
            }
            bgStatus.text = BoardStatusText(g, g.check ? "CHECK! YOUR MOVE" : "YOUR MOVE · YOU'RE " + (g.you == 1 ? "WHITE" : "BLACK"));
            if (g.your_turn && !g.Over) BoardBar(null, Color.clear, null, null, Color.clear, null);
        }

        void ChessTap(int i)
        {
            var g = bgView as ChessGame; if (g == null || !g.your_turn || g.Over) return;
            var legal = g.legal ?? new string[0];
            if (chSel >= 0)
            {
                var ms = legal.Where(m => { var p = m.Split('-'); return int.Parse(p[0]) == chSel && int.Parse(p[1]) == i; }).ToList();
                if (ms.Count == 1) { int f = chSel; chSel = -1; BoardMove("\"from\":" + f + ",\"to\":" + i); return; }
                if (ms.Count > 1)
                {
                    int f = chSel;
                    string[] names = { "QUEEN", "ROOK", "BISHOP", "KNIGHT" }; string[] codes = { "Q", "R", "B", "N" };
                    var acts = new Action[4];
                    for (int k = 0; k < 4; k++) { string code = codes[k]; acts[k] = () => { CloseDialog(); chSel = -1; BoardMove("\"from\":" + f + ",\"to\":" + i + ",\"promo\":\"" + code + "\""); }; }
                    Dialog("PROMOTE TO", "Your pawn reached the far side.", names, acts, new[] { Theme.Pow, Theme.Friends, Theme.Friends, Theme.Friends });
                    return;
                }
            }
            if (legal.Any(m => int.Parse(m.Split('-')[0]) == i)) { chSel = i; DrawBoardGame(); return; }
            string pc = g.board[i];
            if (!string.IsNullOrEmpty(pc) && char.IsUpper(pc[0]) == (g.you == 1)) Toast(g.check ? "You're in check: that doesn't get you out" : "That piece can't move");
            chSel = -1; DrawBoardGame();
        }

        // ---------- Dots and Boxes ----------
        void DrawDots(DotsGame g)
        {
            const int N = 5; float m = .06f, step = (1 - 2 * m) / N, th = .016f;
            Color mine = Theme.Hex("e05a00"), theirs = Theme.Hex("2f6bff"), empty = new Color(0, 0, 0, .1f);
            Func<int, Color> owner = s => s == 0 ? empty : s == g.you ? mine : theirs;
            // Boxes first, under the lines.
            for (int b = 0; b < N * N; b++)
            {
                int s = g.boxes != null && g.boxes.Length == 25 ? g.boxes[b] : 0;
                if (s == 0) continue;
                int r = b / N, c = b % N;
                var box = Fill("Box" + b, m + c * step + th, m + r * step + th, m + (c + 1) * step - th, m + (r + 1) * step - th, new Color(owner(s).r, owner(s).g, owner(s).b, .35f));
                var t = K.Label(box.transform, s == g.you ? "YOU" : "THEM", Theme.Display, 16, owner(s), TextAnchor.MiddleCenter, true); t.raycastTarget = false;
            }
            for (int l = 0; l < 60; l++)
            {
                int s = g.lines != null && g.lines.Length == 60 ? g.lines[l] : 0;
                float x0, y0, x1, y1;
                if (l < 30) { int r = l / 5, c = l % 5; x0 = m + c * step; x1 = x0 + step; y0 = m + r * step - th; y1 = y0 + 2 * th; }
                else { int k = l - 30, r = k / 6, c = k % 6; y0 = m + r * step; y1 = y0 + step; x0 = m + c * step - th * 1.2f; x1 = x0 + 2.4f * th; }
                // A wide invisible strip to tap, with the line drawn inside it.
                float pad = step * .28f;
                var hit = l < 30 ? Box("Line" + l, x0 + step * .12f, y0 - pad, x1 - step * .12f, y1 + pad) : Box("Line" + l, x0 - pad, y0 + step * .12f, x1 + pad, y1 - step * .12f);
                var line = K.Img(hit, "Ink", s == 0 ? empty : owner(s));
                if (l < 30) K.Place(line.rectTransform, -.14f, (pad) / (y1 - y0 + 2 * pad), 1.14f, 1 - pad / (y1 - y0 + 2 * pad));
                else K.Place(line.rectTransform, pad / (x1 - x0 + 2 * pad), -.14f, 1 - pad / (x1 - x0 + 2 * pad), 1.14f);
                line.raycastTarget = false;
                if (l == g.last) line.color = Color.Lerp(line.color, Color.white, .35f);
                if (s == 0)
                {
                    var hi = hit.gameObject.AddComponent<Image>(); hi.color = new Color(0, 0, 0, 0);
                    int ll = l; K.Button(hit, () => { var gg = bgView as DotsGame; if (gg == null || !gg.your_turn || gg.Over) return; BoardMove("\"line\":" + ll); });
                }
            }
            for (int r = 0; r <= N; r++)
                for (int c = 0; c <= N; c++)
                {
                    float cx = m + c * step, cy = m + r * step, d = .022f;
                    var dot = K.Raw(board, "Dot", Theme.Circle, Theme.Hex("141414")); dot.raycastTarget = false;
                    K.Place(dot.rectTransform, cx - d, 1 - cy - d, cx + d, 1 - cy + d);
                }
            bgStatus.text = BoardStatusText(g, "YOUR MOVE") + "  ·  " + g.score + "–" + g.their_score;
        }

        // ---------- Backgammon ----------
        static Texture2D triRight, triLeft;
        void DrawBackgammon(BackgammonGame g)
        {
            if (triRight == null)
            {
                triRight = Shapes.Polygon(64, new[] { new Vector2(0, .04f), new Vector2(1, .5f), new Vector2(0, .96f) });
                triLeft = Shapes.Polygon(64, new[] { new Vector2(1, .04f), new Vector2(0, .5f), new Vector2(1, .96f) });
            }
            var legal = g.legal ?? new string[0];
            string pre = string.Join(",", gmChosen);
            var nexts = new List<string>();
            foreach (var t in legal)
            {
                var parts = t.Length == 0 ? new string[0] : t.Split(',');
                if (parts.Length <= gmChosen.Count) continue;
                bool ok = true;
                for (int k = 0; k < gmChosen.Count; k++) if (parts[k] != gmChosen[k]) { ok = false; break; }
                if (ok) nexts.Add(parts[gmChosen.Count]);
            }
            var fromSet = new HashSet<int>(nexts.Select(n => int.Parse(n.Split('-')[0])));
            var toSet = new HashSet<int>(gmSel >= 0 ? nexts.Where(n => int.Parse(n.Split('-')[0]) == gmSel).Select(n => int.Parse(n.Split('-')[1])) : new int[0]);
            bool complete = legal.Contains(pre) && (gmChosen.Count > 0);

            // Board picture in your own numbering after the moves picked so far.
            var pts = (int[])(g.points ?? new int[24]).Clone(); int bar = g.bar, tbar = g.their_bar, off = g.off;
            foreach (var mv in gmChosen)
            {
                var p = mv.Split('-'); int a = int.Parse(p[0]), b = int.Parse(p[1]);
                if (a == 25) bar--; else pts[a - 1]--;
                if (b == 0) off++;
                else { if (pts[b - 1] == -1) { pts[b - 1] = 0; tbar++; } pts[b - 1]++; }
            }

            const float top = .02f, rowsH = .86f; float rh = rowsH / 12;
            float lx0 = .02f, lx1 = .44f, rx0 = .56f, rx1 = .98f;
            Color you = Theme.Hex("f4efe2"), them = Theme.Hex("2a2a2a");
            float discH = rh * .86f, discW = discH / .72f;   // the board frame is 0.72 wide per 1 high
            for (int n = 1; n <= 24; n++)
            {
                bool left = n >= 13; int row = left ? n - 13 : 12 - n;
                float x0 = left ? lx0 : rx0, x1 = left ? lx1 : rx1, y0 = top + row * rh, y1 = y0 + rh;
                var cell = Box("Point" + n, x0, y0, x1, y1);
                var tri = K.Raw(cell, "Tri", left ? triRight : triLeft, n % 2 == 0 ? Theme.Hex("9b3030") : Theme.Hex("d8c69c"));
                tri.raycastTarget = false;
                if (n <= 6) { var hb = K.Img(cell, "Home", new Color(1, 1, 1, .05f)); hb.raycastTarget = false; }
                int count = pts[n - 1]; int shown = Math.Min(Math.Abs(count), 5);
                for (int k = 0; k < shown; k++)
                {
                    float cx = left ? x0 + .005f + k * discW * .88f : x1 - .005f - (k + 1) * discW * .88f;
                    var dr = Box("Chk", cx, y0 + (rh - discH) / 2, cx + discW, y0 + (rh + discH) / 2);
                    Disc(dr, count > 0 ? you : them, .02f);
                    if (k == shown - 1 && Math.Abs(count) > 5) { var c = K.Label(dr, Math.Abs(count).ToString(), Theme.Display, 18, count > 0 ? Theme.Hex("141414") : Theme.Ink, TextAnchor.MiddleCenter, true); c.raycastTarget = false; }
                }
                var num = K.Label(cell, n.ToString(), Theme.Body, 11, new Color(1, 1, 1, .45f), left ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft);
                K.Place(num.rectTransform, 0, 0, 1, 1, 3); num.raycastTarget = false;
                if (n == gmSel) { var s = K.Img(cell, "Sel", new Color(1, .8f, 0, .3f)); s.raycastTarget = false; }
                else if (toSet.Contains(n)) { var s = K.Img(cell, "To", new Color(.3f, 1, .3f, .28f)); s.raycastTarget = false; }
                else if (gmSel < 0 && fromSet.Contains(n)) { var s = K.Img(cell, "From", new Color(1, 1, 1, .08f)); s.raycastTarget = false; }
                var hit = cell.gameObject.AddComponent<Image>(); hit.color = new Color(0, 0, 0, 0);
                int nn = n; K.Button(cell, () => GammonTap(nn));
            }
            // The bar: theirs at the top, yours at the bottom.
            var barRt = Fill("Bar", .45f, top, .55f, top + rowsH, Theme.Hex("1a110b"));
            BarStack(.45f, top + .01f, them, tbar, "THEIR BAR");
            var myBar = BarStack(.45f, top + rowsH / 2 + .01f, you, bar, "YOUR BAR");
            if (gmSel == 25) { var s = K.Img(myBar, "Sel", new Color(1, .8f, 0, .35f)); s.raycastTarget = false; }
            K.Button(myBar, () => GammonTap(25));
            // Off trays along the bottom: yours on the right (you bear off from the bottom right).
            var offRt = Box("Off", .56f, top + rowsH + .01f, .98f, .99f);
            var offImg = offRt.gameObject.AddComponent<Image>(); offImg.color = toSet.Contains(0) ? new Color(.3f, 1, .3f, .35f) : new Color(0, 0, 0, .35f);
            var ot = K.Label(offRt, "YOUR OFF: " + off + "/15", Theme.Display, 16, Theme.Ink, TextAnchor.MiddleCenter, true); ot.raycastTarget = false;
            K.Button(offRt, () => GammonTap(0));
            var toff = Box("TheirOff", .02f, top + rowsH + .01f, .44f, .99f);
            var tl = K.Label(toff, "THEIR OFF: " + g.their_off + "/15", Theme.Display, 16, Theme.Soft, TextAnchor.MiddleCenter, true); tl.raycastTarget = false;

            // Dice.
            string dice = g.dice != null && g.dice.Length == 2 ? g.dice[0] + " · " + g.dice[1] + (g.dice[0] == g.dice[1] ? " (DOUBLES)" : "") : "";
            if (g.your_turn && !g.Over)
            {
                bgStatus.text = "YOUR ROLL: " + dice + (g.skipped ? " · THEY COULDN'T MOVE" : "");
                BoardBar(gmChosen.Count > 0 ? "Undo" : null, Theme.News, () => { if (gmChosen.Count > 0) gmChosen.RemoveAt(gmChosen.Count - 1); gmSel = -1; DrawBoardGame(); },
                    complete && nexts.Count == 0 ? "Done" : nexts.Count == 0 ? null : "Pick a checker", complete && nexts.Count == 0 ? Theme.Pow : Theme.Panel,
                    () => { if (complete && nexts.Count == 0) BoardMove("\"moves\":[" + string.Join(",", gmChosen.Select(m => "\"" + m + "\"")) + "]"); else Toast("Tap one of your checkers to move it"); });
            }
            else
            {
                string last = string.IsNullOrEmpty(g.last_moves) ? "" : " · THEY MOVED " + g.last_moves.Replace(",", " ");
                bgStatus.text = BoardStatusText(g, "") + (g.Over ? "" : last);
            }
        }

        RectTransform BarStack(float x0, float y0, Color c, int n, string label)
        {
            var rt = Box("BarStack", x0, y0, x0 + .1f, y0 + .41f);
            var img = rt.gameObject.AddComponent<Image>(); img.color = new Color(0, 0, 0, 0);
            for (int k = 0; k < Math.Min(n, 4); k++) { var d = Box("BarChk", x0 + .012f, y0 + .03f + k * .07f, x0 + .088f, y0 + .085f + k * .07f); Disc(d, c, .02f); }
            if (n > 4) { var t = K.Label(rt, "×" + n, Theme.Display, 16, Theme.Yellow, TextAnchor.LowerCenter, true); t.raycastTarget = false; }
            return rt;
        }

        void GammonTap(int n)
        {
            var g = bgView as BackgammonGame; if (g == null || !g.your_turn || g.Over) return;
            var legal = g.legal ?? new string[0];
            var nexts = new List<string>();
            foreach (var t in legal)
            {
                var parts = t.Length == 0 ? new string[0] : t.Split(',');
                if (parts.Length <= gmChosen.Count) continue;
                bool ok = true;
                for (int k = 0; k < gmChosen.Count; k++) if (parts[k] != gmChosen[k]) { ok = false; break; }
                if (ok) nexts.Add(parts[gmChosen.Count]);
            }
            if (gmSel >= 0)
            {
                string mv = gmSel + "-" + n;
                if (nexts.Contains(mv)) { gmChosen.Add(mv); gmSel = -1; Sfx.Play("piece_place"); DrawBoardGame(); return; }
            }
            if (nexts.Any(m => int.Parse(m.Split('-')[0]) == n))
            {
                gmSel = n;
                // One place to go: move it straight there.
                var dests = nexts.Where(m => int.Parse(m.Split('-')[0]) == n).Distinct().ToList();
                DrawBoardGame();
                return;
            }
            if (n == 0 || gmSel >= 0) { gmSel = -1; DrawBoardGame(); return; }
            if (g.bar > 0 && n != 25) Toast("Bring your checker in off the bar first");
            else if (nexts.Count > 0) Toast("That checker can't move with these dice");
        }
    }
}
