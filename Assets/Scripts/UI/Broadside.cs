// Think Fuel: Broadside (broadside.lua), the hidden-fleet game. Placing: your fleet starts in a random spot; tap a ship
// to pick it, tap a square to move it there, TURN to turn it, SHUFFLE for a new layout, READY when you're happy.
// Playing: the big grid is their sea (tap to fire), the small one is yours with their shots on it.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using ThinkFuel.Online;
using UnityEngine;
using UnityEngine.UI;

namespace ThinkFuel.UI
{
    public partial class App
    {
        static readonly int[] Fleet = { 5, 4, 3, 3, 2 };
        static readonly string[] FleetNames = { "Carrier", "Battleship", "Cruiser", "Submarine", "Destroyer" };
        BroadsideGame bsGame; string bsJson = "";
        int[] bsCells; bool[] bsDown; int bsSel = -1;    // your fleet while placing
        Text bsStatus; RectTransform bsBar;
        static readonly Color Sea = Theme.Hex("123a52"), SeaLine = Theme.Hex("0b2636"), ShipGrey = Theme.Hex("8a8f96"), Hit = Theme.Hex("e8331f"), Miss = Theme.Hex("dfe9ef");

        async void OpenBroadside(string id)
        {
            var g = await ServerLink.BroadsideGet(id);
            if (g == null) { Toast(ServerLink.LastError ?? "Couldn't open the game"); return; }
            ShowBroadside(g);
        }

        void ShowBroadside(BroadsideGame g)
        {
            Show(() =>
            {
                bsGame = g; bsJson = JsonUtility.ToJson(g); bsSel = -1;
                if (!g.placed) RandomFleet();
                string them = g.open ? "ANYONE" : (g.opponent_name ?? "").ToUpperInvariant();
                var area = K.Rect(content, "Broadside"); K.Place(area, 0, 0, 1, 1, 12);
                var head = K.Strip(K.Rect(area, "Head"), true, 52);
                var back = K.Rect(head, "Back"); back.anchorMin = new Vector2(0, 0); back.anchorMax = new Vector2(0, 1); back.pivot = new Vector2(0, .5f); back.sizeDelta = new Vector2(48, -4);
                K.TextButton(back, "‹", Theme.News, Theme.Hex("141414"), () => GoTab("friends"), 30);
                var menuRt = K.Rect(head, "Menu"); menuRt.anchorMin = new Vector2(1, 0); menuRt.anchorMax = new Vector2(1, 1); menuRt.pivot = new Vector2(1, .5f); menuRt.sizeDelta = new Vector2(80, -4);
                K.TextButton(menuRt, "MORE", Theme.Panel, Theme.Ink, BroadsideMenu, 16);
                var title = K.Inked(K.Label(head, "BROADSIDE VS. " + them, Theme.Display, 28, Theme.Ink, TextAnchor.MiddleLeft, true), 3, Theme.Friends);
                title.rectTransform.offsetMin = new Vector2(60, 0); title.rectTransform.offsetMax = new Vector2(-90, 0);
                bsStatus = K.Inked(K.Label(K.Strip(K.Rect(area, "Status"), true, 40, 58), "", Theme.Display, 22, Theme.Ink, TextAnchor.MiddleCenter, true), 3, Theme.Pow);
                var boardArea = K.Rect(area, "BoardArea"); boardArea.offsetMin = new Vector2(0, 66); boardArea.offsetMax = new Vector2(0, -104);
                var frame = K.Rect(boardArea, "Frame");
                var fit = frame.gameObject.AddComponent<AspectRatioFitter>(); fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent; fit.aspectRatio = .66f;
                board = frame;
                bsBar = K.Strip(K.Rect(area, "Bar"), false, 56, 4);
                DrawBroadside();
                StartCoroutine(PollBroadside(g.id));
            }, "friends");
        }

        IEnumerator PollBroadside(string id)
        {
            while (bsGame != null && bsGame.id == id)
            {
                yield return new WaitForSecondsRealtime(6);
                if (bsGame == null || bsGame.id != id || bsStatus == null) yield break;
                if (bsGame.your_turn || bsGame.Over || dialog != null) continue;
                RefreshBroadside(false);
            }
        }

