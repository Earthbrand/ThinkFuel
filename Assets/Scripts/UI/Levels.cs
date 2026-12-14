// Think Fuel: what levels are for, VIP, and the daily pack-puzzle allowance.
//  - Every level up: +2 Check credits and a free hint (every 5th level: +5 credits).
//  - Levels unlock card-table colours and card backs (picked under Your Progress).
//  - The level shows as a badge next to names on leaderboards and in friends lists.
//  - Pack puzzles: 3 a day free (watch an ad for 3 more), 10 a day with VIP. VIP also means no ads.
using System;
using ThinkFuel.Core;
using UnityEngine;

namespace ThinkFuel.UI
{
    public partial class App
    {
        public struct Unlock { public string Name; public int Level; public Color Colour; }

        static readonly Unlock[] Felts = {
            new Unlock { Name = "Green felt", Level = 1, Colour = Theme.Hex("0f4a42") },
            new Unlock { Name = "Navy felt", Level = 3, Colour = Theme.Hex("13284a") },
            new Unlock { Name = "Burgundy felt", Level = 5, Colour = Theme.Hex("4a1020") },
            new Unlock { Name = "Charcoal felt", Level = 8, Colour = Theme.Hex("232227") },
            new Unlock { Name = "Royal purple felt", Level = 12, Colour = Theme.Hex("2f1748") },
        };
        static readonly Unlock[] Backs = {
            new Unlock { Name = "Teal card backs", Level = 1, Colour = Theme.Hex("0b5a4f") },
            new Unlock { Name = "Red card backs", Level = 4, Colour = Theme.Hex("8e1620") },
            new Unlock { Name = "Gold card backs", Level = 6, Colour = Theme.Hex("a07a12") },
            new Unlock { Name = "Midnight card backs", Level = 10, Colour = Theme.Hex("16203d") },
            new Unlock { Name = "Hot pink card backs", Level = 15, Colour = Theme.Hex("a3185e") },
        };

        Color FeltColour { get { int i = Mathf.Clamp(P.Felt, 0, Felts.Length - 1); return P.Level >= Felts[i].Level ? Felts[i].Colour : Felts[0].Colour; } }
        Color BackColour { get { int i = Mathf.Clamp(P.Back, 0, Backs.Length - 1); return P.Level >= Backs[i].Level ? Backs[i].Colour : Backs[0].Colour; } }

        /// <summary>Rewards for reaching a level, with a pop-up saying what came with it.</summary>
        void LevelReward(int lv)
        {
            Sfx.Play("level_up");
            int credits = lv % 5 == 0 ? 5 : 2;
            P.Credits += credits; P.FreeHints += 1;
            string unlocked = "";
            foreach (var u in Felts) if (u.Level == lv) unlocked += "\n• " + u.Name;
            foreach (var u in Backs) if (u.Level == lv) unlocked += "\n• " + u.Name;
            string text = "+" + credits + " Check credits and a free hint." + (unlocked != "" ? "\nUnlocked:" + unlocked + "\n(Pick them under Your Progress: tap the level bar.)" : "");
            StartCoroutine(LevelPopup(lv, text));
        }

        System.Collections.IEnumerator LevelPopup(int lv, string text)
        {
            // Wait for any celebration or ad to finish first.
            while (dialog != null) yield return new WaitForSecondsRealtime(.5f);
            yield return new WaitForSecondsRealtime(1.2f);
            Dialog("LEVEL " + lv + "!", text, new[] { "NICE" }, new Action[] { CloseDialog }, new[] { Theme.Gold });
        }

        /// <summary>Starts a pack puzzle if today's allowance has room; otherwise offers an ad (or says come back tomorrow for VIP).</summary>
        void PlayPackPuzzle(string game, int pack, int index)
        {
            P.RollPackDay(DateTime.Today);
            Action go = () =>
            {
                P.PackPlays++; Save();
                StartPuzzle(Packs.Create(game, pack, index), false, index, game, pack);
            };
            if (P.PackPlays < P.PackPlaysAllowed) { go(); return; }
            if (P.IsVip) { Toast("That's your " + P.PackPlaysAllowed + " pack puzzles for today. More tomorrow!"); return; }
            Dialog("OUT OF PACK PUZZLES", "You've played your " + P.PackPlaysAllowed + " pack puzzles for today. Watch a short ad for 3 more, or come back tomorrow. VIP gets 10 a day with no ads.",
                new[] { "WATCH AD: +3", "LATER" },
                new Action[] { () => { CloseDialog(); Rewarded("3 more pack puzzles", () => { P.PackExtra += 3; Save(); go(); }); }, CloseDialog },
                new[] { Theme.Yellow, Theme.Panel });
        }

        string PackAllowanceLine()
        {
            P.RollPackDay(DateTime.Today);
            int left = Math.Max(0, P.PackPlaysAllowed - P.PackPlays);
            return (P.IsVip ? "VIP: " : "") + left + " pack puzzle" + (left == 1 ? "" : "s") + " left today";
        }

        /// <summary>The unlocks list on Your Progress: tap one you've reached to use it.</summary>
        void UnlockRows(RectTransform list)
        {
            Section(list, "UNLOCKS");
            for (int i = 0; i < Felts.Length; i++) UnlockRow(list, Felts[i], P.Felt == i, i, true);
            for (int i = 0; i < Backs.Length; i++) UnlockRow(list, Backs[i], P.Back == i, i, false);
            Note(list, "More heroes and account pictures are coming as level unlocks.", 40);
        }

        void UnlockRow(RectTransform list, Unlock u, bool inUse, int index, bool felt)
        {
            bool open = P.Level >= u.Level;
            var row = Row(list, 52);
            var inner = K.Panel(row, inUse && open ? Color.Lerp(Theme.Gold, Color.black, .5f) : Theme.Panel, 3, 2, .6f);
            var sw = K.Rect(inner, "Swatch"); K.Place(sw, 0, .15f, 0, .85f); sw.offsetMin = new Vector2(10, 0); sw.offsetMax = new Vector2(50, 0);
            K.Img(sw, "Edge", Theme.Ink).raycastTarget = false;
            var fill = K.Img(sw, "Fill", u.Colour); K.Place(fill.rectTransform, 0, 0, 1, 1, 2); fill.raycastTarget = false;
            var t = K.Label(inner, u.Name.ToUpperInvariant(), Theme.Display, 19, open ? Theme.Ink : Theme.Soft, TextAnchor.MiddleLeft, true);
            K.Place(t.rectTransform, 0, 0, .72f, 1); t.rectTransform.offsetMin = new Vector2(60, 0);
            var tag = K.Label(inner, !open ? "LEVEL " + u.Level : inUse ? "IN USE" : "USE", Theme.Display, 18, !open ? Theme.Soft : Theme.Yellow, TextAnchor.MiddleRight, true);
            K.Place(tag.rectTransform, .72f, 0, 1, 1); tag.rectTransform.offsetMax = new Vector2(-12, 0);
            K.Button(row, () =>
            {
                if (!open) { Toast("Unlocks at level " + u.Level); return; }
                if (felt) P.Felt = index; else P.Back = index;
                Save(); Show(ProgressScreen, currentTab);
            });
        }
    }
}
