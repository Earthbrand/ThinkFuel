// Think Fuel section screens: Daily Challenges, Puzzle Games, Card Games, Challenge a Friend, hero picker.
using System;
using System.Collections.Generic;
using ThinkFuel.Core;
using ThinkFuel.Online;
using UnityEngine;
using UnityEngine.UI;

namespace ThinkFuel.UI
{
    public partial class App
    {
        static readonly string[] PuzzleNames = { "Zip Line", "Spark Drop", "Flip Grid", "Pixel Pop", "Number Crunch" };

        /// <summary>Screen title in inked comic lettering with a coloured drop shadow, plus a subtitle.</summary>
        RectTransform Titled(string title, string sub, Color color, out RectTransform body)
        {
            var area = K.Rect(content, "Screen"); K.Place(area, 0, 0, 1, 1, 12);
            var head = K.Strip(K.Rect(area, "Title"), true, 50);
            var t = K.Inked(K.Label(head, title.ToUpperInvariant(), Theme.Display, 38, Theme.Ink, TextAnchor.MiddleLeft, true), 3, color);
            var s = K.Label(K.Strip(K.Rect(area, "Sub"), true, 22, 50), sub.ToUpperInvariant(), Theme.Body, 16, Theme.Soft, TextAnchor.MiddleLeft, true);
            body = K.Rect(area, "Body"); body.offsetMax = new Vector2(0, -80);
            return area;
        }

        /// <summary>Vertical scrolling list. Add rows with Row().</summary>
        RectTransform ScrollList(RectTransform parent)
        {
            var view = K.Rect(parent, "Scroll");
            var sr = view.gameObject.AddComponent<ScrollRect>(); sr.horizontal = false; sr.movementType = ScrollRect.MovementType.Clamped;
            view.gameObject.AddComponent<RectMask2D>();
            var hit = view.gameObject.AddComponent<Image>(); hit.color = new Color(0, 0, 0, 0);
            var list = K.Rect(view, "List");
            list.anchorMin = new Vector2(0, 1); list.anchorMax = new Vector2(1, 1); list.pivot = new Vector2(.5f, 1); list.sizeDelta = Vector2.zero;
            var lg = list.gameObject.AddComponent<VerticalLayoutGroup>(); lg.spacing = 12; lg.padding = new RectOffset(0, 8, 2, 12);
            lg.childControlHeight = true; lg.childControlWidth = true; lg.childForceExpandHeight = false; lg.childForceExpandWidth = true;
            var fitter = list.gameObject.AddComponent<ContentSizeFitter>(); fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            sr.content = list; sr.viewport = view;
            return list;
        }

        RectTransform Row(RectTransform list, float height)
        {
            var r = K.Rect(list, "Row"); var le = r.gameObject.AddComponent<LayoutElement>(); le.preferredHeight = height; le.minHeight = height; return r;
        }