        async void RefreshBroadside(bool manual)
        {
            if (bsGame == null) return;
            string id = bsGame.id;
            var g = await ServerLink.BroadsideGet(id);
            if (g == null) { if (manual) Toast(ServerLink.LastError ?? "Couldn't refresh"); return; }
            if (bsGame == null || bsGame.id != id || bsStatus == null) return;
            string j = JsonUtility.ToJson(g);
            if (j == bsJson) { if (manual) Toast("Nothing new yet"); return; }
            bool wasTheirs = !bsGame.your_turn;
            bsGame = g; bsJson = j;
            if (wasTheirs && g.your_turn && g.last != null && g.last.by != g.you && g.last.cell >= 0)
            {
                Sfx.Play(g.last.result >= 2 ? "pow" : "card");
                Toast(g.last.result == 3 ? "They sank your " + g.last.ship + "!" : g.last.result == 2 ? "They hit you!" : "They missed. Your shot!");
            }
            DrawBroadside();
            if (g.Over && !g.you_won) Toast("They sank your fleet");
        }

        // ---------- the fleet while placing ----------
        void RandomFleet()
        {
            for (int tries = 0; tries < 500; tries++)
            {
                var cells = new int[5]; var down = new bool[5]; var used = new HashSet<int>(); bool ok = true;
                for (int i = 0; i < 5 && ok; i++)
                {
                    bool placed = false;
                    for (int t = 0; t < 200 && !placed; t++)
                    {
                        bool d = rand.Next(2) == 1; int c = rand.Next(100);
                        var cs = ShipCells(c, Fleet[i], d);
                        if (cs == null || cs.Any(used.Contains)) continue;
                        foreach (var x in cs) used.Add(x);
                        cells[i] = c; down[i] = d; placed = true;
                    }
                    ok = placed;
                }
                if (ok) { bsCells = cells; bsDown = down; return; }
            }
        }

        static int[] ShipCells(int cell, int len, bool down)
        {
            int r = cell / 10, c = cell % 10;
            if (cell < 0 || cell >= 100 || (down && r + len > 10) || (!down && c + len > 10)) return null;
            var o = new int[len];
            for (int k = 0; k < len; k++) o[k] = down ? cell + k * 10 : cell + k;
            return o;
        }

        bool FleetFits(int[] cells, bool[] down)
        {
            var used = new HashSet<int>();
            for (int i = 0; i < 5; i++)
            {
                var cs = ShipCells(cells[i], Fleet[i], down[i]);
                if (cs == null) return false;
                foreach (var x in cs) if (!used.Add(x)) return false;
            }
            return true;
        }

        int ShipAt(int[] cells, bool[] down, int cell)
        {
            for (int i = 0; i < 5; i++) { var cs = ShipCells(cells[i], Fleet[i], down[i]); if (cs != null && cs.Contains(cell)) return i; }
            return -1;
        }

        void PlaceTap(int cell)
        {
            int s = ShipAt(bsCells, bsDown, cell);
            if (s >= 0 && s != bsSel) { bsSel = s; DrawBroadside(); return; }
            if (bsSel < 0) { Toast("Tap a ship to pick it up"); return; }
            if (s == bsSel) { bsSel = -1; DrawBroadside(); return; }
            var cells = (int[])bsCells.Clone(); cells[bsSel] = cell;
            if (!FleetFits(cells, bsDown)) { Sfx.Play("ui_error"); Toast("It doesn't fit there"); return; }
            bsCells = cells; Sfx.Play("piece_place"); DrawBroadside();
        }

        void TurnShip()
        {
            if (bsSel < 0) { Toast("Tap a ship first, then TURN"); return; }
            var down = (bool[])bsDown.Clone(); down[bsSel] = !down[bsSel];
            if (!FleetFits(bsCells, down)) { Sfx.Play("ui_error"); Toast("No room to turn it there"); return; }
            bsDown = down; DrawBroadside();
        }

        async void FleetReady()
        {
            var g = await ServerLink.BroadsidePlace(bsGame.id, bsCells, bsDown);
            if (g == null) { Toast(ServerLink.LastError ?? "Couldn't place your fleet"); return; }
            bsGame = g; bsJson = JsonUtility.ToJson(g); bsSel = -1;
            Sfx.Play("piece_place");
            Toast(g.phase == "play" ? (g.your_turn ? "Both fleets ready. Fire!" : "Fleets ready. Their shot first.") : "Fleet in place. Waiting for theirs.");
            DrawBroadside();
        }

        async void Fire(int cell)
        {
            var g0 = bsGame;
            if (g0 == null || !g0.your_turn || g0.phase != "play" || g0.Over) return;
            if (g0.your_shots != null && g0.your_shots[cell] != 0) { Toast("You've already fired there"); return; }
            var g = await ServerLink.BroadsideFire(g0.id, cell);
            if (g == null) { Toast(ServerLink.LastError ?? "Couldn't fire"); return; }
            bsGame = g; bsJson = JsonUtility.ToJson(g);
            int res = g.your_shots[cell];
            if (res == 3) { Sfx.Play("ship_sunk"); var sunk = g.last != null ? g.last.ship : "ship"; DrawBroadside(); Burst(g.Over ? "VICTORY!" : "SUNK!", () => { }); Toast("You sank their " + sunk + "!"); return; }
            Sfx.Play(res == 2 ? "pow" : "card");
            Toast(res == 2 ? "HIT!" : "Miss");
            DrawBroadside();
        }

