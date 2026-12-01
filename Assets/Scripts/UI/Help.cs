// Help: opened from the account menu. Report a bug (sent to the server, or by email when offline),
// how to play every game, common questions, and a support email.
using System;
using ThinkFuel.Core;
using ThinkFuel.Online;
using UnityEngine;
using UnityEngine.UI;

namespace ThinkFuel.UI
{
    public partial class App
    {
        string helpFrom = "home"; // the screen the player was on when they opened Help, sent with bug reports

        void OpenHelp() { helpFrom = currentTab; Show(HelpScreen, null); }

        void HelpScreen()
        {
            var area = K.Rect(content, "Help"); K.Place(area, 0, 0, 1, 1, 12);
            var head = K.Strip(K.Rect(area, "Head"), true, 52);
            var back = K.Rect(head, "Back"); back.anchorMin = new Vector2(0, 0); back.anchorMax = new Vector2(0, 1); back.pivot = new Vector2(0, .5f); back.sizeDelta = new Vector2(48, -4);
            K.TextButton(back, "‹", Theme.News, Theme.Hex("141414"), () => GoTab(helpFrom), 30);
            var title = K.Inked(K.Label(head, "HELP", Theme.Display, 32, Theme.Ink, TextAnchor.MiddleLeft, true), 3, Theme.Pow);
            title.rectTransform.offsetMin = new Vector2(60, 0);

            // Scrolling column of sections.
            var view = K.Rect(area, "View"); view.offsetMax = new Vector2(0, -60);
            view.gameObject.AddComponent<RectMask2D>();
            var hit = view.gameObject.AddComponent<Image>(); hit.color = new Color(0, 0, 0, 0);
            var col = K.Rect(view, "Column");
            col.anchorMin = new Vector2(0, 1); col.anchorMax = new Vector2(1, 1); col.pivot = new Vector2(.5f, 1); col.sizeDelta = Vector2.zero;
            var layout = col.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 8; layout.childControlHeight = true; layout.childControlWidth = true;
            layout.childForceExpandHeight = false; layout.childForceExpandWidth = true; layout.padding = new RectOffset(2, 2, 2, 24);
            col.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.content = col; scroll.viewport = view; scroll.horizontal = false; scroll.movementType = ScrollRect.MovementType.Elastic;

            HelpButton(col, "REPORT A BUG", Theme.Pow, OpenBugReport);
            HelpText(col, "Something broken or odd? Tell us what happened and we'll fix it. Your game version and phone model are sent with it.", Theme.Soft);

            HelpHeading(col, "HOW TO PLAY");
            foreach (var key in WordData.Loaded ? Daily.All : Daily.Logic)
            {
                var p = Daily.Create(key, 1);
                HelpText(col, "<b>" + p.Name.ToUpperInvariant() + "</b>  " + p.Rules, Theme.Ink);
            }
            HelpText(col, "<b>GOLF</b>  Clear all seven columns. Tap a bottom card that is one higher or one lower than the card on the pile. Aces are high or low. Tap the deck when you're stuck.", Theme.Ink);
            HelpText(col, "<b>KLONDIKE</b>  Build each suit up from ace to king on the four foundations. Columns go down in alternating colours, and only a king can fill an empty column. Tap a card to move it (with any cards on top of it); tap the deck to turn a card. When the deck runs out, tap it again to turn the pile back over.", Theme.Ink);
            HelpText(col, "<b>FREECELL</b>  All cards are face up. Build each suit up from the ace. Columns go down in alternating colours, and any card can fill an empty column. The four free cells each hold one card. Tap a card to move it; if it has nowhere else to go, it goes to a free cell. A run of cards can move at once when there's room to move it one card at a time.", Theme.Ink);
            HelpText(col, "<b>FOUR DOWN</b>  Take turns dropping chips into the board. Four in a row across, down or diagonally wins. Against a friend, take your turn whenever you like; a player who doesn't move for 3 days loses the game.", Theme.Ink);

            HelpHeading(col, "QUESTIONS");
            HelpText(col, "<b>What is fuel?</b>  Every solved puzzle and win fills your hero's fuel tank. A full tank raises your level. Tap the level bar at the top to see how much fuel each win gives and how many puzzles you've finished.", Theme.Ink);
            HelpText(col, "<b>Hints and Check</b>  AD: HINT shows one step after a short ad, framed in green. CHECK marks wrong squares in red and costs one credit; you start with 3 and earn 1 for every puzzle you solve.", Theme.Ink);
            HelpText(col, "<b>Saving my progress</b>  Open the account menu and sign in with Apple. Your progress then saves to the cloud and comes back on a new iPhone.", Theme.Ink);
            HelpText(col, "<b>Deleting my account</b>  Account menu, then Account, then Delete account. It removes everything we keep about you.", Theme.Ink);
            HelpText(col, "<b>Daily puzzles</b>  Everyone gets the same five puzzles each day, picked from all the logic and word puzzles. Your fastest times count in the weekly league with your friends, which resets every Monday.", Theme.Ink);

            HelpHeading(col, "STILL STUCK?");
            HelpButton(col, "SEND US A REPORT", Theme.Pow, OpenBugReport);
            HelpText(col, "Think Fuel " + AppVersion() + " · OrbitNorth Software · Made in Canada", Theme.Soft);
        }