        // ---------- Daily Challenges ----------
        void DailyList()
        {
            RectTransform body;
            Titled("Daily Challenges", DateTime.Today.ToString("dddd, MMM d") + " · the same 5 puzzles for everyone", Theme.Daily, out body);
            var list = ScrollList(body);
            for (int k = 0; k < 5; k++)
            {
                int kk = k; bool done = P.DailyDone[k];
                ListRow(Row(list, 66), (k + 1).ToString(), PuzzleNames[k].ToUpperInvariant(),
                    done ? "Solved in " + Clock(P.DailySeconds[k]) : "1 to 3 minutes", done ? "DONE" : "PLAY", Theme.Daily,
                    () => { if (P.DailyDone[kk]) Toast("Already solved today. Try Puzzle Games for more!"); else StartPuzzle(Daily.ForDate(DateTime.Today, kk), true, kk); });
            }
            if (DailyDoneCount() == 5)
            {
                var share = Row(list, 70);
                var b = K.TextButton(share, "Copy result to share", Theme.Daily, Theme.Ink, () => { GUIUtility.systemCopyBuffer = ShareText(); Toast("Result copied. Paste it in your group chat!"); });
            }
            // Friend league (sample data until the server is live).
            var leagueRow = Row(list, 250);
            var inner = K.Panel(leagueRow, Theme.Panel, 6, 3, .7f);
            var lt = K.Inked(K.Label(inner, "FRIEND LEAGUE · THIS WEEK", Theme.Display, 24, Theme.Ink, TextAnchor.UpperLeft, true), 3, Theme.Daily);
            K.Strip(lt.rectTransform, true, 36, 10); lt.rectTransform.offsetMin = new Vector2(12, lt.rectTransform.offsetMin.y); lt.rectTransform.offsetMax = new Vector2(-12, lt.rectTransform.offsetMax.y);
            var rows = new List<KeyValuePair<string, int>>();
            if (league != null && league.rows != null && league.rows.Length > 0)
                foreach (var r in league.rows) rows.Add(new KeyValuePair<string, int>(r.you ? "You" : r.name, r.score));
            else
            {   // Sample friends until the server answers.
                rows.Add(new KeyValuePair<string, int>("Sarah", 742)); rows.Add(new KeyValuePair<string, int>("Dev", 655));
                rows.Add(new KeyValuePair<string, int>("Mom", 590)); rows.Add(new KeyValuePair<string, int>("Jake", 512));
                rows.Add(new KeyValuePair<string, int>("You", P.DailyScore()));
                rows.Sort((a, b2) => b2.Value.CompareTo(a.Value));
            }
            while (rows.Count > 5) rows.RemoveAt(rows.Count - 1);
            for (int i = 0; i < rows.Count; i++)
            {
                var line = K.Rect(inner, "Line"); K.Place(line, 0, .86f - (i + 1) * .16f, 1, .86f - i * .16f); line.offsetMin = new Vector2(12, 0); line.offsetMax = new Vector2(-12, 0);
                var c = rows[i].Key == "You" ? Theme.Yellow : Theme.Ink;
                K.Label(line, (i + 1) + ". " + rows[i].Key.ToUpperInvariant(), Theme.Display, 19, c);
                K.Label(line, rows[i].Value.ToString(), Theme.Display, 19, c, TextAnchor.MiddleRight);
            }
        }

        string ShareText()
        {
            var s = "THINK FUEL · Daily " + DateTime.Today.ToString("MMM d") + "\n";
            for (int k = 0; k < 5; k++) s += "⚡ " + PuzzleNames[k] + "  " + Clock(P.DailySeconds[k]) + "\n";
            return s + "Score " + P.DailyScore() + ". Can you beat me?";
        }

        static string Clock(int secs) { return (secs / 60) + ":" + (secs % 60).ToString("00"); }

        // ---------- Puzzle Games ----------
        void PuzzleList()
        {
            RectTransform body;
            Titled("Puzzle Games", "Unlimited puzzles once the daily set is done", Theme.Puzzles, out body);
            var list = ScrollList(body);
            var freeRow = Row(list, 60);
            var fi = K.Panel(freeRow, Theme.Panel, 4, 3, .7f);
            var ft = K.Label(fi, "FREE PUZZLES LEFT TODAY: " + P.FreePuzzlesLeft, Theme.Display, 18, Theme.Ink, TextAnchor.MiddleLeft, true);
            K.Place(ft.rectTransform, 0, 0, .62f, 1); ft.rectTransform.offsetMin = new Vector2(12, 0);
            var more = K.Rect(fi, "More"); K.Place(more, .62f, .15f, 1, .85f); more.offsetMax = new Vector2(-10, 0);
            K.TextButton(more, "AD: +3 puzzles", Theme.Yellow, Theme.Hex("141414"), () => Rewarded("3 more puzzles", () => { P.FreePuzzlesLeft += 3; Save(); Show(PuzzleList, "puzzles"); }), 17);
            for (int k = 0; k < 5; k++)
            {
                int kk = k;
                ListRow(Row(list, 66), (k + 1).ToString(), PuzzleNames[k].ToUpperInvariant(), Daily.Create(Daily.Order[k], 1).Rules.Split('.')[0] + ".", "PLAY", Theme.Puzzles, () =>
                {
                    Action go = () => { P.FreePuzzlesLeft--; Save(); StartPuzzle(Daily.Create(Daily.Order[kk], DateTime.Now.Ticks), false, kk); };
                    if (P.FreePuzzlesLeft > 0) go(); else Rewarded("3 more puzzles", () => { P.FreePuzzlesLeft += 3; Save(); go(); });
                });
            }
        }