        // ---------- drawing ----------
        void DrawBroadside()
        {
            var g = bsGame; if (g == null || board == null) return;
            K.Clear(board);
            K.Clear(bsBar);
            float W = .66f;   // frame width per height
            if (!g.placed && !g.Over)
            {
                // Placing: your sea fills the width.
                float side = W;   // in height units: a square as wide as the frame
                Grid("You", 0, .02f, 1, .02f + side, (cell, rt) =>
                {
                    int s = ShipAt(bsCells, bsDown, cell);
                    if (s >= 0) ShipCell(rt, s == bsSel ? Theme.Yellow : ShipGrey);
                    int cc = cell; K.Button(rt, () => PlaceTap(cc));
                });
                var legend = K.Label(Box("Legend", .02f, .04f + side, .98f, .98f), "Your fleet: carrier 5 · battleship 4 · cruiser 3 · submarine 3 · destroyer 2.\nTap a ship, then a square to move it. TURN rotates it. Ships can touch but not overlap.", Theme.Body, 17, Theme.Soft, TextAnchor.UpperLeft, true);
                legend.raycastTarget = false;
                bsStatus.text = "PLACE YOUR FLEET";
                ThreeButtons("Shuffle", () => { RandomFleet(); bsSel = -1; DrawBroadside(); }, "Turn", TurnShip, "Ready", FleetReady);
                return;
            }
            // Their sea, big.
            float big = W;
            Grid("Them", 0, .01f, 1, .01f + big, (cell, rt) =>
            {
                int shot = g.your_shots != null && g.your_shots.Length == 100 ? g.your_shots[cell] : 0;
                if (g.Over && g.their_fleet != null && FleetCell(g.their_fleet, cell) && shot < 2) ShipCell(rt, new Color(.55f, .58f, .62f, .6f));
                ShotMark(rt, shot);
                if (g.last != null && g.last.by == g.you && g.last.cell == cell) { var o = K.Img(rt, "Last", new Color(1, 1, 0, .25f)); o.raycastTarget = false; }
                int cc = cell; K.Button(rt, () => Fire(cc));
            });
            // Your sea, small, with their shots.
            float smallH = .29f, smallW = smallH / W;
            float sy = .03f + big;
            var lbl = K.Label(Box("YourLabel", 0, sy, smallW, sy + .03f), "YOUR SEA", Theme.Display, 14, Theme.Soft, TextAnchor.LowerLeft, true); lbl.raycastTarget = false;
            Grid("You", 0, sy + .035f, smallW, sy + .035f + smallH, (cell, rt) =>
            {
                if (g.your_fleet != null && FleetCell(g.your_fleet, cell)) ShipCell(rt, ShipGrey);
                int shot = g.their_shots != null && g.their_shots.Length == 100 ? g.their_shots[cell] : 0;
                ShotMark(rt, shot);
                if (g.last != null && g.last.by != g.you && g.last.cell == cell) { var o = K.Img(rt, "Last", new Color(1, 1, 0, .3f)); o.raycastTarget = false; }
            });
            // Their ships sunk so far.
            var sunkSet = new HashSet<string>(g.sunk ?? new string[0]);
            var info = Box("Info", smallW + .04f, sy, 1, .99f);
            var head = K.Label(info, "THEIR FLEET", Theme.Display, 15, Theme.Soft, TextAnchor.UpperLeft, true); K.Place(head.rectTransform, 0, .86f, 1, 1); head.raycastTarget = false;
            for (int i = 0; i < 5; i++)
            {
                bool gone = sunkSet.Contains(FleetNames[i]);
                var t = K.Label(info, (gone ? "✕ " : "") + FleetNames[i].ToUpperInvariant() + " " + Fleet[i], Theme.Display, 15, gone ? Hit : Theme.Ink, TextAnchor.MiddleLeft, true);
                K.Place(t.rectTransform, 0, .7f - i * .15f, 1, .84f - i * .15f); t.raycastTarget = false;
            }
            string them = g.open ? "AN OPPONENT" : (g.opponent_name ?? "").ToUpperInvariant();
            bsStatus.text = g.Over ? (g.result == "cancelled" ? "CANCELLED" : g.Draw ? "DRAW" : g.you_won ? "POW! FLEET SUNK. YOU WIN!" : them + " WINS")
                : g.open ? "WAITING FOR SOMEONE TO JOIN" : g.phase == "place" ? "WAITING FOR " + them + "'S FLEET" : g.your_turn ? "YOUR SHOT: TAP THEIR SEA" : "WAITING ON " + them;
            if (!g.your_turn || g.Over) ThreeButtons("Refresh", () => RefreshBroadside(true), null, null, g.Over && !g.open ? "Rematch" : null, BroadsideRematch);
        }

