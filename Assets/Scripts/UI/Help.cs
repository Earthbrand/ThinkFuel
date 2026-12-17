// Help: opened from the account menu. Four buttons: How to play (each game opens and closes), FAQ (tap + for
// each answer), Get support (report a bug, suggest an improvement; both go to the server) and Contact OrbitNorth (email).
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

        const string SupportEmail = "thinkfuel@orbitnorthsoftware.ca";
        const string PrivacyUrl = "https://thinkfuel.app/privacy/";   // from the websites project (REQUESTS-FROM-WEB.md)
        static void OpenPrivacy() { Application.OpenURL(PrivacyUrl); }
        const string TermsUrl = "https://thinkfuel.app/terms/";       // live since Dec 4 2026 (REQUESTS-FROM-WEB.md)
        static void OpenTerms() { Application.OpenURL(TermsUrl); }

        /// <summary>Help's first page: four buttons, each opening its own page.</summary>
        void HelpScreen()
        {
            var col = HelpPage("HELP", () => GoTab(helpFrom));
            HelpButton(col, "HOW TO PLAY", Theme.Words, () => Show(HowToPlay, null), 64);
            HelpButton(col, "FAQ", Theme.Puzzles, () => Show(HelpFaq, null), 64);
            HelpButton(col, "GET SUPPORT", Theme.Pow, () => Show(HelpSupport, null), 64);
            HelpButton(col, "CONTACT ORBITNORTH", Theme.Panel, ContactOrbitNorth, 64);
            HelpLink(col, "Privacy policy", OpenPrivacy);
            HelpLink(col, "Terms of use", OpenTerms);
            HelpText(col, "Think Fuel " + AppVersion() + " · OrbitNorth Software · Made in Canada", Theme.Soft);
        }

        void HowToPlay()
        {
            var col = HelpPage("HOW TO PLAY", () => Show(HelpScreen, null));
            HelpText(col, "Tap a game to see how it works.", Theme.Soft);
            HelpHeading(col, "PUZZLES");
            foreach (var key in Daily.Logic) { var p = Daily.Create(key, 1); Fold(col, p.Name.ToUpperInvariant(), p.Rules, "›"); }
            if (WordData.Loaded)
            {
                HelpHeading(col, "WORD GAMES");
                foreach (var key in Daily.WordGames) { var p = Daily.Create(key, 1); Fold(col, p.Name.ToUpperInvariant(), p.Rules, "›"); }
            }
            HelpHeading(col, "CARD GAMES");
            Fold(col, "GOLF", "Clear all seven columns. Tap a bottom card that is one higher or one lower than the card on the pile. Aces are high or low. Tap the deck when you're stuck.", "›");
            Fold(col, "KLONDIKE", "Build each suit up from ace to king on the four foundations. Columns go down in alternating colours, and only a king can fill an empty column. Drag a card (with any cards on top of it) onto a column or a foundation. Tap a card to send it up to its foundation; double-tap to send up every card that can go. Tap the deck to turn a card. When the deck runs out, tap it again to turn the pile back over.", "›");
            Fold(col, "FREECELL", "All cards are face up. Build each suit up from the ace. Columns go down in alternating colours, and any card can fill an empty column. The four free cells each hold one card. Drag a card onto a column, a free cell or a foundation. Tap a card to send it up to its foundation; double-tap to send up every card that can go. A run of cards can move at once when there's room to move it one card at a time.", "›");
            Fold(col, "TRIPEAKS", "Clear all three peaks. Tap an uncovered card that's one higher or lower than the pile card (aces are high or low, so K, A and 2 all link). A card turns face up once nothing covers it. Tap the deck to turn a new pile card when you're stuck.", "›");
            HelpHeading(col, "PVP: FRIENDS OR RANDOM PLAYERS");
            Fold(col, "HOW PVP WORKS", "Open the PvP tab. Pick FRIEND (choose from your friends) or RANDOM (spin for a player waiting for an opponent and CHALLENGE them, or open a game for anyone). Then pick HEAD TO HEAD (take-turns games) or PUZZLE RACE, choose the game and tap PLAY: you make the first move. Your record and every game you played are at the bottom. Take your turns whenever you like; a player who doesn't move for 3 days loses. Random players can't message you.", "›");
            Fold(col, "ACTIVE GAMES", "The ACTIVE GAMES button (on the home screen and at the top of PvP) counts your PvP games still going and how many are waiting on your move. It flashes YOUR TURN! while any are. Tap it for the list; tap a game to play.", "›");
            Fold(col, "HEARTS", "Play with up to three friends; the computer fills empty seats. Pass three cards, then follow suit if you can. Each heart you take is 1 point and the queen of spades is 13, so avoid them, unless you take every one (shooting the moon), which gives everyone else 26. Lowest score when someone reaches the target wins. Take your turns whenever you like.", "›");
            Fold(col, "FOUR DOWN", "Take turns dropping chips into the board. Four in a row across, down or diagonally wins. Take your turn whenever you like; a player who doesn't move for 3 days loses the game.", "›");
            Fold(col, "PUZZLE RACES", "You and your opponent get exactly the same puzzle. Your clock starts the first time you open it and keeps running if you leave. Fastest time wins; each hint adds 30 seconds. Their time stays hidden until you've finished.", "›");
            Fold(col, "BROADSIDE", "Hide your five ships on your sea (carrier 5, battleship 4, cruiser 3, submarine 3, destroyer 2): tap a ship, then a square to move it; TURN rotates it. Then take turns firing at their sea. Sink the whole enemy fleet first to win.", "›");
            Fold(col, "CHECKERS", "Red moves first. Move diagonally forward; jump over a piece to capture it. Captures are compulsory, and a jumping piece keeps going while it can. Reach the far row to become a king, which moves both ways. Win by taking or blocking every piece. Tap a piece, then where it goes.", "›");
            Fold(col, "CHESS", "Standard chess, with castling, en passant and promotion. Checkmate wins; stalemate, three repeats of a position, 50 moves without a capture or pawn move, or too few pieces to mate are draws. Tap a piece to see its moves, then tap a square.", "›");
            Fold(col, "BACKGAMMON", "Race your 15 checkers round to your home (the bottom-right quarter) and bear them off. The server rolls the dice; use both numbers if you can (doubles move four times). A single checker can be hit and sent to the bar. Tap a checker, tap where it goes, then DONE.", "›");
            Fold(col, "DOTS AND BOXES", "Take turns drawing a line between two neighbouring dots. Draw the fourth side of a box to claim it and go again. Most boxes wins.", "›");
        }

        void HelpFaq()
        {
            var col = HelpPage("FAQ", () => Show(HelpScreen, null));
            Fold(col, "What is fuel?", "Every solved puzzle and win fills your hero's fuel tank. A full tank raises your level. Tap the level bar at the top to see how much fuel each win gives and how many puzzles you've finished.", "+");
            Fold(col, "What do levels do?", "Every level gives Check credits, a free hint and new unlocks: card tables and card backs, under Your Progress (tap the level bar). Your level shows next to your name on leaderboards.", "+");
            Fold(col, "How do hints and Check work?", "HINT shows one step, framed in green. Free hints come from levelling up; otherwise it plays a short ad. CHECK marks wrong squares in red and costs one credit. You earn credits for every puzzle you solve, every level and inviting friends.", "+");
            Fold(col, "How many pack puzzles can I play?", "3 a day free, plus 3 more for each short ad. VIP players get 10 a day and no ads.", "+");
            Fold(col, "How do I get VIP?", "Invite a friend. If they're still playing a week after they join, you get a free week of VIP.", "+");
            Fold(col, "How do daily puzzles work?", "Everyone gets the same six puzzles each day, picked from all the logic and word puzzles. Your fastest times count in the weekly league with your friends, which resets every Monday.", "+");
            Fold(col, "How do I add a friend?", "Tap your picture (top right), then FRIENDS. INVITE A FRIEND at the top sends an invite by text or email; ADD finds someone by their exact player name. They become a friend once they accept.", "+");
            Fold(col, "How do I challenge a friend?", "Open Friends from the account menu and tap your friend: CHALLENGE takes you to PvP with them picked, then choose a game and tap PLAY. Or go straight to the PvP tab.", "+");
            Fold(col, "Can I play people I don't know?", "Yes: in PvP tap RANDOM. The reel lands on a player waiting for an opponent: CHALLENGE joins their game, RESPIN tries again, or open your own game for anyone. You play, but you can't message each other; only friends can message.", "+");
            Fold(col, "Someone sent me something offensive", "Tap the message to report it, or report and block them. OrbitNorth moderators review every report.", "+");
            Fold(col, "How do I save my progress?", "Open the account menu and sign in with Apple. Your progress then saves to the cloud and comes back on a new iPhone.", "+");
            Fold(col, "How do I delete my account?", "Tap your picture (top right), then the second item (Account, or Sign in to save progress), then Delete account. It removes your account, progress, friends, messages, bug reports and leaderboard entries straight away. Messages that were reported or blocked are kept for safety reviews. Your name is held for 6 months in case you come back.", "+");
        }

        void HelpSupport()
        {
            var col = HelpPage("GET SUPPORT", () => Show(HelpScreen, null));
            HelpButton(col, "REPORT A BUG", Theme.Pow, () => OpenBugReport(false), 64);
            HelpText(col, "Something broken or odd? Tell us what happened and we'll fix it. Your game version and phone model are sent with it.", Theme.Soft);
            HelpButton(col, "SUGGEST AN IMPROVEMENT", Theme.Words, () => OpenBugReport(true), 64);
            HelpText(col, "Got an idea for a new game, a feature or something that would make Think Fuel better? We read every one.", Theme.Soft);
        }

        void ContactOrbitNorth()
        {
            Application.OpenURL("mailto:" + SupportEmail + "?subject=" + Uri.EscapeDataString("Think Fuel " + AppVersion()));
        }

        /// <summary>A Help page: header with a back button, then a scrolling column to fill.</summary>
        RectTransform HelpPage(string heading, Action back)
        {
            var area = K.Rect(content, "Help"); K.Place(area, 0, 0, 1, 1, 12);
            var head = K.Strip(K.Rect(area, "Head"), true, 52);
            var b = K.Rect(head, "Back"); b.anchorMin = new Vector2(0, 0); b.anchorMax = new Vector2(0, 1); b.pivot = new Vector2(0, .5f); b.sizeDelta = new Vector2(48, -4);
            K.TextButton(b, "‹", Theme.News, Theme.Hex("141414"), back, 30);
            var title = K.Inked(K.Label(head, heading, Theme.Display, 32, Theme.Ink, TextAnchor.MiddleLeft, true), 3, Theme.Pow);
            title.rectTransform.offsetMin = new Vector2(60, 0);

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
            return col;
        }

        /// <summary>A row that opens and closes: tap the title to show or hide its text.
        /// mark "›" turns to point down when open; mark "+" becomes "-".</summary>
        void Fold(RectTransform col, string heading, string body, string mark)
        {
            var row = K.Rect(col, "Fold");
            row.gameObject.AddComponent<LayoutElement>().minHeight = 50;
            var panel = K.Panel(row, Theme.Panel, 3, 2, .5f);
            var t = K.Label(panel, heading, Theme.Display, 19, Theme.Ink, TextAnchor.MiddleLeft, true);
            t.rectTransform.offsetMin = new Vector2(14, 0); t.rectTransform.offsetMax = new Vector2(-44, 0); t.raycastTarget = false;
            var m = K.Label(panel, mark, Theme.Display, 28, Theme.Yellow, TextAnchor.MiddleCenter);
            m.rectTransform.anchorMin = new Vector2(1, .5f); m.rectTransform.anchorMax = new Vector2(1, .5f);
            m.rectTransform.pivot = new Vector2(.5f, .5f); m.rectTransform.sizeDelta = new Vector2(40, 40); m.rectTransform.anchoredPosition = new Vector2(-26, 0);   // centred, so it turns in place
            m.verticalOverflow = VerticalWrapMode.Overflow; m.raycastTarget = false;

            var text = K.Label(col, body, Theme.Body, 17, Theme.Ink, TextAnchor.UpperLeft);
            text.supportRichText = true; text.verticalOverflow = VerticalWrapMode.Overflow;
            text.gameObject.SetActive(false);
            K.Button(row, () =>
            {
                bool open = !text.gameObject.activeSelf;
                text.gameObject.SetActive(open);
                if (mark == "+") m.text = open ? "-" : "+";
                else m.rectTransform.localEulerAngles = new Vector3(0, 0, open ? -90 : 0);
            });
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

        /// <summary>A small underlined text link.</summary>
        void HelpLink(RectTransform col, string text, Action onTap)
        {
            // The tap area sits on a holder: a Text can't also carry the button's hit image.
            var holder = K.Rect(col, "Link");
            holder.gameObject.AddComponent<LayoutElement>().minHeight = 36;
            var t = K.Label(holder, "<color=#f2c230><b>" + text + "  ›</b></color>", Theme.Body, 17, Theme.Ink, TextAnchor.MiddleLeft);
            t.supportRichText = true; t.verticalOverflow = VerticalWrapMode.Overflow; t.raycastTarget = false;
            K.Button(holder, onTap);
        }

        void HelpButton(RectTransform col, string label, Color fill, Action onTap, float height = 54)
        {
            var holder = K.Rect(col, "Row");
            holder.gameObject.AddComponent<LayoutElement>().minHeight = height;
            K.TextButton(holder, label, fill, Theme.Ink, onTap, 22);
        }

        // ---------- bug report ----------
        InputField bugText; bool bugIsIdea;

        void OpenBugReport() { OpenBugReport(false); }

        /// <summary>The report form. idea = true: "Suggest an improvement" (sent the same way, marked as a suggestion).</summary>
        void OpenBugReport(bool idea)
        {
            bugIsIdea = idea;
            CloseDialog();
            var shade = Shade("Dialog", .6f); dialog = shade.gameObject;
            K.Button(shade, CloseDialog);
            var box = K.Rect(shade, "Box");
            box.anchorMin = box.anchorMax = new Vector2(.5f, .62f); box.sizeDelta = new Vector2(330, 360);
            box.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0);
            K.Button(box, () => { });
            var inner = K.Panel(box, Theme.Panel, 6, 3, .7f);
            box.Find("Shadow").GetComponent<Image>().color = Theme.Pow;
            var t = K.Inked(K.Label(inner, idea ? "SUGGEST AN IMPROVEMENT" : "REPORT A BUG", Theme.Display, 26, Theme.Yellow, TextAnchor.MiddleCenter, true), 2);
            K.Strip(t.rectTransform, true, 40, 10);
            var hint = K.Label(inner, idea ? "What would make Think Fuel better?" : "What happened, and what were you doing just before?", Theme.Body, 16, Theme.Soft, TextAnchor.MiddleCenter, true);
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
            bool idea = bugIsIdea;
            if (await ServerLink.ReportBug(idea ? "SUGGESTION: " + message : message, idea ? "suggestion" : helpFrom, version, device, os))
            { CloseDialog(); Toast(idea ? "Thanks! We'll read your idea." : "Thanks! Your report was sent."); return; }
            // Not sent (offline, or the daily limit): keep the form open so nothing typed is lost.
            Toast(ServerLink.Online ? "Couldn't send that just now. Please try again later." : "You're offline. Connect and tap SEND again.");
        }

        /// <summary>This build's number (stamped by Build Automation), or 0 when unknown (editor, local builds).</summary>
        static int BuildNumber()
        {
            var b = Resources.Load<TextAsset>("build_number");
            int n; return b != null && int.TryParse(b.text.Trim(), out n) ? n : 0;
        }

        /// <summary>"1.0 (7)": the version, plus the build number Build Automation stamps into Resources/build_number.</summary>
        static string AppVersion()
        {
            var b = Resources.Load<TextAsset>("build_number");
            return Application.version + (b != null && !string.IsNullOrEmpty(b.text.Trim()) ? " (" + b.text.Trim() + ")" : "");
        }
    }
}