        // ---------- help building blocks (laid out top to bottom by the column) ----------
        void HelpHeading(RectTransform col, string text)
        {
            var t = K.Inked(K.Label(col, text, Theme.Display, 26, Theme.Yellow, TextAnchor.LowerLeft), 2);
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
            t.gameObject.AddComponent<LayoutElement>().minHeight = 44;
        }

        void HelpText(RectTransform col, string text, Color c)
        {
            var t = K.Label(col, text, Theme.Body, 17, c, TextAnchor.UpperLeft);
            t.supportRichText = true; t.verticalOverflow = VerticalWrapMode.Overflow;
        }

        void HelpButton(RectTransform col, string label, Color fill, Action onTap)
        {
            var holder = K.Rect(col, "Row");
            holder.gameObject.AddComponent<LayoutElement>().minHeight = 54;
            K.TextButton(holder, label, fill, Theme.Ink, onTap, 20);
        }

        // ---------- bug report ----------
        InputField bugText;

        void OpenBugReport()
        {
            CloseDialog();
            var shade = Shade("Dialog", .6f); dialog = shade.gameObject;
            K.Button(shade, CloseDialog);
            var box = K.Rect(shade, "Box");
            box.anchorMin = box.anchorMax = new Vector2(.5f, .62f); box.sizeDelta = new Vector2(330, 360);
            box.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0);
            K.Button(box, () => { });
            var inner = K.Panel(box, Theme.Panel, 6, 3, .7f);
            box.Find("Shadow").GetComponent<Image>().color = Theme.Pow;
            var t = K.Inked(K.Label(inner, "REPORT A BUG", Theme.Display, 26, Theme.Yellow, TextAnchor.MiddleCenter, true), 2);
            K.Strip(t.rectTransform, true, 40, 10);
            var hint = K.Label(inner, "What happened, and what were you doing just before?", Theme.Body, 16, Theme.Soft, TextAnchor.MiddleCenter, true);
            K.Strip(hint.rectTransform, true, 24, 52);

            bugText = K.Input(inner, "Type here...", 18);
            var fieldRt = (RectTransform)bugText.transform.parent; K.Strip(fieldRt, true, 150, 82);
            fieldRt.offsetMin = new Vector2(14, fieldRt.offsetMin.y); fieldRt.offsetMax = new Vector2(-14, fieldRt.offsetMax.y);
            bugText.lineType = InputField.LineType.MultiLineNewline; bugText.characterLimit = 1000;
            bugText.textComponent.horizontalOverflow = HorizontalWrapMode.Wrap; bugText.textComponent.alignment = TextAnchor.UpperLeft;
            bugText.placeholder.GetComponent<Text>().alignment = TextAnchor.UpperLeft;

            var rows = K.Rect(inner, "Buttons"); K.Strip(rows, false, 56, 14);
            rows.offsetMin = new Vector2(14, rows.offsetMin.y); rows.offsetMax = new Vector2(-14, rows.offsetMax.y);
            var send = K.Rect(rows, "Send"); K.Place(send, .5f, 0, 1, 1); send.offsetMin = new Vector2(5, 0);
            K.TextButton(send, "SEND", Theme.Pow, Theme.Ink, SendBugReport, 20);
            var cancel = K.Rect(rows, "Cancel"); K.Place(cancel, 0, 0, .5f, 1); cancel.offsetMax = new Vector2(-5, 0);
            K.TextButton(cancel, "CANCEL", Theme.Panel, Theme.Ink, CloseDialog, 20);
        }

        async void SendBugReport()
        {
            var message = bugText != null ? bugText.text.Trim() : "";
            if (message.Length < 5) { Toast("Tell us a little about what happened first"); return; }
            string device = SystemInfo.deviceModel, os = SystemInfo.operatingSystem, version = AppVersion();
            if (!ServerLink.Online) await ServerLink.Connect(PlayerName());
            if (await ServerLink.ReportBug(message, helpFrom, version, device, os)) { CloseDialog(); Toast("Thanks! Your report was sent."); return; }
            // Not sent (offline, or the daily limit): keep the form open so nothing typed is lost.
            Toast(ServerLink.Online ? "Couldn't send that just now. Please try again later." : "You're offline. Connect and tap SEND again.");
        }

        /// <summary>"1.0 (7)": the version, plus the build number Build Automation stamps into Resources/build_number.</summary>
        static string AppVersion()
        {
            var b = Resources.Load<TextAsset>("build_number");
            return Application.version + (b != null && !string.IsNullOrEmpty(b.text.Trim()) ? " (" + b.text.Trim() + ")" : "");
        }
    }
}
