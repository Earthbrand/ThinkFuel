// Think Fuel: messages between friends, with pictures.
// Pictures arrive hidden ("PHOTO · TAP TO VIEW") and are only downloaded when tapped.
// Tap a message from a friend to report it, report and block, or delete it for you (Dec 14 2026: replaced the red "!" button).
// Deleting only hides a message on your side; the server keeps a copy for safety reviews.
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
        Person chatWith;
        List<ChatMessage> chatMsgs;
        bool chatCanSend = true, chatSending;
        string chatDraft = "", chatSig = "", chatImage, chatThumb;   // a picked picture (base64 JPEG) and its small preview, waiting to send
        RectTransform chatList; ScrollRect chatScroll;
        readonly Dictionary<string, Texture2D> chatPictures = new Dictionary<string, Texture2D>();
        const int ChatTextSize = 17;
        const int MaxPictureBytes = 480000;

        void OpenChat(Person p)
        {
            if (!P.ChatRulesAccepted) { ChatRules(() => OpenChat(p)); return; }
            if (chatWith == null || chatWith.id != p.id) { chatMsgs = null; chatDraft = ""; chatImage = null; chatThumb = null; chatSig = ""; }
            chatWith = p;
            Show(ChatScreen, "");
            LoadChat();
            StartCoroutine(ChatPoll(p.id));
        }

        /// <summary>Shown once, before the first chat: the rules everyone agrees to (Apple requires this for chat).</summary>
        void ChatRules(Action then)
        {
            Dialog("CHAT RULES", "Be decent. No bullying, hate, threats, sexual content, spam or sharing anyone's personal details. " +
                "Report anything that breaks the rules: we review reports and remove players who break them. Messages and pictures are kept on our server for safety.",
                new[] { "I AGREE", "NOT NOW" },
                new Action[] { () => { CloseDialog(); P.ChatRulesAccepted = true; Save(); then(); }, CloseDialog },
                new[] { Theme.Friends, Theme.Panel });
        }

        void ChatScreen()
        {
            if (chatWith == null) { Show(FriendsList, ""); return; }
            var area = K.Rect(content, "Chat"); K.Place(area, 0, 0, 1, 1, 12);

            // Header: back, name, options.
            var head = K.Strip(K.Rect(area, "Head"), true, 52);
            var back = K.Rect(head, "Back"); back.anchorMin = new Vector2(0, 0); back.anchorMax = new Vector2(0, 1); back.pivot = new Vector2(0, .5f); back.sizeDelta = new Vector2(48, -4);
            K.TextButton(back, "‹", Theme.News, Theme.Hex("141414"), () => { var _ = LoadFriends(true); Show(FriendsList, ""); }, 30);
            var title = K.Inked(K.Label(head, chatWith.name.ToUpperInvariant(), Theme.Display, 30, Theme.Ink, TextAnchor.MiddleLeft, true), 3, Theme.Friends);
            title.rectTransform.offsetMin = new Vector2(60, 0); title.rectTransform.offsetMax = new Vector2(-64, 0);
            var opts = K.Rect(head, "Options"); opts.anchorMin = new Vector2(1, 0); opts.anchorMax = new Vector2(1, 1); opts.pivot = new Vector2(1, .5f); opts.sizeDelta = new Vector2(56, -4);
            K.TextButton(opts, "•••", Theme.Panel, Theme.Ink, ChatOptions, 20);

            // Messages.
            var mid = K.Rect(area, "Messages"); mid.offsetMax = new Vector2(0, -60); mid.offsetMin = new Vector2(0, chatImage != null ? 108 : 66);
            chatList = ScrollList(mid);
            chatScroll = mid.GetComponentInChildren<ScrollRect>();
            DrawChat();

            // Typing bar.
            var bar = K.Strip(K.Rect(area, "Bar"), false, 56);
            if (!chatCanSend)
            {
                K.Label(bar, "You're not friends any more, so you can't send messages.", Theme.Body, 16, Theme.Soft, TextAnchor.MiddleCenter, true);
                return;
            }
            if (chatImage != null)
            {
                var pend = K.Strip(K.Rect(area, "Picked"), false, 36, 62);
                var pl = K.Label(pend, "PICTURE READY · TAP SEND", Theme.Display, 17, Theme.Yellow, TextAnchor.MiddleLeft, true);
                K.Place(pl.rectTransform, 0, 0, .7f, 1); pl.rectTransform.offsetMin = new Vector2(6, 0);
                var rm = K.Rect(pend, "Remove"); K.Place(rm, .72f, 0, 1, 1);
                K.TextButton(rm, "REMOVE", Theme.Panel, Theme.Ink, () => { chatImage = null; Show(ChatScreen, ""); }, 16);
            }
            var pic = K.Rect(bar, "Pic"); K.Place(pic, 0, 0, 0, 1); pic.offsetMax = new Vector2(56, 0);
            K.TextButton(pic, "+", Theme.Panel, Theme.Ink, PickChatPicture, 28);
            var field = K.Input(bar, "Message " + chatWith.name, 18); var fieldRt = (RectTransform)field.transform.parent;
            K.Place(fieldRt, 0, 0, 1, 1); fieldRt.offsetMin = new Vector2(62, 0); fieldRt.offsetMax = new Vector2(-92, 0);
            field.characterLimit = 500; field.text = chatDraft;
            field.onValueChanged.AddListener(v => chatDraft = v);
            var send = K.Rect(bar, "Send"); K.Place(send, 1, 0, 1, 1); send.offsetMin = new Vector2(-86, 0);
            K.TextButton(send, "SEND", Theme.Friends, Theme.Ink, () => SendChat(field), 20);
        }

        void DrawChat()
        {
            if (chatList == null) return;
            K.Clear(chatList);
            if (chatMsgs == null) { K.Label(Row(chatList, 40), "Loading...", Theme.Body, 17, Theme.Soft, TextAnchor.MiddleCenter); return; }
            if (chatMsgs.Count == 0)
            {
                K.Label(Row(chatList, 60), "No messages yet. Say hi to " + chatWith.name + "!", Theme.Body, 17, Theme.Soft, TextAnchor.MiddleCenter, true);
                return;
            }
            foreach (var m in chatMsgs) Bubble(chatList, m);
            StartCoroutine(ScrollChatToEnd());
        }

        IEnumerator ScrollChatToEnd()
        {
            yield return null;
            Canvas.ForceUpdateCanvases();
            if (chatScroll != null) chatScroll.verticalNormalizedPosition = 0;
        }

        static TextGenerationSettings TextSettings(Font f, int size, float width)
        {
            return new TextGenerationSettings
            {
                font = f, fontSize = size, lineSpacing = .95f, richText = false, scaleFactor = 1, color = Color.white,
                horizontalOverflow = HorizontalWrapMode.Wrap, verticalOverflow = VerticalWrapMode.Overflow,
                generationExtents = new Vector2(width, 0), pivot = Vector2.zero, textAnchor = TextAnchor.UpperLeft,
                updateBounds = false, fontStyle = FontStyle.Normal, generateOutOfBounds = true
            };
        }

        void Bubble(RectTransform list, ChatMessage m)
        {
            float listW = list.rect.width > 10 ? list.rect.width - 8 : 330;
            float maxW = listW * .72f, pad = 12;
            if (m.image_removed && string.IsNullOrEmpty(m.text)) m.text = "This picture was removed by a moderator.";
            bool hasText = !string.IsNullOrEmpty(m.text), hasPic = !string.IsNullOrEmpty(m.image_id) && !m.image_removed;
            var gen = new TextGenerator();
            float textW = 0, textH = 0;
            if (hasText)
            {
                textW = Mathf.Min(gen.GetPreferredWidth(m.text, TextSettings(Theme.Body, ChatTextSize, 0)) + 4, maxW - pad * 2);
                textH = gen.GetPreferredHeight(m.text, TextSettings(Theme.Body, ChatTextSize, textW)) + 4;
            }
            float picH = hasPic ? 110 : 0;
            float bw = Mathf.Max(hasPic ? 190 : 60, textW + pad * 2);
            float bh = picH + (hasText ? textH : 0) + pad * 2 + (hasPic && hasText ? 6 : 0);
            var row = Row(list, bh + 20);

            var bubble = K.Rect(row, "Bubble");
            float side = m.mine ? 1 : 0;
            bubble.anchorMin = new Vector2(side, 1); bubble.anchorMax = new Vector2(side, 1); bubble.pivot = new Vector2(side, 1);
            bubble.sizeDelta = new Vector2(bw, bh); bubble.anchoredPosition = new Vector2(m.mine ? -4 : 4, 0);
            var inner = K.Panel(bubble, m.mine ? Color.Lerp(Theme.Friends, Color.black, .15f) : Theme.Hex("2c2833"), 3, 2, .4f);

            float y = -pad + 2;
            if (hasPic)
            {
                var ph = K.Rect(inner, "Photo"); ph.anchorMin = new Vector2(0, 1); ph.anchorMax = new Vector2(1, 1); ph.pivot = new Vector2(.5f, 1);
                ph.offsetMin = new Vector2(pad - 4, 0); ph.offsetMax = new Vector2(-pad + 4, 0); ph.sizeDelta = new Vector2(ph.sizeDelta.x, picH); ph.anchoredPosition = new Vector2(0, y);
                Texture2D tex;
                if (chatPictures.TryGetValue(m.image_id, out tex) && tex != null)
                {
                    var raw = K.Raw(ph, "Pic", tex);
                    var fit = raw.gameObject.AddComponent<AspectRatioFitter>(); fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent; fit.aspectRatio = tex.width / (float)tex.height;
                }
                else
                {
                    K.Img(ph, "Hidden", Theme.Hex("141218")).raycastTarget = false;
                    var hl = K.Label(ph, m.mine || PictureUnlocked(m.image_id) ? "PHOTO\nTAP TO VIEW" : "PHOTO\nWATCH AN AD TO VIEW", Theme.Display, 20, Theme.Soft, TextAnchor.MiddleCenter, true);
                    K.Place(hl.rectTransform, 0, 0, 1, 1, 8);
                }
                var msg = m;
                K.Button(ph, () => OpenPicture(msg));
                y -= picH + 6;
            }
            if (hasText)
            {
                var t = K.Label(inner, m.text, Theme.Body, ChatTextSize, Theme.Ink, TextAnchor.UpperLeft);
                t.supportRichText = false;
                var tr = t.rectTransform; tr.anchorMin = new Vector2(0, 1); tr.anchorMax = new Vector2(1, 1); tr.pivot = new Vector2(0, 1);
                tr.offsetMin = new Vector2(pad - 3, 0); tr.offsetMax = new Vector2(-pad + 3, 0); tr.sizeDelta = new Vector2(tr.sizeDelta.x, textH); tr.anchoredPosition = new Vector2(pad - 3, y);
            }
            var msgRef = m;
            // Tap a message for its options (Mike, Dec 14 2026: no more red "!" beside it). A friend's: report, report and
            // block, or delete for me; your own: delete for me. On a picture message the photo keeps its own tap (view or
            // unlock; the viewer has REPORT) and the rest of the bubble opens the options. Dragging still scrolls the chat.
            K.Button(bubble, () => MessageOptions(msgRef));

            // Time.
            var when = K.Label(row, Ago(m.ts), Theme.Body, 12, Theme.Soft, m.mine ? TextAnchor.LowerRight : TextAnchor.LowerLeft);
            var wr = when.rectTransform; wr.anchorMin = new Vector2(0, 0); wr.anchorMax = new Vector2(1, 0); wr.pivot = new Vector2(.5f, 0);
            wr.sizeDelta = new Vector2(-12, 16); wr.anchoredPosition = Vector2.zero;
        }

        void MessageOptions(ChatMessage m)
        {
            if (m.mine)
            {
                Dialog("DELETE MESSAGE?", "It disappears from this chat on your phone. Think Fuel keeps a copy on its server for safety reviews.",
                    new[] { "DELETE FOR ME", "CANCEL" }, new Action[] { () => { CloseDialog(); HideMessage(m); }, CloseDialog }, new[] { Theme.Pow, Theme.Panel });
                return;
            }
            Dialog("REPORT OR BLOCK", "Is this message from " + chatWith.name + " offensive, threatening or inappropriate? Report it and we'll review it. Blocking also stops them messaging you.",
                new[] { "REPORT", "REPORT AND BLOCK", "DELETE FOR ME", "CANCEL" },
                new Action[] { () => { CloseDialog(); PickReason(m, false); }, () => { CloseDialog(); PickReason(m, true); },
                               () => { CloseDialog(); HideMessage(m); }, CloseDialog },
                new[] { Theme.Pow, Theme.Pow, Theme.Hex("3a3640"), Theme.Panel });
        }

        void ChatOptions()
        {
            var p = chatWith;
            Dialog(p.name.ToUpperInvariant(), "Remove them from your friends, or block them so they can't message you or send requests.",
                new[] { "REMOVE FRIEND", "BLOCK", "CANCEL" },
                new Action[] { () => { CloseDialog(); RemoveFriend(p, "Removed from your friends"); Show(FriendsList, ""); },
                               () => { CloseDialog(); BlockFriend(p); }, CloseDialog },
                new[] { Theme.Hex("3a3640"), Theme.Pow, Theme.Panel });
        }

        async void BlockFriend(Person p)
        {
            var r = await ServerLink.BlockPlayer(p.id);
            if (r == null) { Toast(ServerLink.LastError ?? "Couldn't block"); return; }
            Toast(p.name + " is blocked");
            await LoadFriends(true);
            Show(FriendsList, "");
        }

        void PickReason(ChatMessage m, bool block)
        {
            string[] reasons = { "Bullying or hate", "Sexual content", "Threats or violence", "Spam or other" };
            var acts = new Action[reasons.Length + 1];
            for (int i = 0; i < reasons.Length; i++) { string r = reasons[i]; acts[i] = () => { CloseDialog(); ReportMessage(m, block, r); }; }
            acts[reasons.Length] = CloseDialog;
            Dialog("WHAT'S WRONG?", "Pick the closest reason. We'll review it.",
                reasons.Select(x => x.ToUpperInvariant()).Concat(new[] { "CANCEL" }).ToArray(), acts,
                new[] { Theme.Pow, Theme.Pow, Theme.Pow, Theme.Pow, Theme.Panel });
        }

        async void ReportMessage(ChatMessage m, bool block, string reason)
        {
            var r = await ServerLink.ChatReport(m.id, reason, block);
            if (r == null) { Toast(ServerLink.LastError ?? "Couldn't send the report"); return; }
            Toast(block ? "Reported and blocked. Thanks for telling us." : "Reported. Thanks for telling us.");
            if (block) { await LoadFriends(true); Show(FriendsList, ""); }
        }

        async void HideMessage(ChatMessage m)
        {
            var r = await ServerLink.ChatHide(m.id);
            if (r == null) { Toast(ServerLink.LastError ?? "Couldn't delete it"); return; }
            if (chatMsgs != null) chatMsgs.RemoveAll(x => x.id == m.id);
            DrawChat();
        }

        async void LoadChat()
        {
            if (chatWith == null) return;
            string id = chatWith.id;
            var page = await ServerLink.ChatList(id);
            if (page == null || chatWith == null || chatWith.id != id) return;
            // The server marks them read when it sends them: clear this friend's unread here too, so the red count on
            // the picture drops straight away however the player leaves the chat.
            if (friendsInfo != null && friendsInfo.friends != null) foreach (var f in friendsInfo.friends) if (f.id == id) f.unread = 0;
            var msgs = page.messages != null ? new List<ChatMessage>(page.messages) : new List<ChatMessage>();
            string sig = msgs.Count + ":" + (msgs.Count > 0 ? msgs[msgs.Count - 1].id : "") + ":" + page.can_send;
            if (sig == chatSig && chatMsgs != null) return;
            bool sendChanged = page.can_send != chatCanSend;
            chatSig = sig; chatMsgs = msgs; chatCanSend = page.can_send;
            if (currentScreen != (Action)ChatScreen || dialog != null) return;
            if (sendChanged) Show(ChatScreen, ""); else DrawChat();
        }

        IEnumerator ChatPoll(string id)
        {
            while (true)
            {
                yield return new WaitForSecondsRealtime(4);
                if (chatWith == null || chatWith.id != id || currentScreen != (Action)ChatScreen) yield break;
                if (!chatSending) LoadChat();
            }
        }

        async void SendChat(InputField field)
        {
            if (chatSending) return;
            string text = (chatDraft ?? "").Trim();
            if (text.Length == 0 && chatImage == null) return;
            chatSending = true;
            try
            {
                var m = await ServerLink.ChatSend(chatWith.id, text, chatImage, chatThumb);
                if (m == null) { Toast(ServerLink.LastError ?? "Couldn't send"); return; }
                if (chatMsgs == null) chatMsgs = new List<ChatMessage>();
                chatMsgs.Add(m);
                bool hadPicture = chatImage != null;
                chatDraft = ""; chatImage = null; chatThumb = null;
                chatSig = chatMsgs.Count + ":" + m.id + ":" + chatCanSend;
                if (hadPicture) Show(ChatScreen, "");
                else { if (field != null) field.text = ""; DrawChat(); }
            }
            finally { chatSending = false; }
        }

        void PickChatPicture()
        {
            NativeGallery.GetImageFromGallery(path =>
            {
                if (string.IsNullOrEmpty(path)) return;
                var tex = NativeGallery.LoadImageAtPath(path, 1024, false, false);
                if (tex == null) { Toast("Couldn't open that photo"); return; }
                try
                {
                    byte[] jpg = tex.EncodeToJPG(70);
                    if (jpg.Length > MaxPictureBytes) jpg = tex.EncodeToJPG(45);
                    if (jpg.Length > MaxPictureBytes)
                    {
                        Destroy(tex);
                        tex = NativeGallery.LoadImageAtPath(path, 640, false, false);
                        jpg = tex != null ? tex.EncodeToJPG(55) : null;
                    }
                    if (jpg == null || jpg.Length > MaxPictureBytes) { Toast("That picture is too big"); return; }
                    chatImage = Convert.ToBase64String(jpg);
                    chatThumb = null;
                    var small = NativeGallery.LoadImageAtPath(path, 160, false, false);
                    if (small != null) { var tj = small.EncodeToJPG(60); if (tj.Length < 40000) chatThumb = Convert.ToBase64String(tj); Destroy(small); }
                    Show(ChatScreen, "");
                }
                finally { if (tex != null) Destroy(tex); }
            }, "Send a picture");
        }

        // Pictures from friends unlock with a rewarded ad (studio rule for every game); your own don't need one.
        const string UnlockedKey = "tf.unlockedPictures";
        bool PictureUnlocked(string id) { return ("|" + PlayerPrefs.GetString(UnlockedKey, "") + "|").Contains("|" + id + "|"); }
        void MarkUnlocked(string id)
        {
            var ids = new List<string>(PlayerPrefs.GetString(UnlockedKey, "").Split(new[] { '|' }, StringSplitOptions.RemoveEmptyEntries));
            if (!ids.Contains(id)) { ids.Add(id); Sfx.Play("ui_unlock"); }
            if (ids.Count > 200) ids.RemoveRange(0, ids.Count - 200);
            PlayerPrefs.SetString(UnlockedKey, string.Join("|", ids)); PlayerPrefs.Save();
        }

        void OpenPicture(ChatMessage m)
        {
            if (m.mine || PictureUnlocked(m.image_id)) { ViewPicture(m); return; }
            Rewarded("picture", () => { MarkUnlocked(m.image_id); ViewPicture(m); }, true);   // VIP too: studio rule
        }

        async void ViewPicture(ChatMessage m)
        {
            var shade = Shade("Picture", .92f);
            var holder = K.Rect(shade, "Holder"); K.Place(holder, .04f, .16f, .96f, .9f);
            var status = K.Label(holder, "Loading picture...", Theme.Body, 18, Theme.Soft, TextAnchor.MiddleCenter);
            var bar = K.Rect(shade, "Buttons"); K.Place(bar, .06f, .05f, .94f, .12f);
            var close = K.Rect(bar, "Close"); K.Place(close, m.mine ? 0 : .52f, 0, 1, 1);
            K.TextButton(close, "CLOSE", Theme.Panel, Theme.Ink, () => Destroy(shade.gameObject), 20);
            if (!m.mine)
            {
                var rep = K.Rect(bar, "Report"); K.Place(rep, 0, 0, .48f, 1);
                K.TextButton(rep, "REPORT", Theme.Pow, Theme.Ink, () => { Destroy(shade.gameObject); MessageOptions(m); }, 20);
            }

            Texture2D tex = null;
            if (!chatPictures.TryGetValue(m.image_id, out tex) || tex == null)
            {
                var img = await ServerLink.ChatImage(m.image_id);
                if (shade == null) return;
                if (img == null || string.IsNullOrEmpty(img.data)) { status.text = ServerLink.LastError ?? "Couldn't load the picture"; return; }
                tex = new Texture2D(2, 2);
                try { tex.LoadImage(Convert.FromBase64String(img.data)); }
                catch (Exception) { status.text = "Couldn't open the picture"; Destroy(tex); return; }
                if (chatPictures.Count >= 12) { foreach (var t in chatPictures.Values) if (t != null) Destroy(t); chatPictures.Clear(); }
                chatPictures[m.image_id] = tex;
                DrawChat();
            }
            if (status != null) status.text = "";
            var raw = K.Raw(holder, "Pic", tex);
            var fit = raw.gameObject.AddComponent<AspectRatioFitter>(); fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent; fit.aspectRatio = tex.width / (float)tex.height;
        }
    }
}
