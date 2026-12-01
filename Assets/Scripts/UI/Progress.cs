// "Your Progress": what the hero level means, how to fill the fuel tank, and a completion rating
// (puzzles solved out of every pack puzzle published so far). Opened by tapping the level bar.
using System;
using UnityEngine;
using UnityEngine.UI;
using ThinkFuel.Core;

namespace ThinkFuel.UI
{
    public partial class App
    {
        public const int FuelPerLevel = 100;
        public const int FuelDaily = 20, FuelPuzzle = 10, FuelCards = 15, FuelFriendWin = 15;

        static readonly string[] Ranks = { "ROOKIE", "REGULAR", "SHARP", "MASTERMIND", "LEGEND", "MAXED OUT" };

        static string RankFor(float pct)
        {
            if (pct >= 100) return Ranks[5];
            if (pct >= 75) return Ranks[4];
            if (pct >= 50) return Ranks[3];
            if (pct >= 25) return Ranks[2];
            if (pct >= 10) return Ranks[1];
            return Ranks[0];
        }

        void ProgressScreen()
        {
            RectTransform body;
            Titled("Your Progress", "Your level, fuel and how much you've finished", Theme.Gold, out body);
            var list = ScrollList(body);

            // Level and tank.
            var lv = K.Panel(Row(list, 128), Theme.Panel, 4, 3, .8f);
            var lt = K.Inked(K.Label(lv, "LEVEL " + P.Level, Theme.Display, 34, Theme.Gold, TextAnchor.MiddleLeft, true), 3, Theme.Pow);
            K.Place(lt.rectTransform, 0, .58f, 1, 1); lt.rectTransform.offsetMin = new Vector2(14, 0); lt.rectTransform.offsetMax = new Vector2(-14, -6);
            var bar = K.Rect(lv, "Tank"); K.Place(bar, 0, .36f, 1, .54f); bar.offsetMin = new Vector2(14, 0); bar.offsetMax = new Vector2(-14, 0);
            ProgressBar(bar, P.Fuel / (float)FuelPerLevel, Theme.Yellow);
            int need = FuelPerLevel - P.Fuel;
            var ls = K.Label(lv, P.Fuel + " / " + FuelPerLevel + " fuel · " + need + " more to reach level " + (P.Level + 1), Theme.Body, 17, Theme.Soft, TextAnchor.MiddleLeft, true);
            K.Place(ls.rectTransform, 0, .06f, 1, .32f); ls.rectTransform.offsetMin = new Vector2(14, 0); ls.rectTransform.offsetMax = new Vector2(-14, 0);

            // How to level up.
            var how = K.Panel(Row(list, 216), Theme.Panel, 4, 3, .8f);
            var ht = K.Inked(K.Label(how, "HOW TO LEVEL UP", Theme.Display, 22, Theme.Ink, TextAnchor.MiddleLeft, true), 2, Theme.Gold);
            K.Place(ht.rectTransform, 0, .8f, 1, 1); ht.rectTransform.offsetMin = new Vector2(14, 0); ht.rectTransform.offsetMax = new Vector2(-14, -6);
            var hb = K.Label(how,
                "Every win puts fuel in your tank. Fill it (" + FuelPerLevel + " fuel) and your hero goes up a level: +2 Check credits (+5 every 5th level), a free hint, and new unlocks.\n" +
                "• Daily challenge solved: +" + FuelDaily + "\n" +
                "• Pack or quick-play puzzle solved: +" + FuelPuzzle + "\n" +
                "• Card game cleared: +" + FuelCards + "\n" +
                "• Friend game won: +" + FuelFriendWin,
                Theme.Body, 17, Theme.Ink, TextAnchor.UpperLeft, true);
            K.Place(hb.rectTransform, 0, 0, 1, .8f); hb.rectTransform.offsetMin = new Vector2(14, 8); hb.rectTransform.offsetMax = new Vector2(-14, 0);

            // Completion rating across every published pack puzzle.
            int perGame = Packs.Count * Packs.PerPack, total = Packs.Games.Length * perGame, solved = 0, stars = 0, packsDone = 0;
            foreach (var g in Packs.Games)
                for (int k = 0; k < Packs.Count; k++)
                {
                    int c = P.PackCount(g, k); solved += c; stars += P.PackStars(g, k);
                    if (c == Packs.PerPack) packsDone++;
                }
            float pct = total == 0 ? 0 : 100f * solved / total;
            var cp = K.Panel(Row(list, 150), Theme.Panel, 4, 3, .8f);
            var ct = K.Inked(K.Label(cp, "COMPLETION · " + RankFor(pct), Theme.Display, 22, Theme.Ink, TextAnchor.MiddleLeft, true), 2, Theme.Gold);
            K.Place(ct.rectTransform, 0, .74f, 1, 1); ct.rectTransform.offsetMin = new Vector2(14, 0); ct.rectTransform.offsetMax = new Vector2(-14, -6);
            var cn = K.Label(cp, solved + " of " + total + " puzzles solved (" + pct.ToString(pct > 0 && pct < 1 ? "0.0" : "0") + "%)", Theme.Display, 20, Theme.Yellow, TextAnchor.MiddleLeft, true);
            K.Place(cn.rectTransform, 0, .52f, 1, .74f); cn.rectTransform.offsetMin = new Vector2(14, 0); cn.rectTransform.offsetMax = new Vector2(-14, 0);
            var cb = K.Rect(cp, "Bar"); K.Place(cb, 0, .36f, 1, .5f); cb.offsetMin = new Vector2(14, 0); cb.offsetMax = new Vector2(-14, 0);
            ProgressBar(cb, pct / 100f, Theme.Gold);
            var cs = K.Label(cp, packsDone + " of " + Packs.Games.Length * Packs.Count + " packs finished · " + stars + " beat par · new packs are added over time",
                Theme.Body, 15, Theme.Soft, TextAnchor.MiddleLeft, true);
            K.Place(cs.rectTransform, 0, .04f, 1, .32f); cs.rectTransform.offsetMin = new Vector2(14, 0); cs.rectTransform.offsetMax = new Vector2(-14, 0);

            // VIP and today's pack puzzles.
            Note(list, (P.IsVip ? "VIP until " + new DateTime(P.VipUntil, DateTimeKind.Utc).ToLocalTime().ToString("MMM d") + " (no ads, 10 pack puzzles a day). " : "") + PackAllowanceLine() + ". Free hints: " + P.FreeHints + ". Check credits: " + P.Credits + ".", 50);

            // Per game.
            foreach (var g in Packs.Games)
            {
                int c = 0; for (int k = 0; k < Packs.Count; k++) c += P.PackCount(g, k);
                var r = K.Panel(Row(list, 46), Theme.Panel, 3, 2, .7f);
                var n = K.Label(r, TypeNames[g].ToUpperInvariant(), Theme.Display, 17, Theme.Ink, TextAnchor.MiddleLeft, true);
                K.Place(n.rectTransform, 0, 0, .4f, 1); n.rectTransform.offsetMin = new Vector2(12, 0);
                var gb = K.Rect(r, "Bar"); K.Place(gb, .4f, .35f, .78f, .65f);
                ProgressBar(gb, c / (float)perGame, IsWordKey(g) ? Theme.Words : Theme.Puzzles);
                var v = K.Label(r, c + "/" + perGame, Theme.Display, 17, Theme.Soft, TextAnchor.MiddleRight, true);
                K.Place(v.rectTransform, .78f, 0, 1, 1); v.rectTransform.offsetMax = new Vector2(-12, 0);
            }
            UnlockRows(list);
        }

        static void ProgressBar(RectTransform rt, float frac, Color fill)
        {
            K.Img(rt, "Edge", Theme.Ink).raycastTarget = false;
            var hole = K.Img(rt, "Hole", Color.black); hole.raycastTarget = false; K.Place(hole.rectTransform, 0, 0, 1, 1, 2);
            var f = K.Img(hole.transform, "Fill", fill); f.raycastTarget = false;
            f.rectTransform.anchorMin = Vector2.zero; f.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(frac), 1);
            f.rectTransform.offsetMin = f.rectTransform.offsetMax = Vector2.zero;
        }
    }
}