        // ---------- Card Games ----------
        void CardsList()
        {
            RectTransform body;
            Titled("Card Games", "Classic solo card games, any time", Theme.Cards, out body);
            var list = ScrollList(body);
            var golfRow = Row(list, 210);
            var gi = K.Panel(golfRow, Theme.Panel, 6, 3, .7f);
            var gt = K.Inked(K.Label(gi, "GOLF SOLITAIRE", Theme.Display, 28, Theme.Ink, TextAnchor.UpperLeft, true), 3, Theme.Cards);
            K.Place(gt.rectTransform, 0, .74f, 1, 1); gt.rectTransform.offsetMin = new Vector2(12, 0); gt.rectTransform.offsetMax = new Vector2(-12, -10);
            var rules = K.Label(gi, "Clear all seven columns. Tap a bottom card that is one higher or one lower than the card on the pile. Tap the deck when you're stuck.", Theme.Body, 17, Theme.Soft, TextAnchor.UpperLeft, true);
            K.Place(rules.rectTransform, 0, .34f, 1, .74f); rules.rectTransform.offsetMin = new Vector2(12, 0); rules.rectTransform.offsetMax = new Vector2(-12, 0);
            var b1 = K.Rect(gi, "Daily"); K.Place(b1, 0, .05f, .5f, .3f); b1.offsetMin = new Vector2(12, 0); b1.offsetMax = new Vector2(-6, 0);
            K.TextButton(b1, "Daily deal", Theme.Cards, Theme.Ink, () => StartGolf(Daily.DateSeed(DateTime.Today)));
            var b2 = K.Rect(gi, "Random"); K.Place(b2, .5f, .05f, 1, .3f); b2.offsetMin = new Vector2(6, 0); b2.offsetMax = new Vector2(-12, 0);
            K.TextButton(b2, "Random deal", Theme.News, Theme.Hex("141414"), () => StartGolf(DateTime.Now.Ticks));
            ListRow(Row(list, 66), "+", "KLONDIKE, FREECELL, SPIDER", "Coming in the full build", "", Theme.Cards, null);
        }

        // ---------- Challenge a Friend ----------
        void FriendsList()
        {
            RectTransform body;
            Titled("Challenge a Friend", "Take your turn whenever. We'll ping your friend.", Theme.Friends, out body);
            var list = ScrollList(body);
            OnlineFriendsRows(list);
            ListRow(Row(list, 66), "C", "PRACTICE VS. COMPUTER", "Four Down \u00b7 record " + P.SarahWins + "\u2013" + P.SarahLosses, "PLAY", Theme.Friends, StartFourDown);
        }

        // ---------- Hero picker ----------
        string draftGender, draftName; int draftLook;
        static readonly Color[] Tones = { Theme.Hex("f1d3bd"), Theme.Hex("ddb08a"), Theme.Hex("b98658"), Theme.Hex("8d5a35"), Theme.Hex("5e3a22"), Theme.Hex("3b2414") };
        const int FinishedLook = 2; // the look the 2 finished portraits show; other looks need their own art