        void Grid(string name, float x0, float y0, float x1, float y1, Action<int, RectTransform> cell)
        {
            var bg = Fill(name + "Sea", x0, y0, x1, y1, SeaLine);
            float w = (x1 - x0) / 10, h = (y1 - y0) / 10;
            for (int i = 0; i < 100; i++)
            {
                int r = i / 10, c = i % 10;
                var rt = Box(name + i, x0 + c * w, y0 + r * h, x0 + (c + 1) * w, y0 + (r + 1) * h);
                var img = rt.gameObject.AddComponent<Image>(); img.color = Sea;
                rt.offsetMin = new Vector2(.6f, .6f); rt.offsetMax = new Vector2(-.6f, -.6f);
                cell(i, rt);
            }
        }

        void ShipCell(RectTransform rt, Color c) { var s = K.Img(rt, "Ship", c); K.Place(s.rectTransform, .06f, .06f, .94f, .94f); s.raycastTarget = false; }

        void ShotMark(RectTransform rt, int shot)
        {
            if (shot == 0) return;
            if (shot == 1) { var m = K.Raw(rt, "Miss", Theme.Circle, Miss); K.Place(m.rectTransform, .33f, .33f, .67f, .67f); m.raycastTarget = false; return; }
            if (shot == 3) { var b = K.Img(rt, "Sunk", Theme.Hex("5a0d08")); b.raycastTarget = false; }
            var h = K.Raw(rt, "Hit", Theme.Circle, Hit); K.Place(h.rectTransform, .15f, .15f, .85f, .85f); h.raycastTarget = false;
        }

        static bool FleetCell(ShipPos[] fleet, int cell)
        {
            foreach (var s in fleet) { var cs = ShipCells(s.cell, s.len, s.down); if (cs != null && cs.Contains(cell)) return true; }
            return false;
        }

        void ThreeButtons(string a, Action aa, string b, Action ba, string c, Action ca)
        {
            var labels = new List<string>(); var acts = new List<Action>();
            if (a != null) { labels.Add(a); acts.Add(aa); }
            if (b != null) { labels.Add(b); acts.Add(ba); }
            if (c != null) { labels.Add(c); acts.Add(ca); }
            for (int i = 0; i < labels.Count; i++)
            {
                var rt = K.Rect(bsBar, labels[i]); K.Place(rt, i / (float)labels.Count, 0, (i + 1) / (float)labels.Count, 1);
                rt.offsetMin = new Vector2(i == 0 ? 0 : 4, 0); rt.offsetMax = new Vector2(i == labels.Count - 1 ? 0 : -4, 0);
                bool main = labels[i] == "Ready" || labels[i] == "Rematch";
                K.TextButton(rt, labels[i], main ? Theme.Pow : i == 0 ? Theme.News : Theme.Friends, Theme.Ink, acts[i], 20);
            }
        }

        async void BroadsideRematch()
        {
            var g0 = bsGame; if (g0 == null || string.IsNullOrEmpty(g0.opponent_id)) return;
            var g = await ServerLink.BroadsideCreate(g0.opponent_id);
            if (g == null) { Toast(ServerLink.LastError ?? "Couldn't start a rematch"); return; }
            ShowBroadside(g);
        }

        void BroadsideMenu()
        {
            var g = bsGame; if (g == null) return;
            if (g.Over) { Dialog("BROADSIDE", "This game is over.", new[] { "REFRESH", "CLOSE" }, new Action[] { () => { CloseDialog(); RefreshBroadside(true); }, CloseDialog }, new[] { Theme.Friends, Theme.Panel }); return; }
            Dialog("BROADSIDE", "Sink all five of their ships before they sink yours.", new[] { "REFRESH", g.open ? "CANCEL GAME" : "RESIGN", "CLOSE" },
                new Action[] {
                    () => { CloseDialog(); RefreshBroadside(true); },
                    async () =>
                    {
                        CloseDialog();
                        var r = await ServerLink.BroadsideResign(g.id);
                        if (r == null) { Toast(ServerLink.LastError ?? "Couldn't do that"); return; }
                        bsGame = r; bsJson = JsonUtility.ToJson(r); broadsideGames = null; DrawBroadside();
                    },
                    CloseDialog },
                new[] { Theme.Friends, Theme.Pow, Theme.Panel });
        }
    }
}