        void HeroPicker()
        {
            if (draftGender == null) { draftGender = P.HeroGender; draftLook = P.HeroLook; draftName = P.PlayerName; }
            RectTransform body;
            Titled("Choose your hero", "Your hero fronts every win and every share card", Theme.Pow, out body);

            var artArea = K.Rect(body, "ArtArea"); K.Place(artArea, .05f, .5f, .95f, 1);
            var nameField = K.Input(body, "Your name (friends see this)", 22); K.Place((RectTransform)nameField.transform.parent, 0, .415f, 1, .485f);
            nameField.characterLimit = 16; nameField.text = draftName ?? "";
            nameField.onValueChanged.AddListener(v => draftName = v);
            var artBox = K.Rect(artArea, "Art");
            var fit = artBox.gameObject.AddComponent<AspectRatioFitter>(); fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent; fit.aspectRatio = 505f / 556f;
            var frame = K.Panel(artBox, Color.black, 7, 3, 0);
            artBox.Find("Shadow").GetComponent<Image>().color = Theme.Pow;
            K.Raw(frame, "Hero", Theme.Hero(draftGender));
            if (draftLook != FinishedLook)
            {
                var rib = K.Img(frame, "Ribbon", new Color(0, 0, 0, .8f)); K.Place(rib.rectTransform, 0, 0, 1, .13f);
                K.Label(rib.transform, "PREVIEW: FINAL ART FOR THIS LOOK IS IN PRODUCTION", Theme.Display, 14, Theme.Yellow, TextAnchor.MiddleCenter, true);
            }

            var g = K.Rect(body, "Gender"); K.Place(g, 0, .31f, 1, .4f);
            var m = K.Rect(g, "Male"); K.Place(m, 0, 0, .5f, 1); m.offsetMax = new Vector2(-6, 0);
            K.TextButton(m, "Male", draftGender == "m" ? Theme.Yellow : Theme.News, Theme.Hex("141414"), () => { draftGender = "m"; Show(HeroPicker, ""); });
            var f = K.Rect(g, "Female"); K.Place(f, .5f, 0, 1, 1); f.offsetMin = new Vector2(6, 0);
            K.TextButton(f, "Female", draftGender == "f" ? Theme.Yellow : Theme.News, Theme.Hex("141414"), () => { draftGender = "f"; Show(HeroPicker, ""); });

            var lbl = K.Label(K.Place(K.Rect(body, "ToneLabel"), 0, .24f, 1, .3f), "SKIN TONE AND FEATURES", Theme.Display, 18, Theme.Ink);
            var tones = K.Rect(body, "Tones"); K.Place(tones, 0, .13f, 1, .24f);
            for (int k = 0; k < Tones.Length; k++)
            {
                int kk = k; var slot = K.Rect(tones, "Slot" + k);
                K.Place(slot, k / 6f, 0, (k + 1) / 6f, 1, 5);
                var sw = K.Rect(slot, "Tone" + k);
                var a = sw.gameObject.AddComponent<AspectRatioFitter>(); a.aspectMode = AspectRatioFitter.AspectMode.FitInParent; a.aspectRatio = 1;
                if (k == draftLook) K.Raw(sw, "Selected", Theme.Circle, Theme.Yellow);
                var ring = K.Raw(sw, "Ring", Theme.Circle, Color.black); K.Place(ring.rectTransform, .08f, .08f, .92f, .92f);
                var dot = K.Raw(sw, "Tone", Theme.Circle, Tones[k]); K.Place(dot.rectTransform, .14f, .14f, .86f, .86f);
                K.Button(sw, () => { draftLook = kk; Show(HeroPicker, ""); });
            }

            var go = K.Rect(body, "Save"); K.Place(go, 0, 0, 1, .1f);
            K.TextButton(go, P.HeroChosen ? "Save hero" : "Suit up", Theme.Pow, Theme.Ink, () =>
            {
                var nm = (draftName ?? "").Trim();
                if (nm.Length < 2) { Toast("Pick a name your friends will see"); return; }
                P.HeroGender = draftGender; P.HeroLook = draftLook; P.HeroChosen = true; P.PlayerName = nm; draftGender = null; Save(); UpdateHud();
                if (ServerLink.Online) { var _ = ServerLink.SetName(nm); } else ConnectServer();
                Toast("Hero locked in"); Show(Home, "home");
            }, 24);
        }
    }
}
